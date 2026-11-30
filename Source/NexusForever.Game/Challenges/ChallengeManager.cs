using System.Numerics;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Challenges;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Challenges;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Challenges;

namespace NexusForever.Game.Challenges
{
    /// <summary>
    /// The challenges of a player: the ones of the zone the player is in are sent to the client (that lists them in the challenge log and the objective tracker), the player starts
    /// one, the server counts its progress against the time limit and tells the client how it ends.
    /// </summary>
    /// <remarks>
    /// The network messages are named from a client capture that is not available here, what each field means is deduced from the client Lua (ChallengeLog, ChallengeTracker, ChallengeDisplay)
    /// and from the tables, and for the challenges of the Everstar Grove from a video of them (the user's, by CutenessDoom): each one is capped at the Bronze level, gives 100 challenge
    /// points and has a time limit of 5 minutes, and the ones that count kills or catches start by themselves with the first kill or catch (no start button): "defeat any one of them to
    /// begin the challenge". Times are sent in milliseconds (a guess: the unit of the message is not documented).
    /// A challenge that is completed stays completed, it is not done again (the user: otherwise its points are too easy to farm), and what was completed is saved.
    /// What is not done: the rewards other than the points of the reward track (loot), sharing a challenge with the group.
    /// </remarks>
    public class ChallengeManager : IChallengeManager
    {
        /// <summary>
        /// Time the player has to finish a challenge, in seconds (the video: "Bronze: (5 Minutes)" for the three of the Everstar Grove).
        /// </summary>
        private const double ChallengeDuration = 300d;

        /// <summary>
        /// Time the player has to come back to the area of a challenge before it fails, in seconds ("typically 10 seconds" in the message documentation).
        /// </summary>
        private const double AreaFailDuration = 10d;

        /// <summary>
        /// Points of the reward track that a completed challenge gives for each tier it reached (the video: "awards 100 challenge points" at the Bronze level).
        /// </summary>
        private const uint RewardPointsPerTier = 100u;

        /// <summary>
        /// The challenges that are a gauge (the video: "you need to fill the challenge gauge") and not a count: the goal of the gauge, and the part of it that each creature gives.
        /// </summary>
        /// <remarks>
        /// "Barkblight Basher" (399): "different creatures contribute different amounts of credit to the challenge, so the number you'll need to defeat will depend largely on which
        /// mob" and "Barkblight Feeders gave the most credit". The credits are not in any table, these are guesses that keep that order: with the 5 of the tier of the tables, five
        /// Feeders fill the gauge (20 of 100 each), the other Barkblight creatures give less.
        /// </remarks>
        private static readonly Dictionary<uint /*challenge*/, (uint Goal, Dictionary<uint /*creature*/, uint> Credits, uint DefaultCredit)> Gauges = new()
        {
            {
                399u,
                (100u,
                    new Dictionary<uint, uint>
                    {
                        { 27449u, 20u },  // Barkblight Feeder
                        { 27453u, 10u },  // Barkblight Queen
                        { 27451u, 10u },  // Barkblight Biter
                        { 27452u, 10u },  // Barkblight Horror
                        { 46652u, 10u }   // Barkblight Breeder
                    },
                    5u)               // the Spawnlings and Savagers, and any other member of the group
            }
        };

        /// <summary>
        /// The challenges whose target group in the client data holds no creature that the engine can follow, and the groups that their creatures are in.
        /// </summary>
        /// <remarks>
        /// "Skeech Slayer" (103) has the target group 8851, made of the groups 2309 and 8852 which are of type 9: a type that is not a list of creatures that anything here follows (their
        /// entries are a weapon rack, a door, ...), so no kill ever counted. Jabbithole lists for it the skeech of the Northern Wilds (Scratcher, Diviner, Shaman, Frostlord, the
        /// Xenobreeder and the Xenobites) and the groups "NW_Skeech_Challenge_Full" (1842, 1843, 1848, 1849) hold the ones of the zone.
        /// </remarks>
        private static readonly Dictionary<uint /*challenge*/, uint[] /*target groups*/> TargetGroupOverrides = new()
        {
            { 103u, [1842u, 1843u, 1848u, 1849u] }
        };

