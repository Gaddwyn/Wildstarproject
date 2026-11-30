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
    /// Real client data ("GC291 - NPE - Dominion Questing" / "GC296 - NPE - Exiles Questing" actor groups,
    /// text 749293/749389 - "You'll find Nexus to be a fascinating planet rife with mysteries." / "I think
    /// it's time I introduced you to some of them.") - a voiceover-only environmental transition (no
    /// dedicated speaker actor beyond Camera/Player/FX, matching Artemis Zin/Dorian Walker continuing to
    /// narrate off-screen). No faction-specific text variant was found, so the same lines are reused for both
    /// factions with the faction-correct actor set. Exact camera choreography isn't available, approximated
    /// as a static shot at the Mission Hologram Projector's teleport destination.
    /// </remarks>
    public class NoviceTutorialQuestingTransition : CinematicBase, INoviceTutorialQuestingTransition
    {
        const uint ACTOR_DOMINION_CAMERA = 73586;
        const uint ACTOR_DOMINION_PLAYER = 74794;
        const uint ACTOR_DOMINION_FX     = 74795;

        const uint ACTOR_EXILE_CAMERA = 73587;
        const uint ACTOR_EXILE_PLAYER = 74798;
        const uint ACTOR_EXILE_FX     = 74799;

        const uint TEXT_FASCINATING_PLANET = 749293;
        const uint TEXT_INTRODUCE_YOU      = 749389;

        private uint actorCamera;

        protected override void Setup()
        {
            Duration          = 6000;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1500, 0, 1500);
            EndTransition     = new Transition(4500, CameraAddFlags.WhiteOut, 0, 1500, 0, 1500);

            SetupActors();
            SetupCamera();

            AddText(TEXT_FASCINATING_PLANET, 1500, 3900);
            AddText(TEXT_INTRODUCE_YOU, 4000, 5900);
        }

        private void SetupActors()
        {
            bool dominion = Player.Faction1 == Faction.Dominion;

            // real position of the Mission Hologram Projector's teleport destination, near the Arcterra
            // circuit puzzle entry point
            Position initialPosition = new Position(new Vector3(577.75f, -425.9503f, 233.97064f));

            actorCamera        = dominion ? ACTOR_DOMINION_CAMERA : ACTOR_EXILE_CAMERA;
            uint actorPlayer    = dominion ? ACTOR_DOMINION_PLAYER : ACTOR_EXILE_PLAYER;
            uint actorFx        = dominion ? ACTOR_DOMINION_FX : ACTOR_EXILE_FX;

            AddActor(new Actor(actorCamera, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition),
            [
                new VisualEffect(45237)
            ]);

            Actor player = new Actor(actorPlayer, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition);
            AddActor(player,
            [
                new VisualEffect(45237)
            ]);

            AddActor(new Actor(actorFx, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition), []);

            SetAsPlayerActor(player, initialPosition, 71);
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
