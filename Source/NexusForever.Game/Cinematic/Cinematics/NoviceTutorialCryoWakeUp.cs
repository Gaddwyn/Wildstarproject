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
    /// Real client text, contiguous with the Bridge Intro block ("GC289") this continues from: Dominion
    /// 750189-750197 ("You did quite well citizen, and it is time to bring you out of cryo." ... "This is the
    /// Departures Terminal. From here you can arrange for transport to the planet."), Exile 750201-750209.
    /// Reuses the Bridge Intro handler actor (Artemis Zin / Dorian Walker, real ids 73484/73427) for the
    /// first two lines, matching her "I'm going to accompany you along the way" from the intro cinematic.
    /// No actor/visual-effect id could be confirmed for the mysterious voice that interrupts ("Hello...
    /// you're different somehow... special...") - the real footage shows a screen tint shift with no visible
    /// character, but fabricating a specific effect id for it isn't grounded in any dumped data, so it plays
    /// as text-only over the same shot instead.
    /// </remarks>
    public class NoviceTutorialCryoWakeUp : CinematicBase, INoviceTutorialCryoWakeUp
    {
        const uint ACTOR_DOMINION_HANDLER = 73484; // Artemis Zin
        const uint ACTOR_EXILE_HANDLER    = 73427; // Dorian Walker

        const uint TEXT_DOMINION_QUITE_WELL      = 750189;
        const uint TEXT_DOMINION_RELAX           = 750190;
        const uint TEXT_DOMINION_HELLO           = 750191;
        const uint TEXT_DOMINION_DIFFERENT       = 750192;
        const uint TEXT_DOMINION_NEED_HELP       = 750193;
        const uint TEXT_DOMINION_MANY_SECRETS    = 750194;
        const uint TEXT_DOMINION_FEELING_WELL    = 750195;
        const uint TEXT_DOMINION_GLITCH          = 750196;
        const uint TEXT_DOMINION_TERMINAL        = 750197;

        const uint TEXT_EXILE_QUITE_WELL      = 750201;
        const uint TEXT_EXILE_RELAX           = 750202;
        const uint TEXT_EXILE_HELLO           = 750203;
        const uint TEXT_EXILE_DIFFERENT       = 750204;
        const uint TEXT_EXILE_NEED_HELP       = 750205;
        const uint TEXT_EXILE_MANY_SECRETS    = 750206;
        const uint TEXT_EXILE_FEELING_WELL    = 750207;
        const uint TEXT_EXILE_GLITCH          = 750208;
        const uint TEXT_EXILE_TERMINAL        = 750209;

        protected override void Setup()
        {
            Duration          = 15000;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1500, 0, 1500);
            EndTransition     = new Transition(13500, CameraAddFlags.WhiteOut, 0, 1500, 0, 1500);

            SetupActors();
            SetupCamera();

            bool dominion = Player.Faction1 == Faction.Dominion;
            if (dominion)
            {
                AddText(TEXT_DOMINION_QUITE_WELL, 1500, 4300);
                AddText(TEXT_DOMINION_RELAX, 4400, 6700);
                AddText(TEXT_DOMINION_HELLO, 6800, 7600);
                AddText(TEXT_DOMINION_DIFFERENT, 7700, 9400);
                AddText(TEXT_DOMINION_NEED_HELP, 9500, 10700);
                AddText(TEXT_DOMINION_MANY_SECRETS, 10800, 13300);
            }
            else
            {
                AddText(TEXT_EXILE_QUITE_WELL, 1500, 4300);
                AddText(TEXT_EXILE_RELAX, 4400, 6700);
                AddText(TEXT_EXILE_HELLO, 6800, 7600);
                AddText(TEXT_EXILE_DIFFERENT, 7700, 9400);
                AddText(TEXT_EXILE_NEED_HELP, 9500, 10700);
                AddText(TEXT_EXILE_MANY_SECRETS, 10800, 13300);
            }
        }

        private uint actorCamera;

        private void SetupActors()
        {
            bool dominion = Player.Faction1 == Faction.Dominion;

            // real position of the Cryo Projector prop (creature 73745)
            Position initialPosition = new Position(new Vector3(-4299.993f, -446.80008f, -4106.209f));

            uint actorHandler = dominion ? ACTOR_DOMINION_HANDLER : ACTOR_EXILE_HANDLER;
            actorCamera = actorHandler;

            AddActor(new Actor(actorHandler, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition),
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