        private sealed class PlayerChallenge
        {
            public ChallengeEntry Entry { get; init; }

            /// <summary>
            /// Count to reach for each tier, only the tiers that exist.
            /// </summary>
            public List<uint> TierGoals { get; init; }

            public uint Count { get; set; }

            /// <summary>
            /// Number of tiers reached.
            /// </summary>
            public uint CurrentTier { get; set; }

            public uint LastRewardTier { get; set; }
            public uint CompletionCount { get; set; }
            public bool Activated { get; set; }
            public bool LeftArea { get; set; }

            /// <summary>
            /// Seconds since the challenge started.
            /// </summary>
            public double Elapsed { get; set; }

            /// <summary>
            /// Seconds since the player left the area of the challenge.
            /// </summary>
            public double AreaTimer { get; set; }

            public uint Goal => TierGoals.Count > 0 ? TierGoals[^1] : 0u;
        }

        private readonly IPlayer player;
        private readonly Dictionary<uint, PlayerChallenge> challenges = [];

        // what the character completed, kept for the challenges of the zones that were not entered yet (challenge id and the number of completions)
        private readonly Dictionary<uint, uint> completions = [];
        private readonly HashSet<uint> persisted = [];
        private readonly HashSet<uint> changed = [];

        public ChallengeManager(IPlayer player, CharacterModel model)
        {
            this.player = player;

            foreach (CharacterChallengeModel challengeModel in model.Challenge)
            {
                completions[challengeModel.ChallengeId] = challengeModel.CompletionCount;
                persisted.Add(challengeModel.ChallengeId);
            }
        }

        public void Save(CharacterContext context)
        {
            foreach (uint challengeId in changed)
            {
                var model = new CharacterChallengeModel
                {
                    Id              = player.CharacterId,
                    ChallengeId     = (ushort)challengeId,
                    CompletionCount = completions[challengeId]
                };

                if (persisted.Contains(challengeId))
                    context.Update(model);
                else
                    context.Add(model);

                persisted.Add(challengeId);
            }

            changed.Clear();
        }

        /// <summary>
        /// Send the challenges of the zone the player is in (and of its parent zones) that the client does not know yet.
        /// </summary>
        public void OnZoneUpdate()
        {
            HashSet<uint> zones = GetZoneChain();

            var update = new ServerChallengeUpdate();
            foreach (ChallengeEntry entry in GameTableManager.Instance.Challenge.Entries)
            {
                if (entry.WorldZoneId == 0u || !zones.Contains(entry.WorldZoneId) || challenges.ContainsKey(entry.Id))
                    continue;

                PlayerChallenge challenge = new()
                {
                    Entry           = entry,
                    TierGoals       = GetTierGoals(entry),
                    CompletionCount = completions.GetValueOrDefault(entry.Id)
                };

                // a challenge that was completed shows its medal (the tier it was completed with is not saved, the only tier of the challenges of the Everstar Grove is the Bronze)
                if (challenge.CompletionCount > 0u)
                {
                    challenge.CurrentTier    = (uint)challenge.TierGoals.Count;
                    challenge.LastRewardTier = challenge.CurrentTier;
                    challenge.Count          = challenge.Goal;
                }

                challenges.Add(entry.Id, challenge);
                update.ActiveChallenges.Add(Build(challenge));
            }

            // the zone check of the active challenges is done by Update, a zone change is when a player gets out of the area of one
            if (update.ActiveChallenges.Count > 0)
                player.Session.EnqueueMessageEncrypted(update);
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            foreach (PlayerChallenge challenge in challenges.Values.Where(c => c.Activated).ToList())
            {
                challenge.Elapsed += lastTick;

                if (!IsInZoneRestriction(challenge))
                {
                    if (!challenge.LeftArea)
                    {
                        challenge.LeftArea  = true;
                        challenge.AreaTimer = 0d;
                        SendUpdate(challenge);
                        SendResult(challenge, ChallengeResult.LeftArea, 0);
                    }
                    else
                    {
                        challenge.AreaTimer += lastTick;
                        if (challenge.AreaTimer >= AreaFailDuration)
                        {
                            Fail(challenge, ChallengeResult.LeftAreaWarning);
                            continue;
                        }
                    }
                }
                else if (challenge.LeftArea)
                {
                    challenge.LeftArea  = false;
                    challenge.AreaTimer = 0d;
                    SendUpdate(challenge);
                }

                if (challenge.Elapsed >= ChallengeDuration)
                    Finish(challenge, ChallengeResult.TimerExpired);
            }
        }

