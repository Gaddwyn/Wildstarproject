using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Entity;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <summary>
    /// "GC036 - Elderoot Awakens": the Elderoot tree wakes up. Played when the player accesses the Espernetic Interface for quest 6302 "Waking Elderoot".
    /// </summary>
    /// <remarks>
    /// <para>
    /// A reconstruction from the client data, like <see cref="ElderootBurns"/> (see its remarks for how the data was read). What is known: the model of the
    /// tree has the sequence "Cinematic_Misc_19", 1.6s to 21.6s of the master timeline, which is the transition of the prop from its asleep state to its awake
    /// one (AP_State0_State1) and is this cinematic, 20 seconds. It is cut in two sequences, "Cinematic_Misc_01" (1.6s-17.233s, 15.6s) and "Cinematic_Misc_02"
    /// (17.267s-21.6s, 4.3s), whose lengths match the Spline2 cameras 12356 (15.6s) and 12358 (4.0s): the first one starts on the platform at floor level and
    /// the second one is the shot of Elderoot's face that the next cinematic, GC037, opens with ("Ah! My pain is relieved"). The sound is the event
    /// Play_gc036_elderoot_awakened. There are no subtitles in the text table, and the music event (Play_gc036_Elderroot_Awakens_Music) has no visual effect.
    /// </para>
    /// <para>
    /// What is guessed: when the sound starts in its event, whether the camera 12357 (1s, on the position where GC037 starts) belongs here, and that the
    /// cut between the two cameras is on the boundary of the sequences.
    /// </para>
    /// </remarks>
    public class ElderootAwakens : CinematicBase, IElderootAwakens
    {
        /// <summary>
        /// The Elderoot tree is a prop of the map (id 1616496) that an entity bound to it animates; as in GC037 the tree is an actor of the cinematic bound to
        /// the prop, with the creature of the entities that animate it.
        /// </summary>
        private const uint CreatureTreeMarker = 51063;
        private const ulong TreeActivePropId  = 1616496ul;

        private const uint VisualEffectMuteGameAudio = 21853;
        private const uint VisualEffectAwakenedSound = 27299;

        /// <summary>
        /// The type 0 VisualEffect that plays "Cinematic_Misc_19".
        /// </summary>
        private const uint VisualEffectAwakeningSequence = 20016;

        // camera shots and when they start (ms), the boundaries of the sequences Misc_01 and Misc_02, relative to the start of Misc_01 at 1.6s
        private static readonly (uint Spline, uint Start)[] Shots =
        [
            (12356, 0),
            (12358, 15667)
        ];

        // the end of Misc_02, at 21.6s - 1.6s
        private const uint SceneLength = 20000u;

        // when the player's character is shown again, a moment after the hide-all unit 0 message that starts every cinematic
        private const uint PlayerShownAt = 50u;

        protected override void Setup()
        {
            Duration          = SceneLength + 1300u;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            CinematicId       = 36;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1000, 0, 1500);
            EndTransition     = new Transition(Duration - 1000, CameraAddFlags.WhiteOut, 0, 1000, 0, 1000);

            SetupTree();
            SetupCamera();

            // the cinematic hides every unit when it starts, the player's character included: it stands on the platform in retail
            Keyframes.Add(new UnitVisibility(PlayerShownAt, Player.Guid, hide: false));
            Keyframes.Add(new VisualEffect(VisualEffectMuteGameAudio, Player.Guid));
            Keyframes.Add(new VisualEffect(VisualEffectAwakenedSound, Player.Guid));
        }

        /// <summary>
        /// The tree wakes up: an actor of the cinematic bound to the map's prop plays the whole sequence.
        /// </summary>
        private void SetupTree()
        {
            var origin = new Position(new Vector3(-338.65405f, -909.6348f, -3263.0547f));

            var tree = new Actor(CreatureTreeMarker, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, null, origin, activePropId: TreeActivePropId);
            AddActor(tree,
            [
                new VisualEffect(VisualEffectAwakeningSequence)
            ]);
        }

        private void SetupCamera()
        {
            for (int i = 0; i < Shots.Length; i++)
            {
                (uint spline, uint delay) = Shots[i];

                var camera = new Camera(spline, 0, delay, 1f, useRotation: true);
                AddCamera(camera);

                // the first shot fades in with the start transition
                ushort cut = (ushort)(delay == 0u ? 1500u : 500u);
                camera.AddTransition(delay, 0, cut, 0, cut);
            }
        }

        protected override void Play()
        {
            base.Play();

            foreach (IKeyframeAction keyframeAction in Keyframes)
                keyframeAction.Send(Player.Session);
        }
    }
}
