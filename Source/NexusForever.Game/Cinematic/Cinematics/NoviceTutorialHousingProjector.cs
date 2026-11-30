using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Reputation;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <remarks>
    /// Faction-specific actor sets and dialogue are real client data ("GC297 - NPE - Exile Housing" /
    /// "GC292 - NPE - Dominion Housing", text 749300/749302 Exile and 749310/749312 Dominion - "Your land is
    /// your business with the Protostar Modifiable, Landscape Program." / "with Protostar.", spoken by
    /// Phineas, Protostar's housing spokesperson). Positions use the real Protostar's Model Skyplot area
    /// (World 3460, shared by both factions), confirmed via reference footage - the cinematic shows the
    /// floating model skyplot itself (already the teleport destination, not the real-world projector prop the
    /// player clicked to get there). Exact per-actor rotations/camera choreography/timing aren't available
    /// (unlike <see cref="NoviceTutorialCombatProjector"/>, which was built from a fully reverse-engineered
    /// dump) - approximated as a static shot instead.
    /// </remarks>
    public class NoviceTutorialHousingProjector : CinematicBase, INoviceTutorialHousingProjector
    {
        const uint ACTOR_EXILE_CAMERA             = 73560;
        const uint ACTOR_EXILE_PHINEAS             = 73561;
        const uint ACTOR_EXILE_OVERLAYS            = 73562;
        const uint ACTOR_EXILE_CONSTRUCTION_PROPS  = 73730;

        const uint ACTOR_DOMINION_CAMERA            = 73588;
        const uint ACTOR_DOMINION_PHINEAS           = 73589;
        const uint ACTOR_DOMINION_OVERLAYS          = 73590;
        const uint ACTOR_DOMINION_CONSTRUCTION_PROPS = 73729;

        const uint TEXT_EXILE_LAND_IS_YOUR_BUSINESS    = 749300;
        const uint TEXT_EXILE_WITH_PROTOSTAR           = 749302;
        const uint TEXT_DOMINION_LAND_IS_YOUR_BUSINESS = 749310;
        const uint TEXT_DOMINION_WITH_PROTOSTAR        = 749312;

        private uint actorCamera;

        protected override void Setup()
        {
            Duration          = 7000;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1500, 0, 1500);
            EndTransition     = new Transition(5500, CameraAddFlags.WhiteOut, 0, 1500, 0, 1500);

            SetupActors();
            SetupCamera();

            bool dominion = Player.Faction1 == Faction.Dominion;
            AddText(dominion ? TEXT_DOMINION_LAND_IS_YOUR_BUSINESS : TEXT_EXILE_LAND_IS_YOUR_BUSINESS, 1500, 4000);
            AddText(dominion ? TEXT_DOMINION_WITH_PROTOSTAR : TEXT_EXILE_WITH_PROTOSTAR, 4100, 6900);
        }

        private void SetupActors()
        {
            bool dominion = Player.Faction1 == Faction.Dominion;

            // real position of Protostar's Model Skyplot itself (the teleport destination), shared by
            // both factions - see HousingHologramProjectorActivateEntityScript
            Position initialPosition = new Position(new Vector3(1398f, -494.42343f, 240f));

            actorCamera = dominion ? ACTOR_DOMINION_CAMERA : ACTOR_EXILE_CAMERA;
            uint actorPhineas            = dominion ? ACTOR_DOMINION_PHINEAS : ACTOR_EXILE_PHINEAS;
            uint actorOverlays           = dominion ? ACTOR_DOMINION_OVERLAYS : ACTOR_EXILE_OVERLAYS;
            uint actorConstructionProps  = dominion ? ACTOR_DOMINION_CONSTRUCTION_PROPS : ACTOR_EXILE_CONSTRUCTION_PROPS;

            AddActor(new Actor(actorCamera, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition),
            [
                new VisualEffect(45237)
            ]);

            AddActor(new Actor(actorPhineas, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition),
            [
                new VisualEffect(45237)
            ]);

            AddActor(new Actor(actorOverlays, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition), []);

            AddActor(new Actor(actorConstructionProps, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition), []);
        }

        private void SetupCamera()
        {
            Camera mainCam = new Camera(GetActor(actorCamera), 7, 0, true, 0, 1500, 0, 1500);
            AddCamera(mainCam);
        }

        protected override void Play()
        {
            base.Play();

            Player.Session.EnqueueMessageEncrypted(new ServerCinematicTransitionDurationSet
            {
                Type          = ScaleTransitionType.StartMinimized,
                DurationStart = 1500,
                DurationMid   = 0,
                DurationEnd   = 1500
            });

            foreach (IKeyframeAction keyframeAction in Keyframes)
                keyframeAction.Send(Player.Session);
        }
    }
}
