using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Static.PlayerPath;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.PlayerPath;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using Path = NexusForever.Game.Static.PlayerPath.Path;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The three Soldier events of the Everstar Grove, started by the "HOLDOUT" beacons of their missions: "DEFEND: Thrashing Wilds" (1513, event 245, beacon 28298), "HOLDOUT: Barkblight
    /// Swarms" (1514, event 246, beacon 28300) and "HOLDOUT: Rodent Removal" (1515, event 248, beacon 28315), and the three of the Northern Wilds ("Conquer the control point" missions: "DEFEND:
    /// Conquer the Coldburrow Skeech" 33, event 12, beacon 11139; "HOLDOUT: Conquer the Dominion" 34, event 13, beacon 11141; "HOLDOUT: Conquer the Yeti" 156, event 2, beacon 12508).
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the client data gives: the beacons (<c>Creature2.PathMissionIdSoldier</c> is the mission of each one, they are placed in the SQL from a sniff), the events
    /// (<c>PathSoldierEvent</c>: the type, the time between two waves, the time of the whole event, the delay before the first wave, and how many waves) and the creatures of each mission, by their
    /// description ("M1513 - Everstar Grove - Dagun - Soldier Holdout", "M1514 - Barkblight Spawnling", "M1515 - Firestorm Invader", "Exile Survivor - Holdout Defend"). The type
    /// of the event is the one that the client UI works from (Lua <c>PathSoldierMissions</c>): 0 Holdout (waves, until they are all beaten), 1 Defend (waves, and the units to defend), 2 Timed (survive the
    /// time). The client draws everything of the event itself (the wave dots, the timer, the result and its reasons) from the messages of <c>ServerPathSoldier...</c>,
    /// the server runs it: which creatures come in each wave, when the next one is released, when the event is lost or won.
    /// </para>
    /// <para>
    /// TODO: not compared to retail, and none of it tested yet. The client data has no wave contents: the creatures per wave and their number below are guesses (small waves of the creatures of the
    /// mission, a stronger one of the last wave), so is the place where they come in (a ring around the beacon at its height), that they charge the Soldier that started the event, the fields of
    /// the status message (the unit is the beacon, the units of a Defend are the survivors) and the 0-based wave index of the next-wave message. A beacon is taken to be started by the
    /// activation of the unit (<c>ClientActivateUnit</c>), nothing else in the data says how the client starts it. The event is the one of the Soldier that started it alone: it is lost if they die,
    /// go too far from the beacon, or if the time of the event is over (except the Timed one, which is won by it), and the units to defend are lost.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(28298, 28300, 28315, 11139, 11141, 12508)]
    public class SoldierHoldoutEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        // PathSoldierEventType: the types of the events of this zone
        private const uint EventTypeHoldout = 0u;
        private const uint EventTypeDefend  = 1u;
        private const uint EventTypeTimed   = 2u;

        // "Exile Survivor - Holdout Defend" (Everstar Grove): "Protect 4 allies for 4 rounds in 5 minutes" (video of the Soldier path of the zone, the mission text of the client says the same)
        private static readonly uint[] EverstarSurvivors = [28297u, 28297u, 28297u, 28297u];

        // "M33 - Injured Survivor 1 / 2 / 3 - Northern Wilds - Skeech Holdout" (Northern Wilds): the three units to defend of the DEFEND event
        private static readonly uint[] NorthernWildsSurvivors = [13142u, 13143u, 13144u];

        // ring around the beacon where the creatures come in, and how far the Soldier can go before the event is lost
        private const float SpawnRadius = 11f;
        private const float LeaveDistance = 70f;

        private sealed record Wave(bool IsBoss, params (uint CreatureId, int Count)[] Enemies);

        private sealed record Plan(uint EventId, uint MissionId, uint[] Survivors, Wave[] Waves);

        private static readonly Dictionary<uint /*beacon creature*/, Plan> Plans = new()
        {
            // DEFEND: Thrashing Wilds, "Protect the Aurin from attacking forest creatures": Mystpaw Dagun 27879, Mysthoof Dawngrazer 27531, Mystwing Ravenok 27891, Mystbranch Stemdragon 27524
            {
                28298u, new Plan(245u, 1513u, EverstarSurvivors,
                [
                    new Wave(false, (27879u, 3)),
                    new Wave(false, (27531u, 2), (27879u, 2)),
                    new Wave(false, (27891u, 3), (27531u, 2)),
                    new Wave(true,  (27524u, 1), (27879u, 2), (27891u, 2))
                ])
            },

            // HOLDOUT: Barkblight Swarms, "Fight off a massive swarm of barkblight hatchlings": Spawnling 27539, Savager 27541, Breeder 46652
            {
                28300u, new Plan(246u, 1514u, [],
                [
                    new Wave(false, (27539u, 4)),
                    new Wave(false, (27539u, 4), (27541u, 2)),
                    new Wave(true,  (27539u, 4), (27541u, 2), (46652u, 1))
                ])
            },

            // HOLDOUT: Rodent Removal, "Defeat invading Firestorm forces": Firestorm Invader 27549, Spiderbot 27573, Captain 27558
            {
                28315u, new Plan(248u, 1515u, [],
                [
                    new Wave(false, (27549u, 3)),
                    new Wave(false, (27549u, 3), (27573u, 1)),
                    new Wave(false, (27549u, 4), (27573u, 2)),
                    new Wave(true,  (27558u, 1), (27549u, 3), (27573u, 1))
                ])
            },

            // The Northern Wilds events. The client data names the creatures of each mission with their role ("Northern Wilds Holdout - M33 - Bruiser / MeleeDPS / RangedDPS / Tank /
            // DefensiveHealer", "Northern Wilds Holdout Boss - M33 - Tank / MeleeDPS"), the waves below are guesses like the ones above: small waves of those creatures, a boss wave last.
            // PathSoldierEvent 12 is a Defend (4 waves, 3 minutes, 45 s between waves, 10 s before the first), 13 a Timed (5 waves in 60 s, 20 s between waves, 3 s before the first)
            // and 2 a Holdout (4 waves, 3 minutes, 45 s between waves, 7 s before the first).

            // DEFEND: Conquer the Coldburrow Skeech, "Conquer the control point in Coldburrow Camp": Fierce Skeech Scratcher 14054 / 36429, Fierce Skeech Basher 36443 (tank), Fierce Skeech
            // Shaman 14055 (healer) / 36444, Dagun Tracker 17547, bosses Skeech Dagunlord 17545 (tank) and Chillfang 17546 (melee)
            {
                11139u, new Plan(12u, 33u, NorthernWildsSurvivors,
                [
                    new Wave(false, (14054u, 2), (36429u, 1)),
                    new Wave(false, (14054u, 2), (36443u, 1), (14055u, 1)),
                    new Wave(false, (17547u, 2), (36444u, 2), (36443u, 1)),
                    new Wave(true,  (17545u, 1), (17546u, 1), (36429u, 2))
                ])
            },

            // HOLDOUT: Conquer the Dominion, "Conquer the control point at Camp Icefury" (a Timed event: it is won by surviving its minute): Fierce Dominion Swordsman 14119, Gunner 14120, Seer
            // 14118 / 36510, Scrapper 36513, Heavy Gunner 36512, Dominion Swordsmaster 17592 (tank)
            {
                11141u, new Plan(13u, 34u, [],
                [
                    new Wave(false, (14119u, 2), (14120u, 1)),
                    new Wave(false, (14119u, 2), (14118u, 1), (14120u, 1)),
                    new Wave(false, (36513u, 2), (36509u, 2)),
                    new Wave(false, (17592u, 1), (36507u, 2), (36510u, 1)),
                    new Wave(true,  (17592u, 1), (36512u, 2), (36513u, 2))
                ])
            },

            // HOLDOUT: Conquer the Yeti, "Conquer the control point near the crash site": Fierce Yeti Icefang 13959 (bruiser) / 36331 / 36335 / 36336 (tank) / 36337, boss Frost Giant 15614
            {
                12508u, new Plan(2u, 156u, [],
                [
                    new Wave(false, (13959u, 3)),
                    new Wave(false, (36331u, 2), (36335u, 2)),
                    new Wave(false, (36336u, 1), (36337u, 1), (13959u, 2)),
                    new Wave(true,  (15614u, 1), (36331u, 2), (36335u, 1))
                ])
            }
        };

        private enum Phase
        {
            Idle,
            Preparing,
            InitialDelay,
            Running
        }

        private sealed class Spawn
        {
            public IWorldEntity Entity { get; init; }
            public bool Added { get; set; }
        }

        private readonly ICreatureInfoManager creatureInfoManager;
        private readonly IGameTableManager gameTableManager;

        private IWorldEntity beacon;
        private Plan plan;
        private PathSoldierEventEntry eventEntry;

        private Phase phase = Phase.Idle;
        private IPlayer initiator;
        private double elapsed;
        private double waveTimer;
        private double delayLeft;
        private int nextWave;

        private readonly List<Spawn> enemies = [];
        private readonly List<Spawn> defenders = [];

        public SoldierHoldoutEntityScript(
            ICreatureInfoManager creatureInfoManager,
            IGameTableManager gameTableManager)
        {
            this.creatureInfoManager = creatureInfoManager;
            this.gameTableManager    = gameTableManager;
        }

        public void OnLoad(IWorldEntity owner)
        {
            beacon = owner;
            Plans.TryGetValue(owner.CreatureId, out plan);
            eventEntry = plan != null ? gameTableManager.PathSoldierEvent.GetEntry(plan.EventId) : null;
        }

        public void OnActivate(IPlayer activator)
        {
            Start(activator);
        }

        public void OnActivateSuccess(IPlayer activator)
        {
            Start(activator);
        }

        /// <summary>
        /// Start the event for the Soldier that activated the beacon.
        /// </summary>
        private void Start(IPlayer activator)
        {
            if (plan == null || eventEntry == null || phase != Phase.Idle)
                return;

            if (activator.Path != Path.Soldier)
                return;

            // the mission has to be there (started by the zone once the recruiter's quest is done, or by hand); a completed one can be played again
            PathMissionState state = activator.PathManager.GetMissionState(plan.MissionId);
            if (state != PathMissionState.Started && state != PathMissionState.Complete)
                return;

            initiator = activator;
            elapsed   = 0d;
            waveTimer = 0d;
            nextWave  = 0;

            enemies.Clear();
            defenders.Clear();

            if (eventEntry.PathSoldierEventType == EventTypeDefend)
            {
                for (int i = 0; i < plan.Survivors.Length; i++)
                {
                    ICreatureInfo survivorInfo = creatureInfoManager.GetCreatureInfo(plan.Survivors[i]);
                    if (survivorInfo != null)
                        defenders.Add(SpawnCreature(survivorInfo, beacon.Position + new Vector3((i - (plan.Survivors.Length - 1) / 2f) * 2f, 0f, 2f)));
                }
            }

            phase = Phase.Preparing;
        }

        public void Update(double lastTick)
        {
            if (phase == Phase.Idle)
                return;

            if (!CheckInitiator())
                return;

            switch (phase)
            {
                case Phase.Preparing:
                    // the guids of what was summoned are known once it is on the map
                    if (defenders.Any(d => !d.Added))
                        return;

                    SendStatus(PlayerPathSoldierEventMode.InitialDelay, (int)eventEntry.InitialSpawnTime);
                    delayLeft = eventEntry.InitialSpawnTime / 1000d;
                    phase = Phase.InitialDelay;
                    break;

                case Phase.InitialDelay:
                    delayLeft -= lastTick;
                    if (delayLeft <= 0d)
                    {
                        phase = Phase.Running;
                        ReleaseWave();
                    }
                    break;

                case Phase.Running:
                    UpdateRunning(lastTick);
                    break;
            }
        }

        private void UpdateRunning(double lastTick)
        {
            elapsed   += lastTick;
            waveTimer += lastTick;

            double maxTime = eventEntry.MaxEventTime / 1000d;

            if (eventEntry.PathSoldierEventType == EventTypeDefend && defenders.Count > 0 && defenders.All(d => IsGone(d)))
            {
                End(PlayerPathSoldierResult.FailDefenceDeath);
                return;
            }

            if (elapsed >= maxTime)
            {
                // the Timed event is won by surviving its time, the others are lost when it is over
                End(eventEntry.PathSoldierEventType == EventTypeTimed ? PlayerPathSoldierResult.Success : PlayerPathSoldierResult.FailTimeOut);
                return;
            }

            bool waveBeaten = enemies.All(e => IsGone(e));

            if (nextWave < plan.Waves.Length)
            {
                // the next wave comes when the one before is beaten, or when its time is up
                if (waveBeaten || waveTimer >= eventEntry.MaxTimeBetweenWaves / 1000d)
                    ReleaseWave();

                return;
            }

            if (eventEntry.PathSoldierEventType != EventTypeTimed && waveBeaten)
                End(PlayerPathSoldierResult.Success);
        }

        /// <summary>
        /// Bring in the creatures of the next wave around the beacon and tell the client.
        /// </summary>
        private void ReleaseWave()
        {
            Wave wave = plan.Waves[nextWave];

            int total = wave.Enemies.Sum(e => e.Count);
            int index = 0;

            foreach ((uint creatureId, int count) in wave.Enemies)
            {
                ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(creatureId);
                if (creatureInfo == null)
                    continue;

                for (int i = 0; i < count; i++)
                {
                    // spread on the ring, the first one at an angle that changes with the wave
                    float angle = MathF.PI * 2f * (index++ / (float)total) + nextWave * 0.7f;
                    var position = new Vector3(
                        beacon.Position.X + MathF.Cos(angle) * SpawnRadius,
                        beacon.Position.Y,
                        beacon.Position.Z + MathF.Sin(angle) * SpawnRadius);

                    enemies.Add(SpawnCreature(creatureInfo, position));
                }
            }

            initiator.Session.EnqueueMessageEncrypted(new ServerPathSoldierHoldOutNextWave
            {
                PathSoldierEventId = (ushort)plan.EventId,
                WaveIndex          = (uint)nextWave,
                IsBoss             = wave.IsBoss
            });

            nextWave++;
            waveTimer = 0d;
        }

        private Spawn SpawnCreature(ICreatureInfo creatureInfo, Vector3 position)
        {
            return new Spawn
            {
                Entity = beacon.SummonFactory.Summon(creatureInfo, position, Vector3.Zero)
            };
        }

        public void OnSummon(IWorldEntity summoned)
        {
            foreach (Spawn spawn in enemies.Concat(defenders))
            {
                if (spawn.Entity != summoned)
                    continue;

                spawn.Added = true;

                // the creatures of the waves go for the Soldier
                if (enemies.Contains(spawn) && summoned is IUnitEntity unit && initiator != null)
                    unit.ThreatManager.UpdateThreat(initiator, 1);
            }
        }

        private static bool IsGone(Spawn spawn)
        {
            return spawn.Added && (spawn.Entity.Map == null || spawn.Entity is IUnitEntity { IsAlive: false });
        }

        /// <summary>
        /// Tell the client about the event: the unit that it is about, the units to defend, how long before the first wave.
        /// </summary>
        private void SendStatus(PlayerPathSoldierEventMode mode, int delayTime)
        {
            var status = new ServerPathSoldierHoldoutStatus
            {
                PathSoldierEventId = plan.EventId,
                UnitId             = beacon.Guid,
                IsBoss             = false,
                Mode               = mode,
                DelayTime          = delayTime,
                WaveIndex          = 0,
                MaxDefendHealth    = defenders.Count > 0 ? defenders[0].Entity.MaxHealth : 0f,
                MaxAuxiliaryHealth = 0f,
                StartTimeOffset    = 0
            };

            foreach (Spawn defender in defenders)
            {
                status.Units.Add(new TowerDefenseUnit
                {
                    UnitId = defender.Entity.Guid,
                    Type   = TowerDefenseUnitType.Defend
                });
            }

            initiator.Session.EnqueueMessageEncrypted(status);
        }

        /// <summary>
        /// Lose the event if the Soldier that started it is dead, gone, or too far away. Return whether it goes on.
        /// </summary>
        private bool CheckInitiator()
        {
            if (initiator.Map != beacon.Map)
            {
                // gone from the map (logged out, teleported away): nothing to tell
                Finish();
                return false;
            }

            if (!initiator.IsAlive)
            {
                initiator.Session.EnqueueMessageEncrypted(new ServerPathSoldierHoldoutDeath
                {
                    PathSoldierEventId = (ushort)plan.EventId
                });

                End(PlayerPathSoldierResult.FailDeath);
                return false;
            }

            if (Vector3.Distance(initiator.Position, beacon.Position) > LeaveDistance)
            {
                End(PlayerPathSoldierResult.FailLeaveArea);
                return false;
            }

            return true;
        }

        /// <summary>
        /// End the event with the supplied result: the client shows it, the creatures go and a won mission is completed.
        /// </summary>
        private void End(PlayerPathSoldierResult result)
        {
            initiator.Session.EnqueueMessageEncrypted(new ServerPathSoldierHoldoutEnd
            {
                PathSoldierEventId = (ushort)plan.EventId,
                Reason             = result
            });

            if (result == PlayerPathSoldierResult.Success && initiator.PathManager.GetMissionState(plan.MissionId) == PathMissionState.Started)
                initiator.PathManager.CompleteMission(plan.MissionId);

            Finish();
        }

        private void Finish()
        {
            phase = Phase.Idle;
            initiator = null;

            beacon.SummonFactory.Unsummon();
            enemies.Clear();
            defenders.Clear();
        }
    }
}