        /// <summary>
        /// Start the challenge with the supplied id, the client asked for it.
        /// </summary>
        public void Activate(uint challengeId)
        {
            if (challenges.TryGetValue(challengeId, out PlayerChallenge challenge))
                TryStart(challenge, true, true);
        }

        /// <summary>
        /// Start the challenge if it can be and is not active: manually from the start location, or by itself with the first kill or catch (anywhere in its zone).
        /// </summary>
        private bool TryStart(PlayerChallenge challenge, bool requireStartLocation, bool tellFailure)
        {
            if (challenge.Activated)
                return true;

            // a challenge that was completed is not done again, its points are given once
            if (challenge.CompletionCount > 0u)
                return false;

            // one active challenge per type
            if (challenges.Values.Any(c => c.Activated && c.Entry.ChallengeTypeEnum == challenge.Entry.ChallengeTypeEnum))
            {
                if (tellFailure)
                    SendResult(challenge, ChallengeResult.TypeAlreadyActive, 0);

                return false;
            }

            if (!IsInZoneRestriction(challenge) || (requireStartLocation && !IsAtStartLocation(challenge)))
            {
                if (tellFailure)
                    SendResult(challenge, ChallengeResult.AreaRestriction, (int)challenge.Entry.LocalizedTextIdAreaRestriction);

                return false;
            }

            challenge.Activated   = true;
            challenge.LeftArea    = false;
            challenge.Count       = 0u;
            challenge.CurrentTier = 0u;
            challenge.Elapsed     = 0d;
            challenge.AreaTimer   = 0d;

            // the update goes first: the client handles the event by listing the activated challenges, the one that starts has to be in the update already
            SendUpdate(challenge);
            SendResult(challenge, ChallengeResult.Activate, 0);
            return true;
        }

        /// <summary>
        /// Abandon the active challenge with the supplied id.
        /// </summary>
        public void Abandon(uint challengeId)
        {
            if (!challenges.TryGetValue(challengeId, out PlayerChallenge challenge) || !challenge.Activated)
                return;

            Reset(challenge);
            SendUpdate(challenge);
            SendResult(challenge, ChallengeResult.AbandonRemoveArrows, 0);
        }

        /// <summary>
        /// Forget everything that the player completed and end the challenges that are active.
        /// </summary>
        public void Reset()
        {
            foreach (uint challengeId in completions.Keys.ToList())
            {
                completions[challengeId] = 0u;
                changed.Add(challengeId);
            }

            var update = new ServerChallengeUpdate();
            foreach (PlayerChallenge challenge in challenges.Values)
            {
                Reset(challenge);
                challenge.CompletionCount = 0u;
                challenge.LastRewardTier  = 0u;
                update.ActiveChallenges.Add(Build(challenge));
            }

            if (update.ActiveChallenges.Count > 0)
                player.Session.EnqueueMessageEncrypted(update);
        }

        /// <summary>
        /// Returns whether the challenge with the supplied id is active for the player.
        /// </summary>
        public bool IsActive(uint challengeId)
        {
            return challenges.TryGetValue(challengeId, out PlayerChallenge challenge) && challenge.Activated;
        }

        /// <summary>
        /// Count the death of the supplied <see cref="IUnitEntity"/> for the combat challenges that target a group it belongs to, starting the ones that are not active.
        /// </summary>
        public void OnKill(IUnitEntity victim)
        {
            var groups = AssetManager.Instance.GetTargetGroupsForCreatureId(victim.CreatureId);
            if (groups == null || groups.IsEmpty)
                return;

            foreach (PlayerChallenge challenge in challenges.Values.ToList())
            {
                if ((ChallengeType)challenge.Entry.ChallengeTypeEnum != ChallengeType.Combat
                    || challenge.Entry.Target == 0u
                    || !(groups.Contains(challenge.Entry.Target)
                        || (TargetGroupOverrides.TryGetValue(challenge.Entry.Id, out uint[] overrides) && overrides.Any(groups.Contains))))
                    continue;

                // "defeat any one of them to begin the challenge"
                if (!TryStart(challenge, false, false))
                    continue;

                AddProgress(challenge, GetKillCredit(challenge, victim));
            }
        }

