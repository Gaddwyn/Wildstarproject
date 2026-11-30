using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Static.Cinematic;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <summary>
    /// The Ancient Tower (the Stratospire) of the Northern Wilds powers up. Played when the player completes quest 3486 "Empowered Tower" with the Master Control Panel (creature 11194).
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known: a video of the quests of the zone by CutenessDoom shows it, 3 to 4 seconds long, with "Press ESC to Skip", right after the reward screen of the quest ("Complete
    /// Episode: Arrival"): a shot from the ground, among ice crystals, of the dark tower that goes up in the middle of the frame, then a beam of light that rises from its top into the
    /// sky, and the game view again. The client data has the beam as the model "WeatherTower_Sky_BLU" (creature 11197 "Stratospire Visual Prop", shown only when the quest 3486 is
    /// completed: its animation state prerequisite 3283 is the quest in the state 3) and a camera that fits the shot: the Spline2 3881 (16 seconds, a fixed position at (4178, -723, -5649)
    /// that is at the ground south of the tower, looking up at it and tilting up). No other camera of the world starts there.
    /// </para>
    /// <para>
    /// TODO: not compared to retail. Nothing was sniffed: the length of the shot (<see cref="SceneLength"/>), the cut and the transitions are read from the video, and what the client draws
    /// of the tower and its beam is what the world has: the actor of the beam of the retail scene is not here (its position is not known), so the light does not come on during the shot.
    /// </para>
    /// </remarks>
    public class NorthernWildsTowerRestored : CinematicBase, INorthernWildsTowerRestored
    {
        public uint CameraSpline { get; set; } = 3881u;
        public uint SceneLength { get; set; } = 4000u;

        protected override void Setup()
        {
            Duration          = SceneLength + 1000u;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            CinematicId       = 35;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1000, 0, 1500);

            var camera = new Camera(CameraSpline, 0, 0, 1f, useRotation: true);
            AddCamera(camera);
            camera.AddTransition(0, 0, 1500, 0, 1500);
        }

        protected override void Play()
        {
            base.Play();

            foreach (IKeyframeAction keyframeAction in Keyframes)
                keyframeAction.Send(Player.Session);
        }
    }
}
