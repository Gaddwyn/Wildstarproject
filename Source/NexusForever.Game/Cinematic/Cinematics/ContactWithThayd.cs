using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <summary>
    /// "GC004 - Contact with Thayd": the rescue ship that the three signal flares called flies in, lands on the landing pad of Settler's Reach, the settlers board it, it takes off, is shot down by the
    /// Dominion and crashes in a white flash. Played when the player lights the last signal flare of quest 3673 "Contact with Thayd".
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a reconstruction, not a replay of a retail capture (nothing of it was sniffed). The reference is the video "Leveling Up in Wildstar - Ep. 02 - Setting Up Camp in the Northern Wilds"
    /// (youtube MTV3Ha4DEMw, 11:35), which shows the scene as it was at the end: ONE camera for the whole 54 seconds, the one of the camp (Spline2 3877), that looks up at the sky, follows the ship
    /// down to the green landing pad (gold steps), stays on it while the pilot talks and then pans while the ship takes off, is hit, smokes and falls; the scene ends in a white flash and the player
    /// is back at the flares, with the fires and the pink smoke of the flares. There is no one in the close-ups: the settlers are tiny figures on the pad. (An older version of the scene, with Sadie
    /// and Deadeye talking in close-ups, was used for the first five versions of this class: it is not the one of this client.) The video's captions give when each line is said (time in the scene =
    /// time in the video - 697.5s). What comes from the client data:
    /// </para>
    /// <list type="bullet">
    /// <item>Cinematic 4 (the numbering of the cinematics of this client follows their "GCnnn" name), the effects bed "Play_gc004_ContactWithThayd_SoundFX" (VisualEffect 40522), the sound of the
    /// ship "Play_Cinematic_LaCucaracha" (40599, with its stop event), the score of the scene (the sound event "Play_gc004_Contact_With_Thayd", 60946, which no VisualEffect refers to but the
    /// SoundZoneKit 991 does through its music set 259, applied by the VisualEffect 40509) and the subtitles, the lines of the pilot of the rescue ship: LocalizedText 578208 to 578221.</item>
    /// <item>The ship, creature 12523 "Exile Rescue Ship" (display info 22960 = Art\Prop\Constructed\Ship\GeneralCargoShip\LaCucaracha\PRP_Ship_CargoShip_LaCucaracha_000.m3), and the only actor that is
    /// named after the cinematic, creature 50745 "GC004 - Contact with Thayd - Death FX" (display info 32590 = the same model's "_deathFX" version, 0.6 MB instead of 6, made to fall and break). Both
    /// have the same animation table: Ship_Land 1145 (16s), Ship_Takeoff 1144 (16.667s), Ship_Fly_Start/Idle/End 1146-1148, AP_State1_Death 1114 (11.667s), and the visual effects that play them:
    /// 9121 lands the ship (Land, a loop, then Takeoff at its end), 15489 is the takeoff and 6726 the death. Their lengths fit the video: the landing, 16 seconds from 8.5s, is over when the pilot
    /// says "All aboard", the takeoff starts at 35s, the ship's death animation starts at 38.2s (its damage shows 3.3s later, at "We're hit!") and the Death FX is started at 44.8s: its animation explodes
    /// 8.7 seconds into it, which is the white flash of the video at 53.5s (a FullScreenEffect over the screen). The video's ship barely leaves the pad before it is hit.</item>
    /// <item>The ship's flight: Spline2 3123 (CatmullRom of the world, 384 units) comes from (4470, -706, -5294), climbs to 100 units over the ground at (4421, -647, -5444) and goes down to (4372, -713,
    /// -5586), 32 units over the ground, from where the animation of the model lands it (the spline itself ends on the ground at (4351, -746, -5614)), heading north-north-west, Spline2 3877 (52.8 seconds from (4300, -729, -5619), which looks towards the start of the flight, then at the landing from 50 units,
    /// and circles it along the line of the flares). The ship is huge: it stands on legs of 15 units, and its ramp, at its tail, is 17 units over the ground.</item>
    /// <item>The settlers: the three "Settler's Reach Evacuee" of the vignette (12583-12585) run to the ship along Spline2 3108, 3109 and 3113 (7.3 seconds each, from (4297, -739, -5556), up the
    /// ramp to (4356, -729, -5588)).</item>
    /// </list>
    /// <para>
    /// TODO: not compared to retail. Guessed: whether the actors really follow the splines (it worked in the fourth version: the ship landed and the evacuees ran), how long the ship takes to arrive,
    /// when the evacuees run and the survivors board, and where the Death FX falls (it starts where the ship landed). The voices are not started by anything known (the video has them): whether
    /// they are in the events above is to be checked in game. The anti-air burst is not reproduced.
    /// </para>
    /// </remarks>
    public class ContactWithThayd : CinematicBase, IContactWithThayd
    {
        /// <summary>
        /// "Exile Rescue Ship", the ship that lands.
        /// </summary>
        private const uint ActorShip = 12523;

        /// <summary>
        /// "GC004 - Contact with Thayd - Death FX", the ship when it falls.
        /// </summary>
        private const uint ActorDeathFx = 50745;

        private const uint VisualEffectMuteGameAudio = 21853;
        private const uint VisualEffectSoundFx       = 40522;

        /// <summary>
        /// VisualType 8 (a sound zone kit), as the 29743 of the Levian Bay cinematic: SoundZoneKit 991 -> SoundMusicSet 259 -> the sound event "Play_gc004_Contact_With_Thayd" (stopped by
        /// "Stop_All_Ambience_4s_Fade"), the score of the scene, and the only way found to start it (no VisualEffect refers to the event itself).
        /// </summary>
        private const uint VisualEffectMusic         = 40509;
        private const uint VisualEffectShipSound     = 40599;
        // Ship_Fly_End (10s) then Ship_Land (16s): the legs come down and the ramp lowers (the chain 9121, Land then a wait then Takeoff, showed the ship in its landed pose from the start)
        private const uint VisualEffectShipLanding   = 9946;
        private const uint VisualEffectShipTakeoff   = 15489;
        private const uint VisualEffectShipDeath     = 6726;

        // Default_Run (4s)
        private const uint VisualEffectRun = 21629;
        private const uint RunLength       = 4000u;

        // AP_State1_Death, the length of the death animation of the ship
        private const uint DeathLength = 11668u;

        // the ship is hit and falls (AP_State1_Death of the ship, 11.7s, from DeathDelay: its first sparks and smoke show 3.3 seconds into it, in the recording of the ninth version, and the sound of the
        // hit was heard before them) and the explosion model (the Death FX) is started so that its own death animation, which explodes 8.7 seconds into it (a burst of white and pink light with debris,
        // seen in the recording of the seventh version), explodes at 53.5s, the white flash of the video that ends the scene
        private const uint ExplosionAt = 8700u;
        private const uint ExplosionTime = 53500u;

        // the ship's own death animation makes it fall out of sight this long after it starts
        private const uint ShipFallsAt = 9000u;

        // the white flash: the FullScreenEffect 7 of the client, "CC - Blind - WTE" (a white shutter), over the explosion (the fade to black that the camera's end transition does was all that the
        // ninth version showed)
        private const uint FullScreenEffectWhite = 7;
        private const uint FlashLength = 1500u;

        // the flight of the ship: Spline2 3123, its first node, the heading of its first segment (yaw of an entity: 0 looks north, -Z, a positive angle turns west) and the length of the part of it that
        // the ship follows, up to its third node, (4372, -713, -5586), 32 units over the ground (FrameTime of that node). The last part of the spline lands the ship on the ground, but the landing is
        // the animation of the model (Ship_Land starts about 30 units over its origin and brings the ship down, which is what the third version of the cinematic showed: the ship, put on the ground,
        // came down in the first seconds), so the ship is replaced there by another actor that lands. The sixth and seventh versions followed the whole spline: the ship was 30 units too close to the
        // camera and static.
        private const uint ShipFlightSpline = 3123;
        private static readonly Vector3 ShipFlightStart = new(4469.9907f, -706.5613f, -5294.0786f);
        private const float ShipFlightStartAngle = 0.316f;
        private const float ShipFlightLength = 334.966f;

        // where the ship lands and which way it faces (the heading of the last segment of its flight). The third node of its flight, (4371.6, -5586), was used until the ninth version: the ship was
        // 20 units too far to the right (south-west) in the shot (the recording of the ninth version against the video: its hull was 25% of the width of the screen to the right of the video's, and the
        // evacuees' runs, which end at the top of its ramp, (4356, -729, -5588), ended 300 pixels to the left of its door), so the landing is 22 units along the camera's left, (+14.5, -17).
        private static readonly Vector2 ShipLanding = new(4386f, -5603f);
        private const float ShipLandedAngle = 0.335f;

        // the three evacuees of the vignette run to the ship along the three runs of the data (Spline2 3108, 3109 and 3113: 7.3 seconds at the speed of 10 units per second, from (4297, -739, -5556) at
        // the camp, to the foot of the ramp, (4340, -740, -5576) after 5 seconds, and up it to its top, (4356, -729, -5588)): creature, Spline2, first node of the spline (where they stand), length of
        // the run in seconds, when they start (ms). They reach the foot of the ramp 5 seconds after they start, one after the other from the pilot's "All aboard" (23.4s) to the takeoff (35s): the
        // video's last figures are still on the pad at 34s.
        // Each Spline2 is used by ONE actor: in the tenth and eleventh versions two actors followed each of the three splines (and the ninth had three actors on the walk 3142) and none of them was
        // ever seen, while the three evacuees of the ninth version, one on each spline, were: the client probably keeps one actor for each spline.
        private static readonly (uint Creature, uint Spline, Vector3 Start, float Seconds, uint StartAt)[] Boarders =
        [
            (12583, 3108, new Vector3(4297.0234f, -739.09033f, -5556.3535f), 7.283f, 22500u),
            (12584, 3109, new Vector3(4297.339f, -738.18823f, -5551.5083f), 7.626f, 24500u),
            (12585, 3113, new Vector3(4295.388f, -739.6512f, -5558.3823f), 7.361f, 26500u)
        ];

        // the three Crash Survivors of the camp wait at the foot of the ramp (4340, -5576), where the evacuees' runs reach it, and board at the pilot's "Please take your seats", "We'll have you in
        // Thayd" and "Everyone set?": creature, offset (x, z) from the foot of the ramp, when they are gone (ms)
        private static readonly Vector2 RampFoot = new(4340.3f, -5575.9f);
        private static readonly (uint Creature, float X, float Z, uint BoardAt)[] Survivors =
        [
            (11173, 1.5f, 3.5f, 29000u), (11175, -2.5f, 1.5f, 31500u), (12835, 3.5f, -2f, 34000u)
        ];

        // the way they face at the start (the first node of the spline of the first one, towards the ramp)
        private const float Facing = -1.0603f;

        // the ground height when the map cannot tell
        private const float FallbackGround = -746f;

        // the pilot's lines (LocalizedText), when they start and end (ms), from the captions of the video. Every start and end must be different
        private static readonly (uint Text, uint Start, uint End)[] Subtitles =
        [
            (578208, 2800, 4500),   // Cavalry's here.
            (578209, 4700, 7100),   // Heard you folks were having some trouble.
            (578210, 7300, 10100),  // You just hold tight and we'll get you out of there.
            (578211, 10300, 12800), // Descending to LZ. Stand clear.
            (578212, 23400, 25200), // All aboard, folks.
            (578213, 25500, 29000), // Please take your seats, we're on a tight schedule.
            (578214, 29500, 32400), // We'll have you in Thayd in no time.
            (578215, 32800, 34500), // Everyone set?
            (578216, 35000, 37500), // And we are out of here.
            (578217, 38300, 40800), // What the...? Missile lock?
            (578218, 41200, 45000), // We're hit! Hold steady, I think we can... Another hit!
            (578219, 46800, 49300), // We lost motivator control...
            (578220, 49800, 52800), //  - can't maintain! We're going down! I repeat!
            (578221, 53000, 54500)  // We are going down!
        ];

        public bool UseSplines { get; set; } = true;

        /// <summary>
        /// The movement mode of the three evacuees that run to the ship: 0 Walk (default: the client puts them on the ground, so they are hidden when they reach the foot of the ramp), 1 Swim and
        /// 3 Free (they follow the height of their run, up the ramp: not tested, the tenth version used the Free mode and nobody was seen, but it may have been for another reason, see Boarders).
        /// </summary>
        public uint BoarderMode { get; set; } = (uint)ModeType.Walk;

        /// <summary>
        /// Where the ship lands; its height is the one of the terrain (NaN, the default) unless it is given.
        /// </summary>
        public Vector3 ShipPosition { get; set; } = new(ShipLanding.X, float.NaN, ShipLanding.Y);
        public float ShipAngle { get; set; } = ShipLandedAngle;

        /// <summary>
        /// Milliseconds that the flight of the ship lasts, up to the point where it starts to land (the pilot says "Descending to LZ" at 10s): the landing, 16 seconds, is over when he says "All
        /// aboard".
        /// </summary>
        public uint ArrivalDuration { get; set; } = 8500u;

        // the ship lifts off when the pilot says "And we are out of here" and is hit just after "We're hit!" (41.2s) is said: its damage shows 3.3 seconds after its death animation starts, so that
        // starts 3 seconds before: the ship hardly leaves the pad (the video)
        public uint TakeoffDelay { get; set; } = 35000u;
        public uint DeathDelay { get; set; } = 38200u;
        public uint CameraSpline { get; set; } = 3877u;

        protected override void Setup()
        {
            // the scene ends in the flash of the explosion of the ship (the camera's spline, 52.8 seconds, ends about then)
            Duration          = ExplosionTime + FlashLength;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            CinematicId       = 4;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1000, 0, 1500);
            EndTransition     = new Transition(Duration - 400u, CameraAddFlags.WhiteOut, 0, 300, 0, 300);

            SetupShip();
            SetupSettlers();
            SetupTexts();

            // the camera of the camp, for the whole scene
            var camera = new Camera(CameraSpline, 0, 0, 1f, useRotation: true);
            AddCamera(camera);
            camera.AddTransition(0, 0, 1500, 0, 1500);

            // the white flash of the explosion
            Keyframes.Add(new FullScreenEffectKeyframe(ExplosionTime - 200u, FullScreenEffectWhite, FlashLength - 100u));

            Keyframes.Add(new VisualEffect(VisualEffectMuteGameAudio, Player.Guid));
            Keyframes.Add(new VisualEffect(VisualEffectSoundFx, Player.Guid));

            // the score of the scene, for as long as the scene lasts
            Keyframes.Add(new VisualEffect(VisualEffectMusic, Player.Guid, null, 0u, Duration, removeOnCameraEnd: true));
        }

        /// <summary>
        /// The ship flies in along its spline, then another ship takes its place: it lands (legs down, ramp lowered), waits, takes off, is hit and falls, and the Death FX explodes where it fell.
        /// </summary>
        private void SetupShip()
        {
            const EntityCreateFlag flags = EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq;

            Vector3 landing = ShipGround;

            // the sound of the ship, for the whole scene
            Keyframes.Add(new VisualEffect(VisualEffectShipSound, Player.Guid));

            // the flight: the ship starts at the first node of its spline and follows it up to where it lands; without splines the landing ship is there from the start
            uint landAt = 0u;
            if (UseSplines)
            {
                landAt = Math.Max(ArrivalDuration, 1000u);

                var flight = new Actor(ActorShip, flags, ShipFlightStartAngle, new Position(ShipFlightStart));
                AddActor(flight, []);
                AddMovement(flight, ShipFlightSpline, 0u, ShipFlightLength / (landAt / 1000f));
                Keyframes.Add(new ActorVisibility(landAt, flight, hide: true));
            }

            // the landing ship: it exists from the start but is hidden until the flight ends, because its animation (the chain 9946: Ship_Fly_End 10s then Ship_Land 16s) is already running when it shows
            // (the pilot says "All aboard" when it is over); the takeoff stops when the ship is hit, and the death animation of the ship, 11.7s, shows it damaged and falling
            var ship = new Actor(ActorShip, flags, ShipAngle, new Position(landing));
            AddActor(ship,
            [
                new VisualEffect(VisualEffectShipLanding),
                new VisualEffect(VisualEffectShipTakeoff, ship.UnitId, null, TakeoffDelay, DeathDelay - TakeoffDelay),
                new VisualEffect(VisualEffectShipDeath, delay: DeathDelay)
            ]);

            if (UseSplines)
            {
                Keyframes.Add(new ActorVisibility(0u, ship, hide: true));
                Keyframes.Add(new ActorVisibility(landAt, ship, hide: false));
            }

            // the ship is gone when its death animation has made it fall out of sight, 8.5 seconds into it (in the recording of the eleventh version it vanished then, in a cloud of orange smoke, and
            // came back when the animation ended, 11.7 seconds into it, to stay in its resting pose until the flash of the explosion model at 53.5s: it is hidden before it comes back)
            Keyframes.Add(new ActorVisibility(DeathDelay + ShipFallsAt, ship, hide: true));

            // the Death FX is the explosion: its death animation explodes 8.7 seconds in
            uint explosionStart = ExplosionTime - ExplosionAt;
            var deathFx = new Actor(ActorDeathFx, flags, ShipAngle, new Position(landing), initialDelay: explosionStart);

            // an actor that is created later does not get the angle that Actor sends, which has no delay: send it again for the moment it exists
            deathFx.AddPacketToSend(new ServerCinematicActorAngle
            {
                Delay  = explosionStart,
                UnitId = deathFx.UnitId,
                Angle  = ShipAngle
            });
            AddActor(deathFx,
            [
                new VisualEffect(VisualEffectShipDeath, delay: explosionStart)
            ]);
        }

        /// <summary>
        /// The settlers: three survivors wait at the foot of the ramp and the three evacuees run to it, all of them on the ground (Walk mode), and board.
        /// </summary>
        private void SetupSettlers()
        {
            const EntityCreateFlag flags = EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq;
            var mode = (ModeType)BoarderMode;

            foreach ((uint creature, uint spline, Vector3 start, float seconds, uint startAt) in Boarders)
            {
                // they stand where their run starts and run it. In the Walk mode the client puts them on the ground whatever the height of the run, so they are hidden just after the foot of the ramp,
                // 5.8 seconds into the run, as they would run under it; in the other modes they climb it to its top (the Free mode showed nobody)
                Vector3 at = mode == ModeType.Walk ? At(start.X, start.Z) : start;
                var runner = new Actor(creature, flags, Facing, new Position(at), movementMode: mode);
                AddActor(runner, []);

                if (!UseSplines)
                    continue;

                uint length = mode == ModeType.Walk ? 5800u : (uint)(seconds * 1000f);
                AddMovement(runner, spline, startAt, 1f);
                AddRun(runner, startAt, length);
                Keyframes.Add(new ActorVisibility(startAt + length + 200u, runner, hide: true));
            }

            foreach ((uint creature, float x, float z, uint boardAt) in Survivors)
            {
                var survivor = new Actor(creature, flags, Facing, new Position(At(RampFoot.X + x, RampFoot.Y + z)), movementMode: ModeType.Walk);
                AddActor(survivor, []);
                Keyframes.Add(new ActorVisibility(boardAt, survivor, hide: true));
            }
        }

        /// <summary>
        /// Make an actor follow a spline from the supplied time. Its speed is the FrameTime of the spline per second (the length of the spline in seconds for the splines that count the time).
        /// </summary>
        private static void AddMovement(IActor actor, uint spline, uint start, float speed)
        {
            actor.AddPacketToSend(new ServerCinematicActorSpline
            {
                Delay       = start,
                UnitId      = actor.UnitId,
                SplineId    = spline,
                SplineSpeed = speed,
                SplineMode  = 0u,
                UseRotation = true,
                Strafe      = false
            });
        }

        /// <summary>
        /// Play the running animation of an actor for as long as it moves, chained as the animation is 4 seconds long.
        /// </summary>
        private static void AddRun(IActor actor, uint start, uint length)
        {
            for (uint at = 0u; at < length; at += RunLength)
                actor.AddVisualEffect(new VisualEffect(VisualEffectRun, delay: start + at));
        }

        /// <summary>
        /// The pilot's lines.
        /// </summary>
        private void SetupTexts()
        {
            foreach ((uint text, uint start, uint end) in Subtitles)
                AddText(text, start, end);
        }

        /// <summary>
        /// A point of the map on the terrain.
        /// </summary>
        private Vector3 At(float x, float z)
        {
            return new Vector3(x, Player.Map?.GetTerrainHeight(x, z) ?? FallbackGround, z);
        }

        /// <summary>
        /// Where the ship lands, with the height of the terrain if none was given.
        /// </summary>
        private Vector3 ShipGround => float.IsNaN(ShipPosition.Y) ? At(ShipPosition.X, ShipPosition.Z) : ShipPosition;

        protected override void Play()
        {
            base.Play();

            foreach (IKeyframeAction keyframeAction in Keyframes)
                keyframeAction.Send(Player.Session);
        }
    }
}