        /// <summary>
        /// What a kill gives to a challenge: 1, or the part of the gauge of the creature for the challenges that are one.
        /// </summary>
        private static uint GetKillCredit(PlayerChallenge challenge, IUnitEntity victim)
        {
            if (!Gauges.TryGetValue(challenge.Entry.Id, out var gauge))
                return 1u;

            return gauge.Credits.TryGetValue(victim.CreatureId, out uint credit) ? credit : gauge.DefaultCredit;
        }

        /// <summary>
        /// Count the supplied amount for the challenge with the supplied id, starting it if it is not active (a catch of the challenges that count catches).
        /// </summary>
        public void AddProgress(uint challengeId, uint count)
        {
            if (!challenges.TryGetValue(challengeId, out PlayerChallenge challenge))
                return;

            if (TryStart(challenge, false, false))
                AddProgress(challenge, count);
        }

        private void AddProgress(PlayerChallenge challenge, uint count)
        {
            challenge.Count += count;

            // a tier is reached when its count is
            var tiersReached = new List<int>();
            while (challenge.CurrentTier < challenge.TierGoals.Count && challenge.Count >= challenge.TierGoals[(int)challenge.CurrentTier])
            {
                challenge.CurrentTier++;
                challenge.LastRewardTier = challenge.CurrentTier;

                // the last tier is the end of the challenge, the client is told about it with the completion
                if (challenge.CurrentTier < challenge.TierGoals.Count)
                    tiersReached.Add((int)challenge.CurrentTier - 1);
            }

            if (challenge.TierGoals.Count > 0 && challenge.CurrentTier >= challenge.TierGoals.Count)
            {
                Finish(challenge, ChallengeResult.Completed);
                return;
            }

            SendUpdate(challenge);
            foreach (int tier in tiersReached)
                SendResult(challenge, ChallengeResult.TierAchieved, tier);
        }

        /// <summary>
        /// End the challenge: completed if at least one tier is reached, failed with the supplied result if not.
        /// </summary>
        private void Finish(PlayerChallenge challenge, ChallengeResult failResult)
        {
            if (challenge.CurrentTier == 0u)
            {
                Fail(challenge, failResult);
                return;
            }

            challenge.CompletionCount++;
            End(challenge);

            // what was completed stays completed
            completions[challenge.Entry.Id] = challenge.CompletionCount;
            changed.Add(challenge.Entry.Id);

            // the client works the end out of the update (a challenge that is no longer active and has a tier is completed, one that has none failed) and the tier and the
            // count that were reached are what it shows on the completion (the medal, the star): they stay, and the update goes first, the closing of the display of the
            // challenge waits for the event to find no active challenge left
            SendUpdate(challenge);

            // the data of a completion is the best tier reached, from 0
            SendResult(challenge, ChallengeResult.Completed, (int)challenge.LastRewardTier - 1);

            // the points of the reward track of the zone: "100 challenge points" for the Bronze of the video, the points of the other tiers are not known (a guess: 100 for each tier)
            player.RewardTrackManager.AddPoints(challenge.Entry.RewardTrackId, RewardPointsPerTier * challenge.LastRewardTier);
        }

        private void Fail(PlayerChallenge challenge, ChallengeResult result)
        {
            End(challenge);
            challenge.CurrentTier = 0u;

            SendUpdate(challenge);
            SendResult(challenge, result, 0);
        }

        /// <summary>
        /// The challenge is no longer active, what it reached stays.
        /// </summary>
        private static void End(PlayerChallenge challenge)
        {
            challenge.Activated = false;
            challenge.LeftArea  = false;
            challenge.Elapsed   = 0d;
            challenge.AreaTimer = 0d;
        }

        private static void Reset(PlayerChallenge challenge)
        {
            challenge.Activated   = false;
            challenge.LeftArea    = false;
            challenge.Elapsed     = 0d;
            challenge.AreaTimer   = 0d;
            challenge.Count       = 0u;
            challenge.CurrentTier = 0u;
        }

