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
    /// Real client data: actor group "GC293 - Departure Bay (Dominion)" (Artemis Zin 73516, Holo Artemis
    /// 73517, Camera 73515, Player 73519, Stage 73518, Logo 73571, Cryopod 73593, Housing Plot 73594, plus
    /// the four Dominion race extras 73520-73526), text 733626-733638 ("Greetings, citizen... the most
    /// famous planet in the entire galaxy... and once the fabled homeworld of our Eldan benefactors... The
    /// most troubling of these enigmas is why the divine Eldan are no longer here... If anyone can answer
    /// these questions, it is you.") - matches the real footage's "welcome to the Docking Bay" scene, shown
    /// right after the cryo-wakeup cinematic. The wording ("our Eldan benefactors", "the divine Eldan") is
    /// Dominion-specific framing (matches the intro cinematic's Dominion text), and no Exile equivalent text
    /// was found in the dumped data (the parallel "GC298 - Departure Bay (Exile)" actor group exists, but its
    /// dialogue couldn't be located), so this plays for Dominion players only - see
    /// <see cref="CryoProjectorEntityScript"/>. Exact per-actor blocking/camera cuts aren't available, so
    /// extras are staged statically around the player rather than individually choreographed.
    /// </remarks>
    public class NoviceTutorialDepartureWelcome : CinematicBase, INoviceTutorialDepartureWelcome
    {
        const uint ACTOR_CAMERA        = 73515;
        const uint ACTOR_ARTEMIS       = 73516;
        const uint ACTOR_HOLO_ARTEMIS  = 73517;
        const uint ACTOR_STAGE         = 73518;
        const uint ACTOR_PLAYER        = 73519;
        const uint ACTOR_CHUA          = 73520;
        const uint ACTOR_DRAKEN_MALE   = 73521;
        const uint ACTOR_DRAKEN_FEMALE = 73522;
        const uint ACTOR_HUMAN_MALE    = 73523;
        const uint ACTOR_HUMAN_FEMALE  = 73524;
        const uint ACTOR_MECHARI_MALE  = 73525;
        const uint ACTOR_MECHARI_FEMALE = 73526;
        const uint ACTOR_LOGO          = 73571;
        const uint ACTOR_CRYOPOD       = 73593;
        const uint ACTOR_HOUSING_PLOT  = 73594;

        protected override void Setup()
        {
            Duration          = 36000;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1500, 0, 1500);
            EndTransition     = new Transition(34500, CameraAddFlags.WhiteOut, 0, 1500, 0, 1500);

            SetupActors();
            SetupCamera();
            SetupTexts();
        }

        private void SetupActors()
        {
            // real position of the Dominion Departures Terminal cluster (WorldLocation2Id 52750)
            Position initialPosition = new Position(new Vector3(-3638.41f, -437.85535f, -4357.473f));

            List<uint> actors = new()
            {
                ACTOR_CAMERA, ACTOR_ARTEMIS, ACTOR_HOLO_ARTEMIS, ACTOR_STAGE, ACTOR_PLAYER,
                ACTOR_CHUA, ACTOR_DRAKEN_MALE, ACTOR_DRAKEN_FEMALE, ACTOR_HUMAN_MALE, ACTOR_HUMAN_FEMALE,
                ACTOR_MECHARI_MALE, ACTOR_MECHARI_FEMALE, ACTOR_LOGO, ACTOR_CRYOPOD, ACTOR_HOUSING_PLOT
            };

            foreach (uint actor in actors)
            {
                AddActor(new Actor(actor, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, 0f, initialPosition),
                [
                    new VisualEffect(45237)
                ]);
            }

            SetAsPlayerActor(GetActor(ACTOR_PLAYER), initialPosition, 71);
        }

        private void SetupCamera()
        {
            Camera mainCam = new Camera(GetActor(ACTOR_CAMERA), 7, 0, true, 0, 1500, 0, 1500);
            AddCamera(mainCam);
        }

        private void SetupTexts()
        {
            AddText(733626, 1500, 3000);
            AddText(733627, 3100, 4600);
            AddText(733628, 4700, 7200);
            AddText(733629, 7300, 10300);
            AddText(733630, 10400, 13400);
            AddText(733631, 13500, 15500);
            AddText(733632, 15600, 18100);
            AddText(733633, 18200, 20700);
            AddText(733634, 20800, 24300);
            AddText(733635, 24400, 26400);
            AddText(733636, 26500, 28500);
            AddText(733637, 28600, 31100);
            AddText(733638, 31200, 33700);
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
