using System.Collections;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Map;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.Quest;
using NexusForever.Game.Scan;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.PlayerPath;
using NexusForever.Game.Static.Reputation;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Model.PlayerPath;
using NexusForever.Network.World.Message.Static;
using NexusForever.Script.Template;
using NexusForever.Shared;
using NexusForever.Shared.Game;
using Path = NexusForever.Game.Static.PlayerPath.Path;
using NexusForever.Game.Abstract.Entity.Creature;

namespace NexusForever.Game.Entity
{
    public class PathManager : IPathManager
    {
        private static readonly NLog.ILogger log = NLog.LogManager.GetCurrentClassLogger();

        private const uint MaxPathCount = 4u;

        // Explorer mission types (PathTypeEnum 3): the ones of a zone's area / vista / surveillance missions and of its cartography mission
        private const uint ExplorerAreaMissionType = 15u;
        private const uint ExplorerCartographyMissionType = 16u;

        // Soldier mission type (PathTypeEnum 0) of the events (holdout, defend, timed...), whose ObjectId is a PathSoldierEvent
        private const uint SoldierEventMissionType = 0u;

        // Settler mission type (PathTypeEnum 1) of the hubs ("EXPANSION: Mystwood Forest"...: build the improvements of the depot), whose ObjectId is a PathSettlerHub
        private const uint SettlerHubMissionType = 19u;

        // Scientist mission type (PathTypeEnum 2) of the scan missions of the Everstar Grove, whose ObjectId is a PathScientistCreatureInfo
        private const uint ScientistScanMissionType = 2u;

        // BOTANY: Thrasher Ferns (1516) scans leave "Thrasher Bramble Seeds", that give this buff: "Thrasher Bramble Shield", 50% to hit back and make bleed
        private const uint ThrasherFernCreatureInfoId = 327u;
        private const uint BrambleShieldSpell4Id = 46999u;

        // BIOLOGY: Barkblight Eggs (1517): besides the poison cloud of the scan spell, a scanned egg lets out the pheromones ("Barkblight Pheromones Buff - M1517 - Skugg
        // Eggs", the Barkblights are not hostile for 30 seconds) or hatches a "Barkblight Biter"
        private const uint BarkblightEggCreatureInfoId = 328u;
        private const uint BarkblightPheromonesSpell4Id = 46986u;
        private const uint BarkblightBiterCreatureId = 27451u;
        private const uint MaxPathLevel = 30u;

        // first-pass Path XP reward for completing a mission - no PathMissionEntry field carries a reward
        // value directly (unlike quests, which have explicit XP fields), unverified amount, adjust after
        // testing in game
        private const uint MissionCompletionXp = 50u;

        private readonly IPlayer player;
        private readonly Dictionary<Path, IPathEntry> paths = new();
        private readonly Dictionary<uint, IPathMission> missions = new();

        // the scan reticle of the creatures that have one (creature guid, spell), cast once the creature is in sight and the client is done loading
        private readonly Dictionary<uint, uint> pendingReticles = [];

        // the creatures that came into sight: what the client is told about them can be lost when it is loading (a login, a teleport such as the one into the Arboretum) or
        // watching a cinematic (the Livingroot Keepers that show up when the one of Elderoot's death ends), so it is sent again a moment later, once the player is in the world
        private readonly HashSet<uint> pendingScanInfos = [];
        private readonly Dictionary<uint, uint> reticleCastingIds = [];
        private readonly UpdateTimer reticleTimer = new(1d);

        private uint? scanBotGuid;
        private uint scanBotProfileId;
        private UpdateTimer scanBotCooldownTimer = new(0d, false);

        // the creature that the scanbot is scanning, how long it takes and the cast that shows it
        private uint? scanTargetGuid;
        private double scanTimeLeft;
        private uint scanCastingId;

        // "EverstarGrove - Medical Scanbot Scan - Flavor Fluff": the scan of a scanbot, whose caster effect is the scan animation (also used by the scanbot of the
        // Deradune quest 5697, spell 31469) - the client data has no spell that is made for the scanbot of a Scientist
        private const uint ScanbotScanSpell4Id = 45403u;
        private const float ScanbotScanDistance = 3f;
        private const float ScanbotFlySpeed = 12f;

        private uint? activeExperimentationMissionId;
        private uint experimentationAttemptsRemaining;

        /// <summary>
        /// Create a new <see cref="IPathManager"/> from <see cref="IPlayer"/> database model.
        /// </summary>
        public PathManager(IPlayer owner, CharacterModel model)
        {
            player = owner;
            foreach (CharacterPathModel pathModel in model.Path)
                paths.Add((Path)pathModel.Path, new PathEntry(pathModel));

            foreach (CharacterPathMissionModel missionModel in model.PathMission)
                missions.Add(missionModel.PathMissionId, new PathMission(missionModel));

            Validate();
        }

        private void Validate()
        {
            if (paths.Count != MaxPathCount)
            {
                // sanity checks to make sure a player always has entries for all paths
                if (paths.Count == 0)
                    SetPathEntry(player.Path, PathCreate(player.Path, true));

                for (Path path = Path.Soldier; path <= Path.Explorer; path++)
                    if (GetPathEntry(path) == null)
                        SetPathEntry(path, PathCreate(path));
            }
        }

        /// <summary>
        /// Grant any level up rewards that weren't previously recorded as rewarded (eg. from a data import or
        /// an earlier bug) - <see cref="IPathEntry.LevelRewarded"/> should never trail the path's actual
        /// current level. Called from <see cref="SendInitialPackets"/> rather than the constructor/Validate,
        /// since granting rewards touches Inventory/SpellManager/TitleManager which aren't guaranteed to be
        /// initialised that early in player construction.
        /// </summary>
        private void GrantMissedLevelUpRewards()
        {
            foreach (IPathEntry entry in paths.Values)
            {
                uint currentLevel = GetCurrentLevel(entry.Path);

                // reward object ids only start at level 2 (see GrantLevelUpReward) - level 1 is the starting
                // level everyone already has, not something to "level up" into
                for (uint level = Math.Max((uint)entry.LevelRewarded + 1, 2u); level <= currentLevel; level++)
                    GrantLevelUpReward(entry.Path, level);
            }
        }

        /// <summary>
        /// Create a new <see cref="IPathEntry"/>.
        /// </summary>
        private IPathEntry PathCreate(Path path, bool unlocked = false)
        {
            if (path > Path.Explorer)
                return null;

            if (GetPathEntry(path) != null)
                throw new ArgumentException($"{path} is already added to the player!");

            var pathEntry = new PathEntry(
                player.CharacterId,
                path,
                unlocked
            );
            SetPathEntry(path, pathEntry);
            return pathEntry;
        }

        /// <summary>
        /// Checks to see if a <see cref="IPlayer"/>'s <see cref="Path"/> is active.
        /// </summary>
        public bool IsPathActive(Path pathToCheck)
        {
            return player.Path == pathToCheck;
        }

        /// <summary>
        /// Attempts to activate a <see cref="IPlayer"/>'s <see cref="Path"/>.
        /// </summary>
        public void ActivatePath(Path pathToActivate)
        {
            if (pathToActivate > Path.Explorer)
                throw new ArgumentException("Path is not recognised.");

            if (!IsPathUnlocked(pathToActivate))
                throw new ArgumentException("Path is not unlocked.");

            if (IsPathActive(pathToActivate))
                throw new ArgumentException("Path is already active.");

            player.Path = pathToActivate;

            SendServerPathActivateResult(GenericError.Ok);
            SendSetUnitPathTypePacket();
            SendPathLogPacket();
        }

        /// <summary>
        /// Checks to see if a <see cref="IPlayer"/>'s <see cref="Path"/> is mathced by a corresponding <see cref="PathUnlockedMask"/> flag.
        /// </summary>
        public bool IsPathUnlocked(Path pathToUnlock)
        {
            return GetPathEntry(pathToUnlock).Unlocked;
        }

        /// <summary>
        /// Attemps to adjust the <see cref="IPlayer"/>'s <see cref="PathUnlockedMask"/> status.
        /// </summary>
        public void UnlockPath(Path pathToUnlock)
        {
            if (pathToUnlock > Path.Explorer)
                throw new ArgumentException("Path is not recognised.");

            if (IsPathUnlocked(pathToUnlock))
                throw new ArgumentException("Path is already unlocked.");

            GetPathEntry(pathToUnlock).Unlocked = true;

            SendServerPathUnlockResult();
            SendPathLogPacket();
        }

        /// <summary>
        /// Add XP to the current <see cref="Path"/>.
        /// </summary>
        public void AddXp(uint xp)
        {
            if (xp == 0)
                throw new ArgumentException("XP must be greater than 0.");

            Path path = player.Path;

            if (GetCurrentLevel(path) < MaxPathLevel)
            {
                IPathEntry entry = GetPathEntry(path);

                checked
                {
                    entry.TotalXp += xp;
                }

                foreach (uint level in CheckForLevelUp(entry.TotalXp, xp))
                    GrantLevelUpReward(path, level);

                SendServerPathUpdateXp(entry.TotalXp);
            }

            // TODO: Reward Elder XP after achieving rank 30
        }