        /// <summary>
        /// Returns the zone the player is in and its parent zones.
        /// </summary>
        private HashSet<uint> GetZoneChain()
        {
            var zones = new HashSet<uint>();

            WorldZoneEntry zone = player.Zone;
            for (int depth = 0; zone != null && depth < 8; depth++)
            {
                zones.Add(zone.Id);
                zone = zone.ParentZoneId != 0u ? GameTableManager.Instance.WorldZone.GetEntry(zone.ParentZoneId) : null;
            }

            return zones;
        }

        private bool IsInZoneRestriction(PlayerChallenge challenge)
        {
            return challenge.Entry.WorldZoneIdRestriction == 0u || GetZoneChain().Contains(challenge.Entry.WorldZoneIdRestriction);
        }

        private bool IsAtStartLocation(PlayerChallenge challenge)
        {
            if (challenge.Entry.WorldLocation2IdStartLocation == 0u)
                return true;

            WorldLocation2Entry location = GameTableManager.Instance.WorldLocation2.GetEntry(challenge.Entry.WorldLocation2IdStartLocation);
            if (location == null || player.Map == null || location.WorldId != player.Map.Entry.Id)
                return true;

            var position = new Vector3(location.Position0, location.Position1, location.Position2);
            if (Vector2.Distance(new Vector2(position.X, position.Z), new Vector2(player.Position.X, player.Position.Z)) > location.Radius)
                return false;

            return location.MaxVerticalDistance <= 0f || MathF.Abs(position.Y - player.Position.Y) <= location.MaxVerticalDistance;
        }

        private static List<uint> GetTierGoals(ChallengeEntry entry)
        {
            // a gauge is filled to its own goal, not to the count of the tier of the tables
            if (Gauges.TryGetValue(entry.Id, out var gauge))
                return [gauge.Goal];

            var goals = new List<uint>();
            foreach (uint tierId in new[] { entry.ChallengeTierId00, entry.ChallengeTierId01, entry.ChallengeTierId02 })
            {
                ChallengeTierEntry tier = tierId != 0u ? GameTableManager.Instance.ChallengeTier.GetEntry(tierId) : null;
                if (tier != null)
                    goals.Add(tier.Count);
            }

            return goals;
        }

        private ServerChallengeUpdate.Challenge Build(PlayerChallenge challenge)
        {
            var message = new ServerChallengeUpdate.Challenge
            {
                ChallengeId         = challenge.Entry.Id,
                Type                = (ChallengeType)challenge.Entry.ChallengeTypeEnum,
                TargetGroupId       = challenge.Entry.Target,
                QualifyCount        = challenge.Count,
                QualityTotal        = challenge.Goal,
                CurrentCount        = challenge.Count,
                GoalCount           = challenge.Goal,
                ObjectiveCompletion = challenge.Count,
                CurrentTier         = challenge.CurrentTier,
                LastRewardTier      = challenge.LastRewardTier,
                CompletionCount     = challenge.CompletionCount,
                Unlocked            = true,
                Activated           = challenge.Activated,
                OnCooldown          = false,
                LeftArea            = challenge.LeftArea,
                TimeActivatedDt     = (uint)(challenge.Elapsed * 1000d),
                TimeTotalActive     = (uint)(ChallengeDuration * 1000d),
                TimeAreaFailDt      = (uint)(challenge.AreaTimer * 1000d),
                TimeTotalAreaFail   = (uint)(AreaFailDuration * 1000d)
            };

            for (int i = 0; i < message.TierGoalCount.Length && i < challenge.TierGoals.Count; i++)
                message.TierGoalCount[i] = challenge.TierGoals[i];

            return message;
        }

        private void SendUpdate(PlayerChallenge challenge)
        {
            var update = new ServerChallengeUpdate();
            update.ActiveChallenges.Add(Build(challenge));
            player.Session.EnqueueMessageEncrypted(update);
        }

        private void SendResult(PlayerChallenge challenge, ChallengeResult result, int data)
        {
            player.Session.EnqueueMessageEncrypted(new ServerChallengeResult
            {
                ChallengeId = (ushort)challenge.Entry.Id,
                Result      = result,
                Data        = data
            });
        }
    }
}
