using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The dawngrazer stampede of the Everstar Grove: now and then a herd of "Mysthoof Dawngrazer" (36165) runs along a path of the Mystwood Forest, knocks down the players that it runs
    /// over, and gives them the achievement "Hoofing It" (3500, "You experienced a dawngrazer stampede").
    /// </summary>
    /// <remarks>
    /// <para>
    /// What the client data says (found with the video of the achievements of the zone by CutenessDoom, "Hoofing It": the herd moves quickly, so wait on its path instead of chasing
    /// it, one of the places where it is guaranteed to go is in front of Tender Choshi on the pass into the Elderoot Refuge, the last mobs of the herd are the easiest to be hit by):
    /// </para>
    /// <list type="bullet">
    /// <item>"Dawngrazer Stampede - Everstar Grove - Knockdown" (33658) is the aura of a running dawngrazer: 60 seconds, a flat +0.5 move speed (12 units per second, the speed of a
    /// creature being 8 times its move speed multiplier), and two periodic proxies, the knockdown every 1.5 seconds and a camera shake every 2.5 seconds.</item>
    /// <item>"Dawngrazer Stampede - Knockdown" (33659) knocks down (crowd control state 8) for 1.5 seconds the players around the dawngrazer, and sends the Ravel signal 17998 to those who
    /// have not got the achievement 3500. Its area has no range (less than 0.1 unit from the dawngrazer): it is a collision. "Camera Shake" (34052) reaches the players within 50 units.</item>
    /// <item>The client has the paths (Spline2): five parallel lanes (8004, 8005, 8006, 10831, 10832) that start where the 28 dawngrazers of the sniff stand (around -728, -3153) and
    /// run 580 to 680 units to the north east, ending around (-400, -2780); and three lanes (13732 to 13734) that go from the pass south of Tender Choshi to the north east, within 6 units
    /// of her (she stands at -510, -3052), 290 units long. Nothing else uses them: the sniff has no entity on them.</item>
    /// </list>
    /// <para>
    /// What is a guess: that each of these two groups of lanes is the run of a herd (the data has no link between the lanes and the creature), how many dawngrazers run and when (here
    /// 15 and 9 of them, a new run every 75 to 135 seconds, only while a player is within <see cref="WatchRange"/> of the path, nobody sees a stampede otherwise), that they
    /// are new dawngrazers that appear at the start of their lane and disappear at its end (the 28 of the sniff go on grazing), the distance of the collision
    /// (<see cref="TrampleDistance"/>) and that a player is knocked down once every <see cref="TrampleCooldown"/> seconds at most.
    /// </para>
    /// </remarks>
    [ScriptFilterOwnerId(990)]
    public class DawngrazerStampedeMapScript : IMapScript, IOwnedScript<IBaseMap>
    {
        // "Dawngrazer Stampede - Everstar Grove - Knockdown", "... - Knockdown" and "... - Camera Shake"
        private const uint StampedeAuraSpell4Id = 33658u;
        private const uint KnockdownSpell4Id    = 33659u;
        private const uint CameraShakeSpell4Id  = 34052u;

        private const ushort HoofingItAchievementId = 3500;

        private const uint DawngrazerCreatureId = 36165u;

        /// <summary>
        /// Units per second of a dawngrazer under the stampede aura: 8 times a move speed multiplier of 1.5 (1 and the flat 0.5 of the aura).
        /// </summary>
        private const float RunSpeed = 12f;

        /// <summary>
        /// Horizontal distance at which a running dawngrazer runs a player over. The client data says "less than 0.1 unit" from the edge of the bodies, here it is a distance
        /// between their centres: about the width of a dawngrazer and a player together.
        /// </summary>
        private const float TrampleDistance = 2.5f;

        /// <summary>
        /// Vertical distance above which a player is not run over (on a ledge over the path).
        /// </summary>
        private const float TrampleHeight = 4f;

        /// <summary>
        /// Distance of the camera shake spell, from its constraint in the client data.
        /// </summary>
        private const float CameraShakeRange = 50f;

        /// <summary>
        /// Distance to the path at which a player makes a herd run.
        /// </summary>
        private const float WatchRange = 100f;

        private static readonly TimeSpan FirstDelayMin = TimeSpan.FromSeconds(15d);
        private static readonly TimeSpan FirstDelayMax = TimeSpan.FromSeconds(45d);
        private static readonly TimeSpan IntervalMin   = TimeSpan.FromSeconds(75d);
        private static readonly TimeSpan IntervalMax   = TimeSpan.FromSeconds(135d);

        /// <summary>
        /// Time between two dawngrazers setting off, the herd is a column.
        /// </summary>
        private static readonly TimeSpan RunnerInterval = TimeSpan.FromSeconds(0.35d);

        private static readonly TimeSpan TrampleCooldown = TimeSpan.FromSeconds(4d);
        private static readonly TimeSpan ShakeInterval   = TimeSpan.FromSeconds(2.5d);

        /// <summary>
        /// A path of the client data with its lanes: the splines that the dawngrazers of a herd run along, one after the other.
        /// </summary>
        private sealed class Route
        {
            public string Name { get; }
            public ushort[] LaneIds { get; }
            public int RunnerCount { get; }

            public Vector3[][] LaneNodes { get; set; }
            public float[] LaneLengths { get; set; }

            /// <summary>
            /// Points of the path, a player within <see cref="WatchRange"/> of one of them makes the herd run.
            /// </summary>
            public Vector3[] WatchPoints { get; set; }

            /// <summary>
            /// Seconds before the next run.
            /// </summary>
            public double Timer { get; set; }

            /// <summary>
            /// Seconds since the dawngrazers of the current run started to set off.
            /// </summary>
            public double Clock { get; set; }

            /// <summary>
            /// The dawngrazers that have not set off yet, with the time they do, in seconds since the start of the run.
            /// </summary>
            public Queue<(double At, int Lane)> Pending { get; } = new();

            public Route(string name, ushort[] laneIds, int runnerCount)
            {
                Name        = name;
                LaneIds     = laneIds;
                RunnerCount = runnerCount;
            }
        }

        private sealed class Runner
        {
            public ICreatureEntity Entity { get; }
            public Route Route { get; }

            /// <summary>
            /// Time of the script clock at which the dawngrazer has reached the end of its lane and disappears.
            /// </summary>
            public double EndsAt { get; }

            public Runner(ICreatureEntity entity, Route route, double endsAt)
            {
                Entity = entity;
                Route  = route;
                EndsAt = endsAt;
            }
        }

        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;
        private readonly ICreatureInfoManager creatureInfoManager;
        private readonly IFactory<ISpellParameters> spellParametersFactory;

        public DawngrazerStampedeMapScript(
            IGameTableManager gameTableManager,
            ICreatureInfoManager creatureInfoManager,
            IFactory<ISpellParameters> spellParametersFactory)
        {
            this.gameTableManager       = gameTableManager;
            this.creatureInfoManager    = creatureInfoManager;
            this.spellParametersFactory = spellParametersFactory;
        }

        #endregion

        private readonly List<Route> routes =
        [
            // from the herd of the sniff to the north east
            new Route("Mystwood valley", [8004, 8005, 8006, 10831, 10832], 15),

            // through the pass of Tender Choshi
            new Route("Tender Choshi pass", [13732, 13733, 13734], 9)
        ];

        private readonly Dictionary<uint, IPlayer> players = [];
        private readonly Dictionary<uint, ICreatureEntity> herd = [];
        private readonly List<Runner> runners = [];

        private readonly Dictionary<uint, double> trampleUntil = [];
        private readonly Dictionary<uint, double> shakeUntil = [];

        private IBaseMap map;
        private double clock;

        public void OnLoad(IBaseMap owner)
        {
            map = owner;

            foreach (Route route in routes)
            {
                route.LaneNodes   = route.LaneIds.Select(LoadLane).ToArray();
                route.LaneLengths = route.LaneNodes.Select(GetLength).ToArray();
                route.WatchPoints = GetWatchPoints(route.LaneNodes[0]);
                route.Timer       = RandomSeconds(FirstDelayMin, FirstDelayMax);
            }
        }

        public void OnAddToMap(IGridEntity entity)
        {
            switch (entity)
            {
                case IPlayer player:
                    players[player.Guid] = player;
                    break;
                // the dawngrazers of the sniff, one of them summons the ones that run
                case ICreatureEntity { CreatureId: DawngrazerCreatureId, SummonerGuid: null } creature:
                    herd[creature.Guid] = creature;
                    break;
            }
        }

        public void OnRemoveFromMap(IGridEntity entity)
        {
            players.Remove(entity.Guid);
            herd.Remove(entity.Guid);
            trampleUntil.Remove(entity.Guid);
            shakeUntil.Remove(entity.Guid);
        }

        public void Update(double lastTick)
        {
            clock += lastTick;

            foreach (Route route in routes)
                UpdateRoute(route, lastTick);

            if (runners.Count == 0)
                return;

            UpdateRunners();
            UpdatePlayers();
        }

        private void UpdateRoute(Route route, double lastTick)
        {
            // the dawngrazers are setting off
            if (route.Pending.Count > 0)
            {
                route.Clock += lastTick;
                while (route.Pending.Count > 0 && route.Pending.Peek().At <= route.Clock)
                    SetOff(route, route.Pending.Dequeue().Lane);

                return;
            }

            route.Timer -= lastTick;
            if (route.Timer > 0d)
                return;

            // waits for someone to see it, and for the last run to be over
            if (runners.Any(r => r.Route == route) || !IsWatched(route) || GetSummoner() == null)
                return;

            Start(route);
        }

        private void Start(Route route)
        {
            route.Clock = 0d;
            route.Timer = RandomSeconds(IntervalMin, IntervalMax);

            for (int i = 0; i < route.RunnerCount; i++)
                route.Pending.Enqueue((i * RunnerInterval.TotalSeconds, i % route.LaneIds.Length));
        }

        /// <summary>
        /// Summon a dawngrazer at the start of the lane and send it along the spline of the lane.
        /// </summary>
        private void SetOff(Route route, int lane)
        {
            IWorldEntity summoner = GetSummoner();
            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(DawngrazerCreatureId);
            if (summoner == null || creatureInfo == null)
                return;

            summoner.SummonFactory.Summon(creatureInfo, route.LaneNodes[lane][0], Vector3.Zero,
                (_, guid, _) => OnRunnerAdded(route, lane, guid));
        }

        private void OnRunnerAdded(Route route, int lane, uint guid)
        {
            ICreatureEntity runner = map.GetEntity<ICreatureEntity>(guid);
            if (runner == null)
                return;

            runner.MovementManager.SetMode(ModeType.Walk);
            runner.MovementManager.LaunchSpline(route.LaneIds[lane], SplineMode.OneShot, RunSpeed, false);

            // the aura of the stampede: the speed, and what the client shows of it
            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.UserInitiatedSpellCast = false;
            runner.CastSpell(StampedeAuraSpell4Id, parameters);

            runners.Add(new Runner(runner, route, clock + route.LaneLengths[lane] / RunSpeed + 2d));
        }

        /// <summary>
        /// Remove the dawngrazers that have reached the end of their lane, forget the ones that were killed or are gone.
        /// </summary>
        private void UpdateRunners()
        {
            foreach (Runner runner in runners.ToList())
            {
                if (runner.Entity.Map == null || runner.Entity.PendingRemoval || !runner.Entity.IsAlive)
                {
                    runners.Remove(runner);
                    continue;
                }

                if (clock < runner.EndsAt)
                    continue;

                runners.Remove(runner);
                runner.Entity.RemoveFromMap();
            }
        }

        /// <summary>
        /// Knock down the players that a dawngrazer runs over, shake the camera of the ones that are near.
        /// </summary>
        private void UpdatePlayers()
        {
            foreach (IPlayer player in players.Values)
            {
                if (!player.IsAlive)
                    continue;

                ICreatureEntity nearest = null;
                float nearestDistance = float.MaxValue;
                bool trampled = false;

                foreach (Runner runner in runners)
                {
                    ICreatureEntity entity = runner.Entity;

                    float distance = Vector3.Distance(entity.Position, player.Position);
                    if (distance < nearestDistance)
                    {
                        nearest         = entity;
                        nearestDistance = distance;
                    }

                    float horizontal = new Vector2(entity.Position.X - player.Position.X, entity.Position.Z - player.Position.Z).Length();
                    if (horizontal <= TrampleDistance && Math.Abs(entity.Position.Y - player.Position.Y) <= TrampleHeight)
                    {
                        if (IsReady(trampleUntil, player))
                        {
                            Trample(entity, player);
                            trampled = true;
                        }

                        break;
                    }
                }

                if (trampled || nearest == null || nearestDistance > CameraShakeRange || !IsReady(shakeUntil, player))
                    continue;

                shakeUntil[player.Guid] = clock + ShakeInterval.TotalSeconds;
                Cast(nearest, CameraShakeSpell4Id, player);
            }
        }

        private void Trample(ICreatureEntity runner, IPlayer player)
        {
            trampleUntil[player.Guid] = clock + TrampleCooldown.TotalSeconds;
            shakeUntil[player.Guid]   = clock + ShakeInterval.TotalSeconds;

            Cast(runner, KnockdownSpell4Id, player);

            // the Ravel signal of the spell (17998) is what gives the achievement in retail, and only to the players that have not got it
            if (!player.AchievementManager.HasCompletedAchievement(HoofingItAchievementId))
                player.AchievementManager.GrantAchievement(HoofingItAchievementId);
        }

        private void Cast(ICreatureEntity caster, uint spell4Id, IPlayer target)
        {
            ISpellParameters parameters = spellParametersFactory.Resolve();
            parameters.PrimaryTargetId        = target.Guid;
            parameters.UserInitiatedSpellCast = false;
            caster.CastSpell(spell4Id, parameters);
        }

        private bool IsReady(Dictionary<uint, double> cooldowns, IPlayer player)
        {
            return !cooldowns.TryGetValue(player.Guid, out double until) || until <= clock;
        }

        /// <summary>
        /// Return a dawngrazer of the sniff, the one that summons the dawngrazers that run.
        /// </summary>
        private IWorldEntity GetSummoner()
        {
            return herd.Values.FirstOrDefault(c => c.Map != null && !c.PendingRemoval && c.IsAlive);
        }

        /// <summary>
        /// Return whether a player is near enough to the path of the route to see the herd run.
        /// </summary>
        private bool IsWatched(Route route)
        {
            foreach (IPlayer player in players.Values)
            {
                foreach (Vector3 point in route.WatchPoints)
                    if (Vector3.Distance(player.Position, point) <= WatchRange)
                        return true;
            }

            return false;
        }

        /// <summary>
        /// Return the nodes of the spline in the client data.
        /// </summary>
        private Vector3[] LoadLane(ushort splineId)
        {
            return gameTableManager.Spline2Node.Entries
                .Where(n => n.SplineId == splineId)
                .OrderBy(n => n.Ordinal)
                .Select(n => new Vector3(n.Position0, n.Position1, n.Position2))
                .ToArray();
        }

        private static float GetLength(Vector3[] nodes)
        {
            float length = 0f;
            for (int i = 1; i < nodes.Length; i++)
                length += Vector3.Distance(nodes[i - 1], nodes[i]);

            return length;
        }

        private static Vector3[] GetWatchPoints(Vector3[] nodes)
        {
            var points = new List<Vector3>();
            for (int i = 0; i < nodes.Length; i += 6)
                points.Add(nodes[i]);

            points.Add(nodes[^1]);
            return points.ToArray();
        }

        private static double RandomSeconds(TimeSpan min, TimeSpan max)
        {
            return min.TotalSeconds + Random.Shared.NextDouble() * (max - min).TotalSeconds;
        }
    }
}