        /// <summary>
        /// Returns the <see cref="PathMissionState"/> of supplied path mission id, or <see cref="PathMissionState.NoMission"/> if it isn't known to this player.
        /// </summary>
        public PathMissionState GetMissionState(uint pathMissionId)
        {
            return missions.TryGetValue(pathMissionId, out IPathMission mission) ? mission.State : PathMissionState.NoMission;
        }

        /// <summary>
        /// Complete the supplied path mission of the player if it is started: the progress is told to the client and the Path XP of a mission is given.
        /// </summary>
        public void CompleteMission(uint pathMissionId)
        {
            if (!missions.TryGetValue(pathMissionId, out IPathMission mission) || mission.State != PathMissionState.Started)
                return;

            FinishMission(mission, GameTableManager.Instance.PathMission.GetEntry(pathMissionId));
        }

        /// <summary>
        /// Count an improvement that the Settler built (or paid for) at the depot of the supplied hub on its "EXPANSION" mission: it is complete once
        /// <see cref="PathSettlerHubEntry.MissionCount"/> are.
        /// </summary>
        public void ReportSettlerImprovementBuilt(uint hubId)
        {
            PathSettlerHubEntry hub = GameTableManager.Instance.PathSettlerHub.GetEntry(hubId);
            if (hub == null)
                return;

            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                PathMissionEntry entry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
                if (entry?.PathTypeEnum != 1u || entry.PathMissionTypeEnum != SettlerHubMissionType || entry.ObjectId != hubId)
                    continue;

                mission.ObjectiveCompletionFlags++;
                CompleteMissionIfSatisfied(mission, entry, hub.MissionCount);

                if (mission.State == PathMissionState.Complete)
                {
                    player.Session.EnqueueMessageEncrypted(new ServerPathSettlerHubReward
                    {
                        PathSettlerHubId = hubId
                    });
                }
            }
        }

        /// <summary>
        /// Activate the supplied path mission id for the player's current active <see cref="Path"/>.
        /// </summary>
        public void ActivateMission(uint pathMissionId)
        {
            PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(pathMissionId);
            if (missionEntry == null)
                throw new ArgumentException($"Path mission {pathMissionId} is not recognised.");

            if (missionEntry.PathTypeEnum != (uint)player.Path)
                throw new ArgumentException($"Path mission {pathMissionId} does not belong to {player.Path}.");

            if (missions.ContainsKey(pathMissionId))
                throw new ArgumentException($"Path mission {pathMissionId} is already active or complete.");

            var mission = new PathMission(player.CharacterId, pathMissionId, PathMissionState.Started);
            missions.Add(pathMissionId, mission);

            player.Session.EnqueueMessageEncrypted(new ServerPathMissionActivate
            {
                Missions = [BuildMission(mission, missionEntry)]
            });
        }

