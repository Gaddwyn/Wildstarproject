using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Movement.Command;
using NexusForever.Game.Abstract.Entity.Movement.Command.Position;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Map.Search;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Entity.Movement.Command;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.GameTable;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "Avalanche" (15615) of the Northern Wilds, between the crash site and the Ancient Tower: it runs down its spline and knocks down the players that it runs over, that is how a
    /// player gets the achievement "Snow Smash" (3504, "You got hit by tumbling snow and ice").
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the client data and the sniff say (found with the video of the achievements of the zone by CutenessDoom: "run headlong into an avalanche along this path", it stops once the
    /// Arrival episode is done): 12 avalanche entities are in the sniff, around 3 splines (3873, 3916, 3915, 200 to 320 units from the heights west of the crash site down to the path of the
    /// Ancient Tower, speed 30): for each one an avalanche that waits at the first node, one that was running when the sniff was taken (it has the spline in the sniff, at the point that it had reached)
    /// and two that stand where the spline ends. The spell 26298 "Knockdown - Avalanche Proxy" (range 13) is what it does to a player: knockdown for 2.5 seconds, a magic damage, and the progress of
    /// the achievement 3504; the [TEST] spell 26259 casts it every 500 ms and the camera shake 26265 (range 60) every 1.5 seconds.
    /// </para>
    /// <para>
    /// Every avalanche runs on the spline that it stands on or near (it is attached to the spline whose nodes are the nearest to where it stands). The first version only moved the ones that stand at
    /// the first node, and only when a player was within 130 units of that first node: the player of the test, on the path at the foot of the mountain, saw avalanches that stood there for ever
    /// (the ones that stand where the splines end, and the ones that run their spline once when the world loads and stay at its end) instead of the avalanches coming down the mountain. Now they
    /// all go back to the first node of their spline (when the world loads for the ones that stand at the end, when they get to the end for the others) and run from it, one after the other
    /// (the first run of each one is between 2 and 20 seconds after a player gets to the path, then every 20 to 40 seconds), as long as a player is within <see cref="DetectRange"/> of the start,
    /// the middle or the end of the spline.
    /// </para>
    /// <para>
    /// What is a guess: when and how often an avalanche runs, that it goes back to where it starts by itself once it is at the end of its spline, the distance of the collision
    /// (<see cref="KnockdownRange"/>, the range of the [TEST] spell, the range of the knockdown spell is 13), and the delay between two knockdowns of a player (the client data uses the proxy spell 26327
    /// for that, which the engine does not run the same way).
    /// The avalanche stops for the players that completed the Arrival episode, whose last quest is 3486 "Empowered Tower" (<see cref="ArrivalLastQuestId"/>): the video of the quests of the zone
    /// by CutenessDoom says that handing it in "will end the avalanches" and that the achievement "Snow Smash" cannot be had until much later in the game, the video of the achievements says the same.
    /// It is the avalanche that runs for everybody, the knockdown and the camera shake are only for the players that did not complete it. TODO: not compared to retail, the video does not say
    /// whether the avalanche is gone for them or only harmless.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(15615)]
    public class AvalancheEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private static readonly ushort[] FlightSplineIds = [3873, 3916, 3915];

        // distance between where an avalanche stands and the nearest node of a spline for it to be the one that runs on it
        private const float SplineTolerance = 40f;

        // distance between where an avalanche stands and the first or the last node of its spline for it to be at the start or at the end
        private const float EndTolerance = 15f;

        // the speed of the splines of the sniffed avalanches
        private const float FlightSpeed = 30f;

        // a player this close to the start, the middle or the end of the spline makes the avalanche run
        private const float DetectRange    = 130f;
        private const float KnockdownRange = 7f;
        private const float ShakeRange     = 60f;

        // "Empowered Tower", the last quest of the Arrival episode
        private const ushort ArrivalLastQuestId = 3486;

        private const uint KnockdownSpell4Id   = 26298u;
        private const uint CameraShakeSpell4Id = 26265u;

        private const double HitInterval       = 0.5d;
        private const double ShakeInterval     = 1.5d;
        private const double KnockdownCooldown = 8d;
        private const double DetectInterval    = 1d;

        private const double IdleMin = 20d;
        private const double IdleMax = 40d;

        // the avalanche stays where its run ends for this long before it goes back to the start: the knockdown that it gives to a player lasts 2.5 seconds and its removal looks for the player in
        // the vision of the avalanche (the first version went back to the start at once, 250 units away, the player was out of its vision and the removal of the knockdown threw)
        private const double EndLinger = 4d;

        private enum Phase
        {
            Idle,
            Running,
            Lingering
        }

        /// <summary>
        /// Finds the players that are within a distance of a point.
        /// </summary>
        private sealed class PlayerRangeCheck(Vector3 point, float radius) : ISearchCheck<IPlayer>
        {
            public bool CheckEntity(IPlayer player)
            {
                return Vector3.Distance(point, player.Position) <= radius;
            }
        }

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;
        private readonly IFactory<ISpellParameters> spellParametersFactory;

        public AvalancheEntityScript(
            IGameTableManager gameTableManager,
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.gameTableManager       = gameTableManager;
            this.spellParametersFactory = spellParametersFactory;
        }

        #endregion

        private readonly Dictionary<uint, double> knockdownUntil = [];

        private ICreatureEntity entity;
        private ushort splineId;
        private Vector3 start;
        private Vector3 middle;
        private Vector3 end;
        private Phase phase = Phase.Idle;

        // true while the script itself changes the position command: the end of the command that it replaces is not the end of a run
        private bool changingCommand;

        private double clock;
        private double idleTimer;
        private double lingerTimer;
        private double detectTimer;
        private double hitTimer;
        private double shakeTimer;

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
        }

        public void OnAddToMap(IBaseMap map)
        {
            // the avalanche runs on the spline whose nodes are the nearest to where it stands
            float best = float.MaxValue;
            Vector3[] nodes = null;

            foreach (ushort id in FlightSplineIds)
            {
                Vector3[] candidate = gameTableManager.Spline2Node.Entries
                    .Where(n => n.SplineId == id)
                    .OrderBy(n => n.Ordinal)
                    .Select(n => new Vector3(n.Position0, n.Position1, n.Position2))
                    .ToArray();

                if (candidate.Length < 2)
                    continue;

                float distance = candidate.Min(n => Vector3.Distance(entity.Position, n));
                if (distance < best)
                {
                    best     = distance;
                    nodes    = candidate;
                    splineId = id;
                }
            }

            if (nodes == null || best > SplineTolerance)
            {
                splineId = 0;
                return;
            }

            start  = nodes[0];
            middle = nodes[nodes.Length / 2];
            end    = nodes[^1];

            idleTimer = RandomSeconds(2d, 20d);

            // the ones that stand where the spline ends go to the start (the ones that run it when the world loads, the sniffed ones, are sent back when they get to the end)
            if (Vector3.Distance(entity.Position, end) <= EndTolerance)
                GoToStart();
        }

        public void Update(double lastTick)
        {
            if (splineId == 0 || entity.Map == null)
                return;

            clock += lastTick;

            if (phase == Phase.Lingering)
            {
                lingerTimer -= lastTick;
                if (lingerTimer <= 0d)
                {
                    phase     = Phase.Idle;
                    idleTimer = RandomSeconds(IdleMin, IdleMax);

                    GoToStart();
                }

                return;
            }

            if (phase == Phase.Idle)
            {
                idleTimer -= lastTick;
                if (idleTimer > 0d)
                    return;

                detectTimer -= lastTick;
                if (detectTimer > 0d)
                    return;

                detectTimer = DetectInterval;

                if (IsPlayerNear(start) || IsPlayerNear(middle) || IsPlayerNear(end))
                    Run();
                else
                    idleTimer = RandomSeconds(0d, IdleMax);

                return;
            }

            hitTimer   -= lastTick;
            shakeTimer -= lastTick;

            bool hit   = hitTimer <= 0d;
            bool shake = shakeTimer <= 0d;
            if (hit)
                hitTimer = HitInterval;
            if (shake)
                shakeTimer = ShakeInterval;

            if (!hit && !shake)
                return;

            foreach (IPlayer player in entity.Map.Search(entity.Position, ShakeRange, new PlayerRangeCheck(entity.Position, ShakeRange)).ToList())
            {
                if (!player.IsAlive || player.Map != entity.Map)
                    continue;

                if (player.QuestManager.GetQuestState(ArrivalLastQuestId) == QuestState.Completed)
                    continue;

                float distance = Vector3.Distance(entity.Position, player.Position);
                if (hit && distance <= KnockdownRange && (!knockdownUntil.TryGetValue(player.Guid, out double until) || until <= clock))
                {
                    knockdownUntil[player.Guid] = clock + KnockdownCooldown;
                    Cast(KnockdownSpell4Id, player);
                }

                if (shake && distance <= ShakeRange)
                    Cast(CameraShakeSpell4Id, player);
            }
        }

        /// <summary>
        /// Invoked when an <see cref="IEntityCommand"/> has finalised: the end of a spline is the end of a run (the one that the script started, or the one that the sniffed avalanches run when the
        /// world loads), the avalanche stays there for <see cref="EndLinger"/> and goes back to where it starts.
        /// </summary>
        public void OnEntityCommandFinalise(IEntityCommand command)
        {
            if (changingCommand || splineId == 0 || command is not IPositionCommand || command.Command != EntityCommand.SetPositionSpline)
                return;

            phase       = Phase.Lingering;
            lingerTimer = EndLinger;
        }

        private bool IsPlayerNear(Vector3 point)
        {
            return entity.Map.Search(point, DetectRange, new PlayerRangeCheck(point, DetectRange)).Any();
        }

        private void GoToStart()
        {
            changingCommand = true;
            entity.MovementManager.SetPosition(start, false);
            changingCommand = false;
        }

        private void Run()
        {
            // launching ends the position command that was running, which is reported to OnEntityCommandFinalise
            changingCommand = true;
            entity.MovementManager.SetMode(ModeType.Free);
            entity.MovementManager.LaunchSpline(splineId, SplineMode.OneShot, FlightSpeed, false);
            changingCommand = false;

            phase      = Phase.Running;
            hitTimer   = 0d;
            shakeTimer = 0d;
        }

        private void Cast(uint spell4Id, IPlayer target)
        {
            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.PrimaryTargetId        = target.Guid;
            parameters.UserInitiatedSpellCast = false;
            entity.CastSpell(spell4Id, parameters);
        }

        private static double RandomSeconds(double min, double max)
        {
            return min + Random.Shared.NextDouble() * (max - min);
        }
    }
}
