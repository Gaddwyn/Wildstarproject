using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <remarks>
    /// Real client text confirmed via footage of the Dominion departure (anonymous shuttle-control radio
    /// chatter, not tied to a named character): 585022 "Transport Alpha 2, you are cleared for departure to
    /// - ", 585023 "Levian Bay? That's odd. Not a lot of traffic in and out of there", 585025 "Do give her
    /// my best, won't you? And long live the emperor." No confirmed Exile equivalent exists in the dumped
    /// text - the nearby id range (585010-585029) contains several similar-looking radio exchanges, but none
    /// match this one's "surprised reaction to the destination name" structure, so rather than guessing this
    /// cinematic is Dominion-only; see <see cref="DeparturesTerminalEntityScript"/> which only queues it for
    /// Dominion players. No dedicated actor/camera group exists for this scene in the dumped data (it plays
    /// as a black screen with voice-over in the real client), so the terminal prop itself is reused as the
    /// camera anchor rather than inventing a new actor id.
    /// </remarks>
    public class NoviceTutorialDeparture : CinematicBase, INoviceTutorialDeparture
    {
        const uint ACTOR_DOMINION_TERMINAL = 74773; // Departures Terminal: Levian Bay

        const uint TEXT_DOMINION_CLEARED  = 585022;
        const uint TEXT_DOMINION_LEVIAN   = 585023;
        const uint TEXT_DOMINION_FAREWELL = 585025;

        private uint actorCamera;

        protected override void Setup()
        {
            Duration          = 9000;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1500, 0, 1500);
            EndTransition     = new Transition(7500, CameraAddFlags.WhiteOut, 0, 1500, 0, 1500);

            SetupActors();
            SetupCamera();

            AddText(TEXT_DOMINION_CLEARED, 1500, 3500);
            AddText(TEXT_DOMINION_LEVIAN, 3600, 6000);
            AddText(TEXT_DOMINION_FAREWELL, 6100, 8500);
        }

        private void SetupActors()
        {
            Position initialPosition = new Position(new Vector3(-3638.41f, -437.85535f, -4357.473f));

            actorCamera = ACTOR_DOMINION_TERMINAL;

            AddActor(new Actor(actorCamera, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition),
            [
                new VisualEffect(45237)
            ]);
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