        /// <summary>
        /// Update progress of any active path missions matching supplied <see cref="PathMissionTrigger"/> and data.
        /// </summary>
        /// <remarks>
        /// Only resolves the "Creature2Id/TargetGroupId + Count" mission shape shared by
        /// <see cref="PathExplorerActivateEntry"/> (Explorer, PathMissionTypeEnum 17 - the only mapping wired
        /// up so far). Other subtypes (checklist-shaped Scientist/Settler entries, Soldier's Activate/
        /// Assassinate/SWAT variants which share this exact shape but need a different trigger) are added in
        /// their own phases to avoid completing a mission from the wrong kind of event.
        /// </remarks>
        public void MissionObjectiveUpdate(PathMissionTrigger trigger, uint creature2Id, uint targetGroupId, uint progress)
        {
            if (trigger != PathMissionTrigger.ActivateEntity)
                return;

            // snapshot since completing a mission removes nothing from `missions` itself (it stays recorded
            // as Complete), but keeps the pattern consistent with QuestManager.ObjectiveUpdate
            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
                if (missionEntry?.PathTypeEnum != 3u || missionEntry.PathMissionTypeEnum != 17u)
                    continue;

                PathExplorerActivateEntry activateEntry = GameTableManager.Instance.PathExplorerActivate.GetEntry(missionEntry.ObjectId);
                if (activateEntry == null)
                    continue;

                bool matches = (activateEntry.Creature2Id != 0u && activateEntry.Creature2Id == creature2Id)
                    || (activateEntry.TargetGroupId != 0u && activateEntry.TargetGroupId == targetGroupId);
                if (!matches)
                    continue;

                mission.ObjectiveCompletionFlags = Math.Min(mission.ObjectiveCompletionFlags + progress, activateEntry.Count);
                CompleteMissionIfSatisfied(mission, missionEntry, activateEntry.Count);
            }
        }

        private void CompleteMissionIfSatisfied(IPathMission mission, PathMissionEntry missionEntry, uint requiredCount)
        {
            if (mission.ObjectiveCompletionFlags < requiredCount)
                SendMissionProgress(mission, missionEntry);
            else
                FinishMission(mission, missionEntry);
        }

        /// <summary>
        /// Same as <see cref="CompleteMissionIfSatisfied"/> but for bitmask-shaped objectives (eg. Explorer
        /// node-reach, one bit per <see cref="PathMissionEntry.WorldLocation2Id00"/>-style slot) rather than a
        /// plain numeric count.
        /// </summary>
        private void CompleteMissionIfMaskSatisfied(IPathMission mission, PathMissionEntry missionEntry, uint requiredMask)
        {
            if ((mission.ObjectiveCompletionFlags & requiredMask) != requiredMask)
                SendMissionProgress(mission, missionEntry);
            else
                FinishMission(mission, missionEntry);
        }

        private void SendMissionProgress(IPathMission mission, PathMissionEntry missionEntry)
        {
            player.Session.EnqueueMessageEncrypted(new ServerPathMissionUpdate
            {
                Mission = BuildMission(mission, missionEntry)
            });
            player.Session.EnqueueMessageEncrypted(new ServerPathMissionAdvanced
            {
                PathMissionId = (ushort)mission.PathMissionId
            });
        }

        private void FinishMission(IPathMission mission, PathMissionEntry missionEntry)
        {
            mission.Completed = true;
            mission.State     = PathMissionState.Complete;

            player.Session.EnqueueMessageEncrypted(new ServerPathMissionUpdate
            {
                Mission = BuildMission(mission, missionEntry)
            });

            AddXp(MissionCompletionXp);

            // an Explorer mission shows the part of the map where it was done, which moves the cartography mission along
            if (missionEntry.PathTypeEnum == 3u && missionEntry.PathMissionTypeEnum != ExplorerCartographyMissionType)
            {
                uint location = GetExplorerNodeLocations(missionEntry).FirstOrDefault(l => l != 0u);
                WorldLocation2Entry locationEntry = location != 0u ? GameTableManager.Instance.WorldLocation2.GetEntry(location) : null;
                if (locationEntry != null)
                    player.ZoneMapManager.RevealAt(new System.Numerics.Vector3(locationEntry.Position0, locationEntry.Position1, locationEntry.Position2));
            }
        }

        /// <summary>
        /// Update progress of an Explorer path mission's node-reach objective, as self-reported by the client
        /// once it detects the player entered a node's radius (see <see cref="PathMissionEntry.WorldLocation2Id00"/>-
        /// style slots). Not independently verified server-side - the client already runs this same proximity
        /// check locally using its own copy of WorldLocation2 data to decide when to send the report at all.
        /// </summary>
        public void ReportExplorerNodeProgress(uint pathMissionId, uint nodeIndex)
        {
            if (!missions.TryGetValue(pathMissionId, out IPathMission mission) || mission.State != PathMissionState.Started)
                return;

            PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(pathMissionId);
            if (missionEntry?.PathTypeEnum != 3u)
                return;

            uint[] locations = GetExplorerNodeLocations(missionEntry);
            if (nodeIndex >= locations.Length || locations[nodeIndex] == 0u)
                return;

            uint requiredMask = 0u;
            for (int i = 0; i < locations.Length; i++)
                if (locations[i] != 0u)
                    requiredMask |= 1u << i;

            mission.ObjectiveCompletionFlags |= 1u << (int)nodeIndex;
            CompleteMissionIfMaskSatisfied(mission, missionEntry, requiredMask);
        }

        /// <summary>
        /// Return the WorldLocation2 ids that an Explorer mission asks the player to reach, one per node index of <see cref="ClientPathExplorerProgressReport"/>.
        /// </summary>
        /// <remarks>
        /// Most missions carry them in their own WorldLocation2Id slots (Deradune's surveillance missions do). The area missions of Everstar Grove (type 15,
        /// "VISTA" and "SURVEILLANCE") leave the slots empty and list their nodes in <see cref="PathExplorerNodeEntry"/>, whose PathExplorerAreaId is the
        /// mission's ObjectId; the node index is assumed to be the position in the order of the node ids (every one of those areas has a single node).
        /// </remarks>
        private static uint[] GetExplorerNodeLocations(PathMissionEntry missionEntry)
        {
            uint[] locations = [missionEntry.WorldLocation2Id00, missionEntry.WorldLocation2Id01, missionEntry.WorldLocation2Id02, missionEntry.WorldLocation2Id03];
            if (locations.Any(l => l != 0u) || missionEntry.PathMissionTypeEnum != ExplorerAreaMissionType)
                return locations;

            return GameTableManager.Instance.PathExplorerNode.Entries
                .Where(n => n.PathExplorerAreaId == missionEntry.ObjectId)
                .OrderBy(n => n.Id)
                .Select(n => n.WorldLocation2Id)
                .Take(32)
                .ToArray();
        }

        /// <summary>
        /// Mark an Explorer path mission's power-map minigame as complete, as self-reported by the client once
        /// its local collection minigame finishes - <see cref="ClientPathExplorerPowerMapProgress"/> carries no
        /// partial-progress data, only a completion signal.
        /// </summary>
        public void ReportExplorerPowerMapComplete(uint pathMissionId)
        {
            if (!missions.TryGetValue(pathMissionId, out IPathMission mission) || mission.State != PathMissionState.Started)
                return;

            PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(pathMissionId);
            if (missionEntry?.PathTypeEnum != 3u)
                return;

            mission.ObjectiveCompletionFlags = 1u;
            CompleteMissionIfMaskSatisfied(mission, missionEntry, 1u);
        }

        /// <summary>
        /// Update progress of an Explorer scavenger hunt mission, as self-reported by the client once it
        /// finishes a "Searching" cast near one of the hunt's clues.
        /// </summary>
        /// <remarks>
        /// First-pass simplification: the client already checks the clue's own <see cref="PathExplorerScavengerClueEntry.ActiveRadius"/>
        /// locally before sending this report at all (that's what selects which <see cref="ClientPathExplorerCastSearching.PathExplorerScavengerClueId"/>
        /// gets sent), so simply receiving this report for a clue belonging to an active hunt is treated as
        /// "found" outright - <see cref="ClientPathExplorerCastSearching.SearchRadiusBand"/> (a 4-tier hot/cold
        /// value) isn't factored in yet, since its exact "found" threshold isn't confirmed against real data.
        /// </remarks>
        public void ReportExplorerSearching(uint clueId)
        {
            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
                if (missionEntry?.PathTypeEnum != 3u || missionEntry.PathMissionTypeEnum != 13u)
                    continue;

                PathExplorerScavengerHuntEntry huntEntry = GameTableManager.Instance.PathExplorerScavengerHunt.GetEntry(missionEntry.ObjectId);
                if (huntEntry == null)
                    continue;

                uint[] clues =
                [
                    huntEntry.PathExplorerScavengerClueId00, huntEntry.PathExplorerScavengerClueId01,
                    huntEntry.PathExplorerScavengerClueId02, huntEntry.PathExplorerScavengerClueId03,
                    huntEntry.PathExplorerScavengerClueId04, huntEntry.PathExplorerScavengerClueId05,
                    huntEntry.PathExplorerScavengerClueId06
                ];

                int slot = Array.IndexOf(clues, clueId);
                if (slot < 0)
                    continue;

                uint requiredMask = 0u;
                for (int i = 0; i < clues.Length; i++)
                    if (clues[i] != 0u)
                        requiredMask |= 1u << i;

                mission.ObjectiveCompletionFlags |= 1u << slot;

                bool wasComplete = mission.Completed;
                CompleteMissionIfMaskSatisfied(mission, missionEntry, requiredMask);

                if (!wasComplete && mission.Completed && huntEntry.Spell4IdRelic > 0u)
                {
                    Spell4Entry spell4Entry = GameTableManager.Instance.Spell4.GetEntry(huntEntry.Spell4IdRelic);
                    if (spell4Entry != null)
                        player.SpellManager.AddSpell(spell4Entry.Spell4BaseIdBaseSpell);
                }

                // a clue id only ever belongs to one hunt at a time
                return;
            }
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            scanBotCooldownTimer.Update(lastTick);

            if (scanTargetGuid != null)
            {
                scanTimeLeft -= lastTick;
                if (scanTimeLeft <= 0d)
                {
                    uint unitId = scanTargetGuid.Value;
                    scanTargetGuid = null;
                    EndScanbotScan(unitId);
                    ScanUnit(unitId);
                }
            }

            if (pendingReticles.Count > 0 || pendingScanInfos.Count > 0)
            {
                reticleTimer.Update(lastTick);
                if (reticleTimer.HasElapsed)
                {
                    reticleTimer.Reset();
                    if (!player.IsLoading && player.CinematicManager.CurrentCinematic == null)
                    {
                        SendPendingScanInfos();
                        CastReticles();
                    }
                }
            }

            if (missionSyncTimer != null)
            {
                missionSyncTimer.Update(lastTick);
                if (missionSyncTimer.HasElapsed)
                {
                    missionSyncTimer = null;
                    SyncMissions();
                }
            }
        }

        // the client ignores the missions that it is sent while it is still loading: they are sent a moment after the loading screen is gone
        private static readonly TimeSpan MissionSyncDelay = TimeSpan.FromSeconds(2d);
        private UpdateTimer missionSyncTimer;

        /// <summary>
        /// The quest of the Path recruiter of an episode, completed to unlock its missions ("there are four missions for you in Everstar Grove").
        /// </summary>
        /// <remarks>
        /// Only the episodes whose recruiter is known are listed (Explorers Union, Wennie, for the Explorer episode of the Everstar Grove), the missions
        /// of the others are started by entering the zone, as before.
        /// </remarks>
        private static readonly Dictionary<uint /*episode*/, ushort /*quest*/> EpisodeUnlockQuests = new()
        {
            { 236u, 10075 },
            { 234u, 10076 },
            { 233u, 10078 },
            { 235u, 10077 },

            // the Northern Wilds: Explorers Union (Wennie) 10065, Exile Academy of Science (Mikael) 10066, The Pioneering League (Vales) 10067, Free Companies of Nexus (Benzaga) 10068
            { 9u, 10065 },
            { 28u, 10066 },
            { 82u, 10067 },
            { 8u, 10068 }
        };

        private bool IsEpisodeUnlocked(PathEpisodeEntry episode)
        {
            return !EpisodeUnlockQuests.TryGetValue(episode.Id, out ushort questId)
                || player.QuestManager.GetQuestState(questId) == NexusForever.Game.Static.Quest.QuestState.Completed;
        }

        /// <summary>
        /// Invoked when the loading screen of the player is removed.
        /// </summary>
        public void OnEnteredWorld()
        {
            missionSyncTimer = new UpdateTimer(MissionSyncDelay);
        }

        /// <summary>
        /// Invoked when the player completed a quest.
        /// </summary>
        public void OnQuestCompleted(ushort questId)
        {
            // the recruiter of the zone: its missions are there from now on
            if (!player.IsLoading && EpisodeUnlockQuests.ContainsValue(questId))
                SyncMissions();
        }

        /// <summary>
        /// Start the missions of the zone of the player and tell the client about the episode and every mission of the player.
        /// </summary>
        private void SyncMissions()
        {
            StartMissionsOfCurrentZone();
            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                UpdateCartography(mission, false);
                UpdateScan(mission, false);
            }

            // the episode of the zone first: a mission of an episode that the client does not know yet may be ignored
            SendCurrentEpisode();

            List<Mission> known = missions.Values
                .Select(m => (mission: m, entry: GameTableManager.Instance.PathMission.GetEntry(m.PathMissionId)))
                .Where(m => m.entry != null)
                .Select(m => BuildMission(m.mission, m.entry))
                .ToList();
            if (known.Count == 0)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerPathMissionActivate { Missions = known });

            // what the client shows of a cartography mission, its percentage, comes from its progress
            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                PathMissionEntry entry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
                if (entry?.PathTypeEnum == 3u && entry.PathMissionTypeEnum == ExplorerCartographyMissionType)
                    SendMissionProgress(mission, entry);
            }
        }

        /// <summary>
        /// Spawn a Scientist path scanbot for the player, using the PathScientistScanBotProfile id supplied.
        /// </summary>
        /// <remarks>
        /// First-pass: the scanbot is a plain <see cref="IPetEntity"/> that follows the player like a vanity
        /// pet. Real scanbot behaviour (autonomously seeking scannable creatures within
        /// <see cref="PathScientistScanBotProfileEntry.MaxSeekDistance"/>) isn't implemented yet.
        /// </remarks>
        public void RequestScanbot(uint scanBotProfileId)
        {
            if (player.Path != Path.Scientist)
                return;

            // "sent... when there is no scanbot present" per the client message's own doc comment
            if (scanBotGuid != null)
                return;

            if (scanBotCooldownTimer.IsTicking)
                return;

            PathScientistScanBotProfileEntry profileEntry = GameTableManager.Instance.PathScientistScanBotProfile.GetEntry(scanBotProfileId);
            if (profileEntry == null)
                return;

            ICreatureInfo creatureInfo = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>().GetCreatureInfo(profileEntry.Creature2Id);
            if (creatureInfo == null)
                return;

            IEntityFactory entityFactory = LegacyServiceProvider.Provider.GetService<IEntityFactory>();
            IPetEntity scanBot = entityFactory.CreateEntity<IPetEntity>();
            scanBot.IsScanBot = true;
            scanBot.Initialise(player, creatureInfo);

            this.scanBotProfileId = scanBotProfileId;
            scanBot.AddToMap(player.Map, player.Position);
        }

        /// <summary>
        /// Invoked once a requested scanbot has actually been added to the map and been assigned a real guid
        /// (<see cref="IBaseMap.EnqueueAdd"/> only queues the add, so the guid isn't known at request time).
        /// </summary>
        public void OnScanBotAdded(uint guid)
        {
            scanBotGuid = guid;

            player.Session.EnqueueMessageEncrypted(new ServerPathScientistScanbotState
            {
                ScanbotUnitId     = guid,
                ScanbotCooldownMS = 0u
            });
        }

        /// <summary>
        /// Dismiss the player's active scanbot, if any, and start its cooldown.
        /// </summary>
        public void DismissScanbot()
        {
            if (scanBotGuid == null)
                return;

            IPetEntity scanBot = player.GetVisible<IPetEntity>(scanBotGuid.Value);
            scanBot?.RemoveFromMap();
            scanBotGuid = null;
            scanTargetGuid = null;

            // first-pass: always uses the profile's minimum cooldown - real client behaviour for where in the
            // Min/MaxCooldownTimeMs range a dismissed scanbot lands isn't confirmed against real data
            PathScientistScanBotProfileEntry profileEntry = GameTableManager.Instance.PathScientistScanBotProfile.GetEntry(scanBotProfileId);
            uint cooldownMs = profileEntry?.MinCooldownTimeMs ?? 0u;
            scanBotCooldownTimer = new UpdateTimer(cooldownMs / 1000d, true);

            player.Session.EnqueueMessageEncrypted(new ServerPathScientistScanbotState
            {
                ScanbotUnitId     = 0u,
                ScanbotCooldownMS = cooldownMs
            });
        }

        /// <summary>
        /// Re-check every active Scientist Datacube Discovery mission (PathTypeEnum 2, PathMissionTypeEnum 24)
        /// against the player's current <see cref="IDatacubeManager"/> state - call after any datacube/
        /// datacube volume is granted (see <see cref="SimpleEntity.OnActivate"/>/<see cref="SimpleEntity.OnActivateCast"/>).
        /// </summary>
        /// <remarks>
        /// <see cref="PathScientistDatacubeDiscoveryEntry"/> carries no explicit required-count field, only a
        /// <see cref="PathScientistDatacubeDiscoveryEntry.WorldZoneId"/> - first-pass interpretation (confirmed
        /// against real data: the number of <see cref="DatacubeEntry"/> rows per zone matches real zone sizes,
        /// e.g. Deradune=34, Algoroc=35) is that the mission requires every datacube in that zone to be unlocked.
        /// </remarks>
        public void ReportDatacubeProgress()
        {
            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
                if (missionEntry?.PathTypeEnum != 2u || missionEntry.PathMissionTypeEnum != 24u)
                    continue;

                PathScientistDatacubeDiscoveryEntry discoveryEntry = GameTableManager.Instance.PathScientistDatacubeDiscovery.GetEntry(missionEntry.ObjectId);
                if (discoveryEntry == null)
                    continue;

                List<DatacubeEntry> zoneDatacubes = GameTableManager.Instance.Datacube.Entries
                    .Where(d => d.WorldZoneId == discoveryEntry.WorldZoneId)
                    .ToList();
                if (zoneDatacubes.Count == 0)
                    continue;

                uint unlockedCount = (uint)zoneDatacubes.Count(d => player.DatacubeManager.GetDatacube((ushort)d.Id, DatacubeType.Datacube) != null);

                mission.ObjectiveCompletionFlags = unlockedCount;
                CompleteMissionIfSatisfied(mission, missionEntry, (uint)zoneDatacubes.Count);
            }
        }

        /// <summary>
        /// Start a Scientist Experimentation attempt (PathTypeEnum 2, PathMissionTypeEnum 22) for the supplied
        /// active path mission id, sending the mission's 4 sample choices to the client.
        /// </summary>
        /// <remarks>
        /// No confirmed real-world trigger (NPC/object) exists for this mission subtype in the available data -
        /// <see cref="PathScientistExperimentationEntry"/> carries no Creature2Id/TargetGroupId, unlike Explorer's
        /// Activate missions. Exposed directly (via the <c>!path experimentation</c> GM command) rather than
        /// guessing an unconfirmed interaction hook.
        /// </remarks>
        public void RequestExperimentation(uint pathMissionId)
        {
            if (!missions.TryGetValue(pathMissionId, out IPathMission mission) || mission.State != PathMissionState.Started)
                return;

            PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(pathMissionId);
            if (missionEntry?.PathTypeEnum != 2u || missionEntry.PathMissionTypeEnum != 22u)
                return;

            PathScientistExperimentationEntry experimentationEntry = GameTableManager.Instance.PathScientistExperimentation.GetEntry(missionEntry.ObjectId);
            if (experimentationEntry == null)
                return;

            uint[] patternIds = GameTableManager.Instance.PathScientistExperimentationPattern.Entries
                .Where(p => p.PathScientistExperimentationId == missionEntry.ObjectId)
                .Select(p => p.Id)
                .ToArray();
            if (patternIds.Length != 4)
                return;

            activeExperimentationMissionId  = pathMissionId;
            experimentationAttemptsRemaining = experimentationEntry.NumAttempts;

            player.Session.EnqueueMessageEncrypted(new ServerPathScientistExperimentationInvoke
            {
                UnitId        = 0u, // no confirmed source for this - see IPathMission.ObjectiveCompletionFlags-style remarks elsewhere
                CurrentPattern = patternIds
            });
        }

        /// <summary>
        /// Submit an Experimentation attempt for the player's currently active Experimentation session, if any.
        /// </summary>
        /// <remarks>
        /// First-pass: no data anywhere encodes a "correct" pattern/order to guess (<see cref="PathScientistExperimentationEntry"/>
        /// only carries <see cref="PathScientistExperimentationEntry.NumAttempts"/>) - submitting exactly the
        /// mission's own 4 valid pattern ids (any order) completes it. Attempts exhausted without a match simply
        /// clears the session (no permanent mission failure is modelled - unconfirmed what the real client expects here).
        /// </remarks>
        public void AttemptExperimentation(List<uint> choices)
        {
            if (activeExperimentationMissionId is not uint pathMissionId)
                return;

            if (!missions.TryGetValue(pathMissionId, out IPathMission mission) || mission.State != PathMissionState.Started)
            {
                activeExperimentationMissionId = null;
                return;
            }

            PathMissionEntry missionEntry = GameTableManager.Instance.PathMission.GetEntry(pathMissionId);
            if (missionEntry == null)
            {
                activeExperimentationMissionId = null;
                return;
            }

            HashSet<uint> validPatternIds = GameTableManager.Instance.PathScientistExperimentationPattern.Entries
                .Where(p => p.PathScientistExperimentationId == missionEntry.ObjectId)
                .Select(p => p.Id)
                .ToHashSet();

            if (validPatternIds.Count > 0 && choices.Count == validPatternIds.Count && validPatternIds.SetEquals(choices))
            {
                activeExperimentationMissionId = null;
                mission.ObjectiveCompletionFlags = 1u;
                CompleteMissionIfSatisfied(mission, missionEntry, 1u);
                return;
            }

            if (experimentationAttemptsRemaining > 0)
                experimentationAttemptsRemaining--;

            if (experimentationAttemptsRemaining == 0)
                activeExperimentationMissionId = null;
        }

        private Mission BuildMission(IPathMission mission, PathMissionEntry missionEntry)
        {
            return new Mission
            {
                PathMissionId            = mission.PathMissionId,
                Completed                = mission.Completed,
                ObjectiveCompletionFlags = mission.ObjectiveCompletionFlags,
                StateFlags               = 0u, // semantics unconfirmed, see IPathMission.ObjectiveCompletionFlags remarks
                State                    = mission.State,
                GiverUnitId              = 0u // recomputed at send-time once a giver-lookup exists, not persisted
            };
        }

        /// <summary>
        /// Get the current <see cref="Path"/> level for the <see cref="IPlayer"/>.
        /// </summary>
        private uint GetCurrentLevel(Path path)
        {
            return GameTableManager.Instance.PathLevel.Entries
                .Last(x => x.PathXP <= paths[path].TotalXp && x.PathTypeEnum == (uint)path).PathLevel;
        }

        /// <summary>
        /// Returns the current level of the player's active <see cref="Path"/>, or 0 if no path is active.
        /// </summary>
        public uint GetCurrentLevel()
        {
            return player.Path == Path.None ? 0u : GetCurrentLevel(player.Path);
        }

        /// <summary>
        /// Returns the count of completed path missions belonging to the supplied PathEpisodeId.
        /// </summary>
        public uint GetCompletedMissionCount(uint pathEpisodeId)
        {
            return (uint)missions.Values.Count(m =>
                m.State == PathMissionState.Complete
                && GameTableManager.Instance.PathMission.GetEntry(m.PathMissionId)?.PathEpisodeId == pathEpisodeId);
        }

        /// <summary>
        /// Get the level based on an amount of XP.
        /// </summary>
        /// <param name="xp">The XP value to get the level by</param>
        private uint GetLevelByExperience(uint xp)
        {
            return GameTableManager.Instance.PathLevel.Entries
                .Last(x => x.PathXP <= xp && x.PathTypeEnum == (uint)player.Path).PathLevel;
        }

        /// <summary>
        /// Check to see if a level up should happen based on current XP and XP just earned.
        /// </summary>
        /// <param name="totalXp">Path XP after XP earned has been applied</param>
        /// <param name="xpGained">XP just earned</param>
        private IEnumerable<uint> CheckForLevelUp(uint totalXp, uint xpGained)
        {
            uint currentLevel = GetLevelByExperience(totalXp - xpGained);
            return GameTableManager.Instance.PathLevel.Entries
                .Where(x => x.PathLevel > currentLevel && x.PathXP <= totalXp && x.PathTypeEnum == (uint)player.Path)
                .Select(e => e.PathLevel);
        }

        /// <summary>
        /// Grants a player a level up reward for a <see cref="Path"/> and level
        /// </summary>
        /// <param name="path">The path to grant the reward for</param>
        /// <param name="level">The level to grant the reward for</param>
        private void GrantLevelUpReward(Path path, uint level)
        {
            // TODO: look at this in more in depth, might be a better way to handle
            uint baseRewardObjectId = (uint)path * MaxPathLevel + 7u; // 7 is the base offset
            uint pathRewardObjectId = baseRewardObjectId + Math.Clamp(level - 2, 0, 29); // level - 2 is used because the objectIDs start at level 2 and a -2 offset was needed

            IEnumerable<PathRewardEntry> pathRewardEntries = GameTableManager.Instance.PathReward.Entries
                .Where(x => x.ObjectId == pathRewardObjectId);
            foreach (PathRewardEntry pathRewardEntry in pathRewardEntries)
            {
                if (pathRewardEntry.PathRewardFlags > 0)
                    continue;

                if (pathRewardEntry.PathRewardTypeEnum != 0)
                    continue;

                if (pathRewardEntry.Item2Id == 0 && pathRewardEntry.Spell4Id == 0 && pathRewardEntry.CharacterTitleId == 0)
                    continue;

                if (pathRewardEntry.PrerequisiteId > 0 && !PrerequisiteManager.Instance.Meets(player, pathRewardEntry.PrerequisiteId))
                    continue;

                GrantPathReward(pathRewardEntry);
            }

            GetPathEntry(path).LevelRewarded = (byte)level;
            player.CastSpell(53234, new Spell.SpellParameters());
        }

        /// <summary>
        /// Grant the <see cref="IPlayer"/> rewards from the <see cref="PathRewardEntry"/>
        /// </summary>
        /// <param name="pathRewardEntry">The entry containing items, spells, or titles, to be rewarded"/></param>
        private void GrantPathReward(PathRewardEntry pathRewardEntry)
        {
            if (pathRewardEntry == null)
                throw new ArgumentNullException();

            // TODO: Check if there's bag space. Otherwise queue? Or is there an overflow inventory?
            if (pathRewardEntry.Item2Id > 0)
                player.Inventory.ItemCreate(InventoryLocation.Inventory, pathRewardEntry.Item2Id, 1, ItemUpdateReason.PathReward);

            if (pathRewardEntry.Spell4Id > 0)
            {
                Spell4Entry spell4Entry = GameTableManager.Instance.Spell4.GetEntry(pathRewardEntry.Spell4Id);
                player.SpellManager.AddSpell(spell4Entry.Spell4BaseIdBaseSpell);
            }

            if (pathRewardEntry.CharacterTitleId > 0)
                player.TitleManager.AddTitle((ushort)pathRewardEntry.CharacterTitleId);

            if (pathRewardEntry.Quest2Id > 0)
            {
                IQuestInfo questInfo = GlobalQuestManager.Instance.GetQuestInfo((ushort)pathRewardEntry.Quest2Id);
                if (questInfo != null)
                    player.QuestManager.QuestAdd(questInfo);
            }
        }

        private PathUnlockedMask GetPathUnlockedMask()
        {
            PathUnlockedMask mask = PathUnlockedMask.None;
            foreach (IPathEntry entry in paths.Values)
                if (entry.Unlocked)
                    mask |= (PathUnlockedMask)(1 << (int)entry.Path);

            return mask;
        }

        /// <summary>
        /// Execute a DB Save of the <see cref="CharacterContext"/>
        /// </summary>
        public void Save(CharacterContext context)
        {
            foreach (IPathEntry pathEntry in paths.Values)
                pathEntry.Save(context);

            foreach (IPathMission mission in missions.Values)
                mission.Save(context);
        }

        public void SendInitialPackets()
        {
            GrantMissedLevelUpRewards();
            SendPathLogPacket();

            // the missions are sent once the loading screen is gone, see OnEnteredWorld
        }

        /// <summary>
        /// Tell the client which episode of its path covers the zone the player is in.
        /// </summary>
        /// <remarks>
        /// The mission tracker of the client ("Explorer Missions", "Available Missions") only lists the missions of this current episode, so without it
        /// the missions that were started were never shown. TODO: nothing is sent for a zone that has no episode, the client then keeps the previous one;
        /// not compared to retail.
        /// </remarks>
        private void SendCurrentEpisode()
        {
            if (player.Path == Path.None || player.Zone == null)
                return;

            var zones = new HashSet<uint>();
            WorldZoneEntry zone = player.Zone;
            for (int depth = 0; zone != null && depth < 8; depth++)
            {
                zones.Add(zone.Id);
                zone = zone.ParentZoneId != 0u ? GameTableManager.Instance.WorldZone.GetEntry(zone.ParentZoneId) : null;
            }

            PathEpisodeEntry episode = GameTableManager.Instance.PathEpisode.Entries
                .FirstOrDefault(e => e.PathTypeEnum == (uint)player.Path && zones.Contains(e.WorldZoneId) && IsEpisodeUnlocked(e));
            if (episode == null)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerPathSetCurrentEpisode
            {
                PathEpisodeId = (ushort)episode.Id
            });
        }

        /// <summary>
        /// Invoked when the player moves to a new zone.
        /// </summary>
        public void OnZoneUpdate()
        {
            // while the player loads, SendInitialPackets starts the missions and sends them together with the ones the player already has
            if (player.IsLoading)
                return;

            List<IPathMission> started = StartMissionsOfCurrentZone();

            // what the Settlers built in the zone
            Settler.SettlerManager.SendStatuses(player);

            // the episode of the zone first: a mission of an episode that the client does not know yet may be ignored
            SendCurrentEpisode();

            if (started.Count > 0)
            {
                foreach (IPathMission mission in started)
                {
                    UpdateCartography(mission, false);
                    UpdateScan(mission, false);
                }

                player.Session.EnqueueMessageEncrypted(new ServerPathMissionActivate
                {
                    Missions = started
                        .Select(m => BuildMission(m, GameTableManager.Instance.PathMission.GetEntry(m.PathMissionId)))
                        .ToList()
                });
            }
        }

        /// <summary>
        /// Start the missions of the episodes of the player's path that cover the zone the player is in (an episode covers all the zones under its own, the
        /// Everstar Grove episodes cover the Elderoot Refuge, the Blighted Glen, ...) and that nothing else has to unlock, and return the ones that started.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Only the mission types that the server can complete are started, which for now is the Explorer ones of an area (15) and of a cartography (16): a
        /// mission that nothing can finish would only sit in the Path log. The other types, the ones that a creature unlocks
        /// (<see cref="PathMissionEntry.Creature2IdUnlock"/>) and the ones of the other zones' episodes that were only ever started by the
        /// <c>!path</c> command keep working as before.
        /// </para>
        /// <para>
        /// TODO: not compared to retail, which may also wait for the player to accept them.
        /// </para>
        /// </remarks>
        private List<IPathMission> StartMissionsOfCurrentZone()
        {
            var started = new List<IPathMission>();
            if (player.Path == Path.None || player.Zone == null)
                return started;

            var zones = new HashSet<uint>();
            WorldZoneEntry zone = player.Zone;
            for (int depth = 0; zone != null && depth < 8; depth++)
            {
                zones.Add(zone.Id);
                zone = zone.ParentZoneId != 0u ? GameTableManager.Instance.WorldZone.GetEntry(zone.ParentZoneId) : null;
            }

            foreach (PathEpisodeEntry episode in GameTableManager.Instance.PathEpisode.Entries
                .Where(e => e.PathTypeEnum == (uint)player.Path && zones.Contains(e.WorldZoneId) && IsEpisodeUnlocked(e)))
            {
                foreach (PathMissionEntry entry in GameTableManager.Instance.PathMission.Entries
                    .Where(m => m.PathEpisodeId == episode.Id && m.PathTypeEnum == (uint)player.Path))
                {
                    if (missions.ContainsKey(entry.Id) || !IsStartedByZone(entry) || entry.Creature2IdUnlock != 0u)
                        continue;

                    if (!IsMissionOfPlayerFaction(entry))
                        continue;

                    // the mission of a hub is there in the zone of the hub only
                    if (entry.PathTypeEnum == 1u && entry.PathMissionTypeEnum == SettlerHubMissionType)
                    {
                        PathSettlerHubEntry hub = GameTableManager.Instance.PathSettlerHub.GetEntry(entry.ObjectId);
                        if (hub == null || !zones.Contains(hub.WorldZoneId))
                            continue;
                    }

                    if (entry.PrerequisiteId != 0u && !PrerequisiteManager.Instance.Meets(player, entry.PrerequisiteId))
                        continue;

                    var mission = new PathMission(player.CharacterId, entry.Id, PathMissionState.Started);
                    missions.Add(entry.Id, mission);
                    started.Add(mission);
                }
            }

            return started;
        }

        private static bool IsStartedByZone(PathMissionEntry entry)
        {
            // the Soldier missions of a zone (PathTypeEnum 0, PathMissionTypeEnum 0: the events, started with the beacon of the mission) are there once the zone is entered, like the
            // Explorer ones. So are the scan missions of the Scientist whose creatures the server can scan (the Everstar Grove ones: the Firestorm Fuel cannot even be selected
            // before its mission is there; the video has them start with the first scan, the user asked for the zone)
            return (entry.PathTypeEnum == 3u
                    && (entry.PathMissionTypeEnum == ExplorerAreaMissionType || entry.PathMissionTypeEnum == ExplorerCartographyMissionType))
                || (entry.PathTypeEnum == 0u && entry.PathMissionTypeEnum == SoldierEventMissionType)
                || (entry.PathTypeEnum == 1u && entry.PathMissionTypeEnum == SettlerHubMissionType)
                || (entry.PathTypeEnum == 2u && entry.PathMissionTypeEnum == ScientistScanMissionType
                    && ScannableCreatures.TryGetTargetByInfo(entry.ObjectId, out _));
        }

        /// <summary>
        /// PathMissionFactionEnum: 1 for the missions of the Exile zones (Everstar Grove), 2 for the Dominion ones (Deradune), 0 for both (checked on both zones).
        /// </summary>
        private bool IsMissionOfPlayerFaction(PathMissionEntry entry)
        {
            return entry.PathMissionFactionEnum switch
            {
                1u => player.Faction1 == Faction.Exile,
                2u => player.Faction1 == Faction.Dominion,
                _  => true
            };
        }

        /// <summary>
        /// Update the Explorer Cartography missions (PathMissionTypeEnum 16) of the supplied map zone with how much of the zone map the player has explored.
        /// </summary>
        public void ReportCartographyProgress(uint mapZoneId)
        {
            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
            {
                PathMissionEntry entry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
                if (entry?.PathTypeEnum == 3u && entry.PathMissionTypeEnum == ExplorerCartographyMissionType && entry.ObjectId == mapZoneId)
                    UpdateCartography(mission, true);
            }
        }

        /// <summary>
        /// A Cartography mission is the exploration of a zone map (its ObjectId is the MapZone id, 27 for Everstar Grove): its progress is the percentage of
        /// the map that the player has explored, and it is complete when the whole map is.
        /// </summary>
        private void UpdateCartography(IPathMission mission, bool send)
        {
            PathMissionEntry entry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
            if (entry?.PathTypeEnum != 3u || entry.PathMissionTypeEnum != ExplorerCartographyMissionType)
                return;

            IZoneMap zoneMap = player.ZoneMapManager.GetZoneMap((ushort)entry.ObjectId);
            if (zoneMap == null)
                return;

            if (zoneMap.IsComplete)
            {
                mission.ObjectiveCompletionFlags = 100u;
                if (send)
                    FinishMission(mission, entry);
                else
                {
                    mission.Completed = true;
                    mission.State     = PathMissionState.Complete;
                }

                return;
            }

            uint percent = (uint)zoneMap.GetExploredPercent();
            if (percent == mission.ObjectiveCompletionFlags)
                return;

            mission.ObjectiveCompletionFlags = percent;
            if (send)
                SendMissionProgress(mission, entry);
        }

        /// <summary>
        /// Invoked when the Scientist uses their path action (the G key, the Scan button of the tracker) while their scanbot is out: the scanbot scans the
        /// creature that the Scientist has selected, or is dismissed when there is nothing to scan.
        /// </summary>
        /// <remarks>
        /// The client sends <see cref="ClientPathScientistDismissScanbotPathAction"/> for that, whatever the Scientist has selected (a first test with a
        /// Thrasher Fern selected only sent that message), so a message that was only taken for a dismissal is also the request of a scan.
        /// TODO: not compared to retail. The scan takes the ScanTimeMS of the profile of the scanbot and has to be within its seek distance, the area that the
        /// scan covers (ScanAOERange), the processing time and the flight of the scanbot to the creature are not done.
        /// </remarks>
        public void OnScanbotPathAction()
        {
            if (scanBotGuid == null)
                return;

            // the scanbot was left behind (the cinematic of Elderoot's death, a teleport): it is not in sight any more, the scan would take its time and show nothing
            if (player.GetVisible<IPetEntity>(scanBotGuid.Value) == null)
            {
                ReplaceLostScanbot();
                return;
            }

            if (!StartScan())
                DismissScanbot();
        }

        /// <summary>
        /// Send away the scanbot that is no longer in sight, if it is still somewhere, and summon a new one next to the player.
        /// </summary>
        private void ReplaceLostScanbot()
        {
            uint lostGuid = scanBotGuid.Value;
            player.Map?.GetEntity<IPetEntity>(lostGuid)?.RemoveFromMap();

            scanBotGuid    = null;
            scanTargetGuid = null;

            RequestScanbot(scanBotProfileId);
        }

        private bool StartScan()
        {
            // pressing it again while the scanbot is scanning does not send it away
            if (scanTargetGuid != null)
                return true;

            if (player.Path != Path.Scientist || player.TargetGuid is not uint targetGuid)
                return false;

            IWorldEntity target = player.GetVisible<IWorldEntity>(targetGuid);
            if (target == null || !ScannableCreatures.TryGetTarget(target, out ScannableCreatures.ScanTarget scanTarget))
                return false;

            if (!scanTarget.Repeatable && player.DiscoveryManager.HasScanned(target))
                return false;

            PathScientistScanBotProfileEntry profile = GameTableManager.Instance.PathScientistScanBotProfile.GetEntry(scanBotProfileId);
            float range = profile != null ? Math.Max(profile.MaxSeekDistance, profile.ScanAOERange) : 30f;
            if (System.Numerics.Vector3.Distance(player.Position, target.Position) > range)
                return false;

            scanTargetGuid = targetGuid;
            scanTimeLeft   = (profile?.ScanTimeMS ?? 3200u) / 1000d;
            BeginScanbotScan(target);
            return true;
        }

        /// <summary>
        /// Make the scanbot fly to the creature that it scans and show its scan: the scanbot casts the scan spell on the creature, the cast ends with the scan.
        /// </summary>
        /// <remarks>
        /// TODO: not compared to retail, a first test showed that nothing moved and nothing was shown when the server only waited for the scan. The scanbot
        /// is a pet, not a unit that can cast spells, so the packets of the cast are sent by hand.
        /// </remarks>
        private void BeginScanbotScan(IWorldEntity target)
        {
            IPetEntity scanBot = scanBotGuid != null ? player.GetVisible<IPetEntity>(scanBotGuid.Value) : null;
            if (scanBot == null)
                return;

            scanBot.IsScanning = true;

            // next to the creature, on the side of the player
            System.Numerics.Vector3 toPlayer = player.Position - target.Position;
            toPlayer.Y = 0f;
            toPlayer = toPlayer.LengthSquared() > 0.01f ? System.Numerics.Vector3.Normalize(toPlayer) : System.Numerics.Vector3.UnitX;

            System.Numerics.Vector3 destination = target.Position + toPlayer * ScanbotScanDistance;
            destination.Y = target.Position.Y + 1f;

            scanBot.MovementManager.LaunchSpline(
                [scanBot.Position, destination],
                NexusForever.Game.Static.Entity.Movement.Spline.SplineType.Linear,
                NexusForever.Game.Static.Entity.Movement.Spline.SplineMode.OneShot,
                ScanbotFlySpeed);

            scanCastingId = GlobalSpellManager.Instance.NextCastingId;
            player.EnqueueToVisible(new NexusForever.Network.World.Message.Model.Spell.ServerSpellStart
            {
                ServerUniqueId  = scanCastingId,
                Spell4Id        = ScanbotScanSpell4Id,
                CasterId        = scanBot.Guid,
                PrimaryTargetId = target.Guid,
                FieldPosition   = new NexusForever.Network.World.Entity.Position(destination),
                Yaw             = scanBot.Rotation.X,
                InitialPositionData =
                [
                    new NexusForever.Network.World.Message.Model.Spell.ServerSpellStart.InitialPosition
                    {
                        UnitId      = scanBot.Guid,
                        TargetFlags = 3,
                        Position    = new NexusForever.Network.World.Entity.Position(destination),
                        Yaw         = scanBot.Rotation.X
                    }
                ]
            }, true);
        }

        /// <summary>
        /// End the scan that <see cref="BeginScanbotScan"/> showed, and send the scanbot back to its owner.
        /// </summary>
        private void EndScanbotScan(uint targetGuid)
        {
            IPetEntity scanBot = scanBotGuid != null ? player.GetVisible<IPetEntity>(scanBotGuid.Value) : null;
            if (scanBot == null)
                return;

            player.EnqueueToVisible(new NexusForever.Network.World.Message.Model.Spell.ServerSpellGo
            {
                ServerUniqueId     = scanCastingId,
                PrimaryDestination = new NexusForever.Network.World.Entity.Position(scanBot.Position),
                InitialPositionData =
                [
                    new NexusForever.Network.World.Message.Model.Shared.InitialPosition
                    {
                        UnitId      = scanBot.Guid,
                        TargetFlags = 3,
                        Position    = new NexusForever.Network.World.Entity.Position(scanBot.Position),
                        Yaw         = scanBot.Rotation.X
                    }
                ]
            }, true);

            player.EnqueueToVisible(new NexusForever.Network.World.Message.Model.Spell.ServerSpellFinish
            {
                ServerUniqueId = scanCastingId
            }, true);

            scanBot.IsScanning = false;
            scanBot.MovementManager.Follow(player, 3f);
        }

        /// <summary>
        /// Invoked when the supplied entity came into sight of the player: a Scientist is told which creatures they can scan.
        /// </summary>
        public void OnEntityVisible(IWorldEntity entity)
        {
            if (player.Path != Path.Scientist)
                return;

            if (!ScannableCreatures.TryGetTarget(entity, out ScannableCreatures.ScanTarget target, true))
                return;

            SendScanInfo(entity, target);
            pendingScanInfos.Add(entity.Guid);

            if (target.ReticleSpell4Id != 0u)
                pendingReticles[entity.Guid] = target.ReticleSpell4Id;
        }

        /// <summary>
        /// Tell the client which scan information the supplied creature has and whether this Scientist can scan it.
        /// </summary>
        private void SendScanInfo(IWorldEntity entity, ScannableCreatures.ScanTarget target)
        {
            PathScientistCreatureInfoEntry info = GameTableManager.Instance.PathScientistCreatureInfo.GetEntry(target.PathScientistCreatureInfoId);
            if (info == null)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerPathScientistAddCreatureInfoToCreature
            {
                UnitId                      = entity.Guid,
                PathScientistCreatureInfoId = info.Id
            });

            SendScanParameters(entity, info, target.Repeatable || !player.DiscoveryManager.HasScanned(entity));
        }

        private void SendPendingScanInfos()
        {
            foreach (uint guid in pendingScanInfos.ToList())
            {
                pendingScanInfos.Remove(guid);

                IWorldEntity entity = player.GetVisible<IWorldEntity>(guid);
                if (entity != null && ScannableCreatures.TryGetTarget(entity, out ScannableCreatures.ScanTarget target, true))
                    SendScanInfo(entity, target);
            }
        }

        private void SendScanParameters(IWorldEntity entity, PathScientistCreatureInfoEntry info, bool scannable)
        {
            // TODO: speculative, the flags of ScanReward are only guessed from their names: the creature gets the buff of its scan information
            ScanReward rewards = 0;
            if (info.Spell4IdBuff00 != 0u)
                rewards |= ScanReward.SpellBuffForScan;
            if (info.LootId != 0u)
                rewards |= ScanReward.HasLoot;

            // a raw scan (the Eldan Statue, information 497) is told by its prerequisite
            if (info.PrerequisiteIdRawScan != 0u)
                rewards |= ScanReward.RewardForRawScan;

            // a scan information that gives nothing of what the flags say (the Eldan Information Constructs, that give a lore report and an achievement): the
            // flags that were tried by hand on the construct with `!entity scaninfo` (762 with the buff flag) show the scan icon. A raw scan that gives neither a buff nor
            // loot (the Tower Control Panels of the Ancient Tower, information 506) showed no icon with the raw scan flag alone (found with the user), the icon is the one of the
            // reward flags (the statue, information 497, has the buff flag next to the raw scan one), so it gets the buff flag too
            if ((rewards & (ScanReward.SpellBuffForScan | ScanReward.HasLoot)) == 0)
                rewards |= ScanReward.SpellBuffForScan;

            player.Session.EnqueueMessageEncrypted(new ServerPathScientistUnitScanParameters
            {
                UnitId          = entity.Guid,
                ScanRewardFlags = rewards,
                IsScannable     = scannable
            });
        }

        /// <summary>
        /// Scan the supplied unit for a Scientist: the creature reacts, and the scan missions that ask for it move along.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The creature reacts by casting the spells of its scan information (Spell4IdBuff00 to 03, the "Scan Spell" of the mission: the Barkblight Egg hatches,
        /// the Firestorm Fuel blows up) with the player as the target.
        /// </para>
        /// <para>
        /// TODO: not compared to retail. Nothing here knows yet what the client sends when the scanbot finishes a scan, the <c>!path scan</c> command is the
        /// way in; the scan takes no time, the range is not checked, and the despawn of the spells removes the creature for everyone, not only the Scientist.
        /// </para>
        /// </remarks>
        public void ScanUnit(uint unitId)
        {
            if (player.Path != Path.Scientist)
                return;

            IWorldEntity entity = player.GetVisible<IWorldEntity>(unitId);
            if (entity == null || !ScannableCreatures.TryGetTarget(entity, out ScannableCreatures.ScanTarget target))
                return;

            if (!target.Repeatable && player.DiscoveryManager.HasScanned(entity))
                return;

            PathScientistCreatureInfoEntry info = GameTableManager.Instance.PathScientistCreatureInfo.GetEntry(target.PathScientistCreatureInfoId);
            if (info == null)
                return;

            // what can be scanned again (the Eldan Information Constructs) stays scannable
            if (!target.Repeatable)
            {
                player.DiscoveryManager.MarkScanned(entity);
                SendScanParameters(entity, info, false);
            }

            // the first scan of what a scan mission asks for starts it
            StartScanMissions(info.Id);

            if (entity is IUnitEntity unit)
            {
                foreach (uint spell4Id in new[] { info.Spell4IdBuff00, info.Spell4IdBuff01, info.Spell4IdBuff02, info.Spell4IdBuff03 })
                {
                    if (spell4Id == 0u)
                        continue;

                    unit.CastSpell(spell4Id, new SpellParameters
                    {
                        PrimaryTargetId        = player.Guid,
                        UserInitiatedSpellCast = false
                    });
                }

                // what the creature does that its scan information does not say (the Eldan Statue and its area of friendly effect)
                if (target.CastSpell4Id != 0u)
                {
                    unit.CastSpell(target.CastSpell4Id, new SpellParameters
                    {
                        // a spell that covers the players around the creature is the creature's own: the Scientist is one of them
                        PrimaryTargetId        = target.CastSpellHitsOthers ? 0u : player.Guid,
                        UserInitiatedSpellCast = false,
                        TelegraphHitsOthers    = target.CastSpellHitsOthers
                    });
                }
            }

            entity.InvokeScriptCollection<IWorldEntityScript>(s => s.OnScan(player));

            // TODO: retail drops a "Thrasher Bramble Seed" near the fern that the Scientist picks up to get the buff (the video says that you can pick up
            // more of them), the client data has no creature for the seed, so the Scientist gets the buff of the seed right away
            if (info.Id == ThrasherFernCreatureInfoId)
            {
                player.CastSpell(BrambleShieldSpell4Id, new SpellParameters
                {
                    PrimaryTargetId        = player.Guid,
                    UserInitiatedSpellCast = false
                });
            }

            if (info.Id == BarkblightEggCreatureInfoId)
                HatchEgg(entity);

            foreach (IPathMission mission in missions.Values.Where(m => m.State == PathMissionState.Started).ToList())
                UpdateScan(mission, true, info.Id);
        }

        /// <summary>
        /// Show the scan reticle over the creatures that are in sight and have one (the Eldan Statue), to the Scientist only.
        /// </summary>
        /// <remarks>
        /// The first version cast the spell from the Scientist on the creature: its visual is on the caster, so the reticle followed the player around. It is now the creature
        /// that "casts" it, with the start and go of the spell sent by hand to the Scientist alone (no <c>ISpell</c> is involved, the effect never ends: a Fluff that stays until the
        /// spell is cancelled).
        /// </remarks>
        private void CastReticles()
        {
            var effectManager = LegacyServiceProvider.Provider.GetService<NexusForever.Game.Abstract.Spell.Effect.IGlobalSpellEffectManager>();

            foreach ((uint guid, uint spell4Id) in pendingReticles.ToList())
            {
                pendingReticles.Remove(guid);

                IWorldEntity creature = player.GetVisible<IWorldEntity>(guid);
                if (creature == null)
                    continue;

                // the one of an earlier sight of the creature went with it, as far as the client is concerned
                if (reticleCastingIds.TryGetValue(guid, out uint oldCastingId))
                {
                    player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.Spell.ServerSpellFinish
                    {
                        ServerUniqueId = oldCastingId
                    });
                }

                uint castingId = GlobalSpellManager.Instance.NextCastingId;
                reticleCastingIds[guid] = castingId;

                var position = new NexusForever.Network.World.Entity.Position(creature.Position);

                player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.Spell.ServerSpellStart
                {
                    ServerUniqueId  = castingId,
                    Spell4Id        = spell4Id,
                    CasterId        = guid,
                    PrimaryTargetId = guid,
                    FieldPosition   = position,
                    Yaw             = creature.Rotation.X,
                    InitialPositionData =
                    [
                        new NexusForever.Network.World.Message.Model.Spell.ServerSpellStart.InitialPosition
                        {
                            UnitId      = guid,
                            TargetFlags = 3,
                            Position    = position,
                            Yaw         = creature.Rotation.X
                        }
                    ]
                });

                var targetInfo = new NexusForever.Network.World.Message.Model.Shared.TargetInfo
                {
                    UnitId        = guid,
                    Ndx           = 0,
                    TargetFlags   = NexusForever.Game.Static.Spell.SpellEffectTargetFlags.ExplicitTarget,
                    InstanceCount = 1,
                    CombatResult  = NexusForever.Game.Static.Spell.CombatResult.Hit
                };

                foreach (Spell4EffectsEntry effect in GameTableManager.Instance.Spell4Effects.Entries.Where(e => e.SpellId == spell4Id))
                {
                    targetInfo.EffectInfoData.Add(new NexusForever.Network.World.Message.Model.Shared.EffectInfo
                    {
                        Spell4EffectId = effect.Id,
                        EffectUniqueId = effectManager.NextEffectId,
                        DelayTime      = 0u,
                        TimeRemaining  = -1
                    });
                }

                player.Session.EnqueueMessageEncrypted(new NexusForever.Network.World.Message.Model.Spell.ServerSpellGo
                {
                    ServerUniqueId     = castingId,
                    PrimaryDestination = position,
                    TargetInfoData     = [targetInfo],
                    InitialPositionData =
                    [
                        new NexusForever.Network.World.Message.Model.Shared.InitialPosition
                        {
                            UnitId      = guid,
                            TargetFlags = 3,
                            Position    = position,
                            Yaw         = creature.Rotation.X
                        }
                    ]
                });
            }
        }

        /// <summary>
        /// What a scanned Barkblight Egg lets out besides the poison cloud of its scan spell: the video says that it appears to be random, a lucky scan releases
        /// "clouds of barkblight pheromones running through a buff which renders all barkblight creatures non-hostile to you for 30 seconds" and an unlucky one hatches an
        /// enemy "barkblight biter", which "harmlessly disappears" for a Scientist that has the pheromones.
        /// </summary>
        /// <remarks>
        /// TODO: guesses, the client data has none of it: the 50% chance, the biter (the creature of the same name, level range 1 to 6) where the egg was, and that the pheromones
        /// stop it by itself. The pheromones spell has a ReputationModify effect of the Barkblight faction that nothing applies (no handler), the buff is only shown.
        /// </remarks>
        private void HatchEgg(IWorldEntity egg)
        {
            if (Random.Shared.Next(2) == 0)
            {
                player.CastSpell(BarkblightPheromonesSpell4Id, new SpellParameters
                {
                    PrimaryTargetId        = player.Guid,
                    UserInitiatedSpellCast = false
                });
                return;
            }

            // the pheromones keep the biter from attacking, it is gone as it hatches
            if (player.GetSpellBySpellId(BarkblightPheromonesSpell4Id) != null)
                return;

            ICreatureInfo creatureInfo = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>().GetCreatureInfo(BarkblightBiterCreatureId);
            if (creatureInfo == null)
                return;

            // not summoned by the egg: the summons of an entity go with it, and the egg is gone two seconds after the scan
            IWorldEntity biter = LegacyServiceProvider.Provider.GetService<IEntityFactory>().CreateWorldEntity(creatureInfo.Entry.CreationTypeEnum);
            biter.Initialise(creatureInfo);
            biter.Rotation = egg.Rotation;
            biter.AddToMap(egg.Map, egg.Position);
        }

        /// <summary>
        /// Start the scan missions (PathMissionTypeEnum 2) that ask for the supplied scan information, if the player has not got them: a Scientist
        /// starts them with the first scan, they are not there before ("scanning any one of these will begin the biology mission").
        /// </summary>
        private void StartScanMissions(uint creatureInfoId)
        {
            var started = new List<IPathMission>();
            foreach (PathMissionEntry entry in GameTableManager.Instance.PathMission.Entries
                .Where(m => m.PathTypeEnum == 2u && m.PathMissionTypeEnum == ScientistScanMissionType && m.ObjectId == creatureInfoId))
            {
                if (missions.ContainsKey(entry.Id) || !IsMissionOfPlayerFaction(entry))
                    continue;

                PathEpisodeEntry episode = GameTableManager.Instance.PathEpisode.GetEntry(entry.PathEpisodeId);
                if (episode == null || !IsEpisodeUnlocked(episode))
                    continue;

                if (entry.PrerequisiteId != 0u && !PrerequisiteManager.Instance.Meets(player, entry.PrerequisiteId))
                    continue;

                var mission = new PathMission(player.CharacterId, entry.Id, PathMissionState.Started);
                missions.Add(entry.Id, mission);
                started.Add(mission);
            }

            if (started.Count == 0)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerPathMissionActivate
            {
                Missions = started
                    .Select(m => BuildMission(m, GameTableManager.Instance.PathMission.GetEntry(m.PathMissionId)))
                    .ToList()
            });
        }

        /// <summary>
        /// A Scan mission (PathMissionTypeEnum 2, its ObjectId is a PathScientistCreatureInfo) is the scan of the creatures of that information: its progress is
        /// the percentage that the scans of the Scientist gave (<see cref="ScannableCreatures.ScanTarget.PercentPerScan"/> each).
        /// </summary>
        /// <remarks>
        /// TODO: the percentage encoding is the one that works for the Explorer cartography missions, not checked for scans.
        /// </remarks>
        private void UpdateScan(IPathMission mission, bool send, uint creatureInfoId = 0u)
        {
            PathMissionEntry entry = GameTableManager.Instance.PathMission.GetEntry(mission.PathMissionId);
            if (entry?.PathTypeEnum != 2u || entry.PathMissionTypeEnum != ScientistScanMissionType)
                return;

            if (creatureInfoId != 0u && entry.ObjectId != creatureInfoId)
                return;

            if (!ScannableCreatures.TryGetTargetByInfo(entry.ObjectId, out ScannableCreatures.ScanTarget target) || target.PercentPerScan <= 0f)
                return;

            int scanned = player.DiscoveryManager.CountScanned(ScannableCreatures.GetCreatureIds(entry.ObjectId));
            uint percent = (uint)Math.Min(100d, Math.Round(scanned * (double)target.PercentPerScan, MidpointRounding.AwayFromZero));

            if (percent >= 100u)
            {
                mission.ObjectiveCompletionFlags = 100u;
                if (send)
                    FinishMission(mission, entry);
                else
                {
                    mission.Completed = true;
                    mission.State     = PathMissionState.Complete;
                }

                return;
            }

            if (percent == mission.ObjectiveCompletionFlags)
                return;

            log.Info($"Scan mission {mission.PathMissionId} of character {player.CharacterId}: {scanned} scanned, {mission.ObjectiveCompletionFlags}% -> {percent}% (state {mission.State}, completed {mission.Completed}, sent {send}).");

            mission.ObjectiveCompletionFlags = percent;
            if (send)
                SendMissionProgress(mission, entry);
        }

        /// <summary>
        /// Used to update the Player's Path Log.
        /// </summary>
        private void SendPathLogPacket()
        {
            player.Session.EnqueueMessageEncrypted(new ServerPathInitialise
            {
                ActivePath                  = player.Path,
                PathProgress                = paths.Values.Select(p => p.TotalXp).ToArray(),
                PathUnlockedMask            = GetPathUnlockedMask(),
                TimeSinceLastActivateInDays = GetCooldownTime() // TODO: Need to figure out timestamp calculations necessary for this value to update the client appropriately
            });
        }

        private float GetCooldownTime()
        {
            return (float)DateTime.UtcNow.Subtract(player.PathActivatedTime).TotalDays * -1;
        }

        /// <summary>
        /// Used to tell the world (and the player) which Path Type this Player is.
        /// </summary>
        public void SendSetUnitPathTypePacket()
        {
            player.EnqueueToVisible(new ServerSetUnitPathType
            {
                UnitId = player.Guid,
                Path = player.Path,
            }, true);
        }

        /// <summary>
        /// Sends a response to the player's <see cref="Path"/> activate request
        /// </summary>
        /// <param name="result">Used for success or error values</param>
        public void SendServerPathActivateResult(GenericError result = GenericError.Ok)
        {
            player.Session.EnqueueMessageEncrypted(new ServerPathChangeResult
            {
                Result = result
            });
        }

        /// <summary>
        /// Sends a response to the player's request for unlocking a <see cref="Path"/>
        /// </summary>
        /// <param name="result">Used for success or error values</param>
        public void SendServerPathUnlockResult(GenericError result = GenericError.Ok)
        {
            player.Session.EnqueueMessageEncrypted(new ServerPathUnlockResult
            {
                Result           = result,
                UnlockedPathMask = GetPathUnlockedMask()
            });
        }

        /// <summary>
        /// Sends total XP for the activate path to the player
        /// </summary>
        /// <param name="totalXp">Total Path XP to be sent</param>
        private void SendServerPathUpdateXp(uint totalXp)
        {
            player.Session.EnqueueMessageEncrypted(new ServerPathUpdateXP
            {
                TotalXP = totalXp
            });
        }

        private IPathEntry GetPathEntry(Path path)
        {
            paths.TryGetValue(path, out IPathEntry pathEntry);
            return pathEntry;
        }

        private void SetPathEntry(Path path, IPathEntry entry)
        {
            paths[path] = entry;
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }

        public IEnumerator<IPathEntry> GetEnumerator()
        {
            return paths.Values.GetEnumerator();
        }
    }
}
