using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;
using NexusForever.Shared.Game.Events;
using NLog;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <summary>
    /// "GC005": the Dominion shuttles of Camp Icefury lift off with the survivors of Settler's Reach and fly to Algoroc. Played when the player activates the Ship Controls (27196) of
    /// "More Important Than Revenge" (3963), before they arrive at Tremor Ridge.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a reconstruction, not a replay of a retail capture. The reference is the video "Leveling Up in Wildstar - Ep. 03 - Arrival in Algoroc" (youtube gGpVq-hKkYY, 6:57 to 7:21), which
    /// shows it as one shot from the west of the camp of about 24 seconds with "After a beating like that, they won't need these ships. Let's get these rustbuckets airborne, people! Roger that.
    /// Engaging engines in 3... 2... 1.": two Dominion shuttles stand on the pads of the camp in the evening light, rise and turn, and fly away into the distance while the camera follows the sky. What
    /// comes from the client data:
    /// </para>
    /// <list type="bullet">
    /// <item>The lines, LocalizedText 578229 to 578233 (they follow the lines of "Contact with Thayd", 578208-578221, in the table: the cinematics are in the order of their number, this is the fifth).</item>
    /// <item>The shuttles: the sniff of the zone has them as the platforms "[PH] Icestalker Cruiser - Flavor" 13016 and "- Rotated Ship" 13082 (Art\Prop\Constructed\Ship\Imperium\Transport\
    /// PRP_Ship_Imperium_Transport_000 and _001) at (4529, -691, -5148) and (4548, -691, -5205), with the yaw of the flights as their rotation. The creatures that fly are "[PH] Icestalker Cruiser -
    /// Flavor - Q3963", 20990 and 20991, which are the same models and that are not platforms; every cinematic hides the units of the world, the platforms included.</item>
    /// <item>The camera, Spline2 3860 of the world 426 (26.4 seconds): it starts 130 units west of the shuttles, looks at them, then climbs to 150 units over the camp and looks back at them.</item>
    /// <item>The flights, Spline2 4050 and 4086, whose first node is at the pads: the shuttle stands there for 3 to 4 seconds, rises straight up 190 units in 6 seconds while it turns, hangs there, then
    /// goes 1800 units to (3262, -492, -3850) and (3121, -518, -3961), towards Algoroc, in the last second (12.3 and 12.7 seconds in all). Their nodes have a field of view (the baked cameras of the
    /// authoring tool): a cinematic actor does not follow them (the shuttles stood still for the 24 seconds of the first recording), a unit of the world does, like it follows any Spline2.</item>
    /// <item>The animation of the models: the transports have the sequences of the ship of "Contact with Thayd" (Ship_Takeoff 16.7 seconds, Ship_Fly_Start, Ship_Fly_Idle, Ship_Fly_End, Ship_Land),
    /// the visual effect 15489 plays Ship_Takeoff.</item>
    /// <item>The two Ship Controls (27196) that the player activates are inside the shuttles, 20 units from their starting nodes, with the same orientation (the player walks in the platform of the ship).</item>
    /// </list>
    /// <para>
    /// The shuttles that the player sees are creatures of the world (20990 and 20991, summoned at the pads when the cinematic starts and removed when it ends) that follow the splines of the flights; they
    /// are only visible to a player that watches this cinematic (<c>Script.Alizar</c> <c>ShuttleDepartureVisibilityEntityScript</c>), and the cinematic shows them (it hides the units of the world). The
    /// rotation of the shuttle follows the nodes of the spline (<see cref="ModeRotationSpline"/>), or the direction of the movement.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. From the frames of the video: the shuttles are on the ground until 8.7 seconds into the shot, the one on the right of the shot lifts at 9.7 and is high at 11, both are
    /// in the sky at 14 (the camera is near them), they are still there at 17.7 and gone at 19.7 (the dash of the flights, at 18.5 seconds with these times); the shot ends at 23.7 (black). Guessed: when
    /// exactly each shuttle starts (the second one is later by 0.8 seconds), when the animation of the model starts (a second before the lift), that no sound is sent (no sound event of the scene is known)
    /// and the rotation that the creatures have on the pads before the flight.
    /// </para>
    /// </remarks>
    public class NorthernWildsShuttlesDeparture : CinematicBase, INorthernWildsShuttlesDeparture
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // the shuttles of the cinematic: "[PH] Icestalker Cruiser - Flavor - Q3963" (20990 and 20991, creatures of the type Simple) that have the models of the platforms of the sniff, "[PH] Icestalker
        // Cruiser - Flavor" (13016, Transport_000) and "- Rotated Ship" (13082, Transport_001), that stand in the world at the first nodes of the flights
        private const uint ShuttleA = 20990;
        private const uint ShuttleB = 20991;

        // "ship controls - q3963 northern wilds": the shuttles are summoned from one of them
        private const uint ShipControlsCreatureId = 27196;

        private const uint CameraSpline  = 3860;

        // what makes the shuttles leave (Mode, a sum)
        private const uint ModeAnimation      = 1u;  // the takeoff animation of the model (Ship_Takeoff)
        private const uint ModeCameraSplines  = 2u;  // actors: the baked splines 4050 and 4086 (they did not move)
        private const uint ModeFlightSplines  = 4u;  // actors: the paths 3481 and 3482 near the pads (they went into the ground)
        private const uint ModeWorldShuttles  = 8u;  // creatures of the world that follow 4050 and 4086
        private const uint ModeRotationSpline = 16u; // the world shuttles take their rotation from the nodes of the spline, not from the direction of the movement
        private const uint ModeMoveState      = 32u; // the world shuttles are put in the Move state (and its default movement animation) while they fly, as the creatures that walk a spline are

        // the splines of the flights of the shuttles (world 426), at the pads of the camp
        private const ushort FlightSplineA = 4050;
        private const ushort FlightSplineB = 4086;

        // the speed that makes the flights last what their last node says (12.3 and 12.7 seconds, 2014 and 2066 units: the time of a node is its FrameTime, the speed is the length over the time of the spline)
        private const float FlightSpeed = 163f;

        // seconds that the shuttles stand on the pad in their splines before they rise (the first node that is more than 2 units above the pad)
        private const float DwellA = 2.8f;
        private const float DwellB = 3.8f;

        // the paths near the pads, their length (the FrameTime of their last node) and the seconds that an actor takes to fly them (the test modes of the actors)
        private const uint PathSplineA = 3481;
        private const uint PathSplineB = 3482;
        private const float PathLengthA = 468f;
        private const float PathLengthB = 353f;
        private const float PathSeconds = 9f;

        // "Ship_Takeoff" of the transports (the sequence 1144, 16.7 seconds; the ship of "Contact with Thayd" takes off with it), played a second before the shuttle leaves the pad
        private const uint VisualEffectShipTakeoff = 15489;
        private const uint ShipTakeoffLength       = 16667u;
        private const uint ShipTakeoffLead         = 1000u;

        // the first nodes of the flights, where the shuttles stand, and their yaw (platform convention: 0 looks north, a positive angle turns west; a creature has this angle minus pi)
        private static readonly Vector3 StartA = new(4528.94f, -691.25f, -5148.38f);
        private static readonly Vector3 StartB = new(4548.01f, -690.68f, -5204.67f);
        private const float YawA = 0.785f;
        private const float YawB = 2.227f;

        private const uint VisualEffectMuteGameAudio = 21853;

        // the lines: (LocalizedText, start, end) in milliseconds, from the video's captions (the shot starts at 6:57.3 of it)
        private static readonly (uint Text, uint Start, uint End)[] Subtitles =
        [
            (578229, 2200, 4300),   // After a beating like that,
            (578230, 4400, 6500),   // they won't need these ships.
            (578231, 6700, 9700),   // Let's get these rustbuckets airborne, people!
            (578232, 10200, 11800), // Roger that.
            (578233, 14700, 19700)  // Engaging engines in 3... 2... 1.
        ];

        // when the shuttles leave the pad, from the frames of the video (the shot starts at 6:57.3): the one on the right of the shot lifts at 9.7 seconds, the other one a bit later, both are in the sky at
        // 14 and the sky is empty at 19.7; with the 2.8 and 3.8 seconds that the splines stand on the pad, the flights start at 7.0 and 7.8 seconds, and the dash of 4050 that takes them away is at 18.5
        public uint FirstShuttleDelay { get; set; } = 9800u;
        public uint SecondShuttleDelay { get; set; } = 11600u;
        public uint Mode { get; set; } = ModeWorldShuttles | ModeAnimation | ModeRotationSpline;

        // the shuttles of the world of this play, and what summoned them
        private readonly List<uint> shuttleGuids = [];
        private IWorldEntity summoner;

        #region Dependency Injection

        private readonly ICreatureInfoManager creatureInfoManager;

        public NorthernWildsShuttlesDeparture(
            ICreatureInfoManager creatureInfoManager)
        {
            this.creatureInfoManager = creatureInfoManager;
        }

        #endregion

        protected override void Setup()
        {
            Duration          = 24500u;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            CinematicId       = 5;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1000, 0, 1500);
            EndTransition     = new Transition(Duration - 1200u, CameraAddFlags.WhiteOut, 0, 1000, 0, 1000);

            if ((Mode & ModeWorldShuttles) != 0u)
                SetupWorldShuttles();
            else
                SetupActorShuttles();

            foreach ((uint text, uint start, uint end) in Subtitles)
                AddText(text, start, end);

            // the camera of the camp, for the whole scene
            var camera = new Camera(CameraSpline, 0, 0, 1f, useRotation: true);
            AddCamera(camera);
            camera.AddTransition(0, 0, 1500, 0, 1500);

            Keyframes.Add(new VisualEffect(VisualEffectMuteGameAudio, Player.Guid));
        }

        /// <summary>
        /// Summon the two shuttles at the pads: they follow their splines when the time comes (<see cref="OnShuttleAdded"/>), and they are removed when the cinematic is over.
        /// </summary>
        private void SetupWorldShuttles()
        {
            // the shuttles are summoned from the controls that the player used: they stay in the world when the player is taken to Algoroc
            summoner = Player.GetVisibleCreature<IWorldEntity>(ShipControlsCreatureId).FirstOrDefault() ?? Player;

            // the player sees the shuttles from where the vision range of the map reaches them
            float distance = Vector2.Distance(new Vector2(Player.Position.X, Player.Position.Z), new Vector2(StartA.X, StartA.Z));
            if (distance > Player.Map.VisionRange)
                log.Warn($"Shuttles departure: character {Player.CharacterId} is {distance:0} units from the shuttles (vision range {Player.Map.VisionRange}), the shuttles of the cinematic will not be visible.");

            SummonShuttle(ShuttleA, StartA, YawA, FlightSplineA, FirstShuttleDelay, DwellA);
            SummonShuttle(ShuttleB, StartB, YawB, FlightSplineB, SecondShuttleDelay, DwellB);

            // they are gone when the cinematic ends (the callback that the controls set has the player taken away, so this comes first), or a while after it should have
            Action<IPlayer> ended = OnEnded;
            OnEnded = player =>
            {
                RemoveShuttles();
                ended?.Invoke(player);
            };

            Player.Session.Events.EnqueueEvent(new DelayEvent(TimeSpan.FromMilliseconds(Duration + 15000d), RemoveShuttles));
        }

        private void SummonShuttle(uint creatureId, Vector3 start, float yaw, ushort spline, uint liftsAt, float dwell)
        {
            ICreatureInfo creatureInfo = creatureInfoManager.GetCreatureInfo(creatureId);
            if (creatureInfo == null)
                return;

            var rotation = new Vector3(yaw - MathF.PI, 0f, 0f);
            summoner.SummonFactory.Summon(creatureInfo, start, rotation,
                (map, guid, _) => OnShuttleAdded(map, guid, spline, liftsAt, dwell));
        }

        /// <summary>
        /// The shuttle is in the world: the cinematic shows it, it starts its animation and, when the time of its spline comes, its flight.
        /// </summary>
        private void OnShuttleAdded(IBaseMap map, uint guid, ushort spline, uint liftsAt, float dwell)
        {
            shuttleGuids.Add(guid);

            IWorldEntity shuttle = map.GetEntity<IWorldEntity>(guid);
            shuttle?.MovementManager.SetMode(ModeType.Free);

            // the shuttles fly 190 units up and then away, much farther than the vision range of the map (128 units): the player does not lose them from sight while the cinematic plays
            if (shuttle != null)
                Player.PinVision(shuttle);

            log.Info($"Shuttles departure: shuttle {guid} added at {shuttle?.Position}, in the view of character {Player.CharacterId}: {Player.GetVisible<IWorldEntity>(guid) != null}.");

            // every cinematic hides the units of the world
            new UnitVisibility(0u, guid, hide: false).Send(Player.Session);

            if ((Mode & ModeAnimation) != 0u)
            {
                uint takeoffAt = liftsAt > ShipTakeoffLead ? liftsAt - ShipTakeoffLead : 0u;
                new VisualEffect(VisualEffectShipTakeoff, guid, null, takeoffAt, ShipTakeoffLength).Send(Player.Session);
            }

            // the spline stands on the pad for its first seconds: it starts that much before the shuttle must leave
            double launchAt = Math.Max(liftsAt - dwell * 1000d, 0d);
            Player.Session.Events.EnqueueEvent(new DelayEvent(TimeSpan.FromMilliseconds(launchAt), () => LaunchShuttle(map, guid, spline)));
        }

        private void LaunchShuttle(IBaseMap map, uint guid, ushort spline)
        {
            IWorldEntity shuttle = map.GetEntity<IWorldEntity>(guid);
            if (shuttle == null)
                return;

            bool rotation = (Mode & ModeRotationSpline) != 0u;

            if ((Mode & ModeMoveState) != 0u)
            {
                shuttle.MovementManager.LaunchSpline(spline, SplineMode.OneShot, FlightSpeed, rotation);
                return;
            }

            // only the position and the rotation: the Move state and its movement animation made the shuttles shake when they took off (the player's report), the animation of the model is the takeoff
            if (rotation)
                shuttle.MovementManager.SetRotationSpline(spline, SplineMode.OneShot, FlightSpeed);
            else
                shuttle.MovementManager.SetRotationDefaults();

            shuttle.MovementManager.SetPositionSpline(spline, SplineMode.OneShot, FlightSpeed);
        }

        private void RemoveShuttles()
        {
            foreach (uint guid in shuttleGuids.ToList())
            {
                Player.UnpinVision(guid);
                summoner?.SummonFactory.Unsummon(guid);
            }

            shuttleGuids.Clear();
        }

        /// <summary>
        /// The test modes: the shuttles are actors of the cinematic.
        /// </summary>
        private void SetupActorShuttles()
        {
            const EntityCreateFlag flags = EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq;

            var shuttleA = new Actor(ShuttleA, flags, YawA, new Position(StartA));
            AddActor(shuttleA, []);
            AddActorFlight(shuttleA, FirstShuttleDelay, FlightSplineA, PathSplineA, PathLengthA);

            var shuttleB = new Actor(ShuttleB, flags, YawB, new Position(StartB));
            AddActor(shuttleB, []);
            AddActorFlight(shuttleB, SecondShuttleDelay, FlightSplineB, PathSplineB, PathLengthB);
        }

        /// <summary>
        /// Make an actor shuttle leave its pad at the supplied time, the way that <see cref="Mode"/> says.
        /// </summary>
        private void AddActorFlight(IActor shuttle, uint start, uint cameraSpline, uint pathSpline, float pathLength)
        {
            if ((Mode & ModeAnimation) != 0u)
                shuttle.AddVisualEffect(new VisualEffect(VisualEffectShipTakeoff, shuttle.UnitId, null, start, ShipTakeoffLength));

            if ((Mode & ModeCameraSplines) != 0u)
                AddActorSpline(shuttle, cameraSpline, start, 1f);

            if ((Mode & ModeFlightSplines) != 0u)
                AddActorSpline(shuttle, pathSpline, start, pathLength / PathSeconds);
        }

        /// <summary>
        /// Make an actor follow a spline from the supplied time, at the supplied speed (the FrameTime of the spline per second).
        /// </summary>
        private static void AddActorSpline(IActor shuttle, uint spline, uint start, float speed)
        {
            shuttle.AddPacketToSend(new ServerCinematicActorSpline
            {
                Delay       = start,
                UnitId      = shuttle.UnitId,
                SplineId    = spline,
                SplineSpeed = speed,
                SplineMode  = 0u,
                UseRotation = true,
                Strafe      = false
            });
        }

        protected override void Play()
        {
            base.Play();

            foreach (IKeyframeAction keyframeAction in Keyframes)
                keyframeAction.Send(Player.Session);
        }
    }
}
