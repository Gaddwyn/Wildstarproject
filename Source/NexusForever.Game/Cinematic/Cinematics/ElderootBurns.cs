using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Cinematic;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Entity;
using NexusForever.Network.World.Message.Model.Cinematic;

namespace NexusForever.Game.Cinematic.Cinematics
{
    /// <summary>
    /// "GC037 - Elderoot Burns": Elderoot starts to share the Eldan's secrets, then Dominion aircraft appear and destroy him.
    /// Played when the player listens to Elderoot for quest 8784 "Everything You Ever Wanted to Know".
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is a reconstruction, not a replay of a retail capture. What comes straight from the client data:
    /// </para>
    /// <list type="bullet">
    /// <item>Cinematic 37 and the subtitle texts 578492-578496 (the 5 chunks of Elderoot's lines, same text block as GC035's 578488-578491).</item>
    /// <item>The structure of the scene. The models in Art\Cinematics\Zones\Everstar_Grove\ElderootAwakened (the blimp rig, the camera rig, the Elderoot
    /// export) all carry the same sequence table, which cuts one 64.8 second timeline in pieces: "Cinematic_Misc_19" is 1.6s-21.6s (GC036, Elderoot
    /// Awakens) and "Cinematic_Misc_20" is 27.6s-64.8s, 37.2 seconds, which is this cinematic. Misc_20 is itself cut in eight sequences, Misc_03
    /// to Misc_10, one per shot (6.07s, 6.17s, 2.73s, 2.97s, 1.53s, 3.73s, 6.93s, 6.83s), and their lengths match the Spline2 cameras 12367-12373
    /// (one more shot, the second one, has no spline of that block). So the blimp rig plays Misc_20 once from the start of the cinematic and the
    /// cameras cut on the boundaries of its sequences.</item>
    /// <item>The cameras: Spline2 12367-12373 are the world 990 cameras that start at the cinematic origin (-338.65, -909.63, -3263.05). The length of a
    /// spline is its last FrameTime (GC035 confirms it: camera 10822 lasts 4.067s and the next camera starts at 4.133s), and where a shot looks can be
    /// computed from its nodes (the camera looks down its -Z axis, verified on GC035's cameras): 12367 the holographic head, 12368 the foot of the
    /// trunk, 12369 the blimp from above, 12370 the head, 12371 the sky above the origin (the blimp), 12372 the head at crown level, 12373 the crown.</item>
    /// <item>The sounds, as VisualEffects of type 7: the 4 voice clips (Play_Cinematic_GC037_Elderoot_01 to 04, clip 01 being the two first
    /// subtitles in a row as GC035's single pilot clip covers its 4 subtitles) and the effects bed (Play_gc037_elderoot_burns_SoundFX).</item>
    /// <item>The blimp actor, creature 41217 "GC037 - Elderoot Burns - Blimp" (model Cine_EverstarGrove_ElderrootAwakened_EXPORT_blimp_att.m3), the
    /// only actor of the cinematic in the creature table; Elderoot himself is the tree of the world.</item>
    /// </list>
    /// <para>
    /// What was measured in game: the first reply lasts 10.5s, the blimp appears and fires, and from a retail video (cinematic started at video time 3568s)
    /// the pink impact on the trunk is at about 20s, with the blimp close to the camera at 14-17s. What is guessed: the second shot (the first shot is
    /// held), when the roar and the last words start (they follow the shots), the rotation of the blimp, and the music
    /// (Play_gc037_Elderroot_Burns_Music has no visual effect, so it is not sent here).
    /// </para>
    /// </remarks>
    public class ElderootBurns : CinematicBase, IElderootBurns
    {
        private const uint ActorBlimp = 41217;

        /// <summary>
        /// The Elderoot tree is a prop of the map (id 1616496, model Cine_EverstarGrove_ElderrootAwakened_EXPORT_elderoot.m3) that is animated by an entity
        /// bound to it (see ElderootPropEntityScript). Its model has the same sequences as the rigs: AP_State1_State2, the transition from the awake to
        /// the dead tree, is the cinematic Misc_20. The creature is the one of those entities.
        /// </summary>
        private const uint CreatureTreeMarker = 51063;
        private const ulong TreeActivePropId  = 1616496ul;

        // when the player's character is shown again, a moment after the hide-all unit 0 message that starts every cinematic
        private const uint PlayerShownAt = 50u;

        private const uint VisualEffectMuteGameAudio = 21853;
        private const uint VisualEffectBurnsSoundFx  = 27194;
        private const uint VisualEffectVoice01       = 30586;
        private const uint VisualEffectVoice02       = 40945;
        private const uint VisualEffectVoice03       = 40946;
        private const uint VisualEffectVoice04       = 40947;
        private const uint VisualEffectChuaLaughter  = 36776;

        /// <summary>
        /// Index of "Cinematic_Misc_20", the sequence that covers the whole cinematic, in <see cref="MiscSequenceEffects"/>.
        /// </summary>
        private const uint WholeSequence = 20u;

        // camera shots and when they start (ms): the boundaries of the sequences Misc_03 to Misc_10 of the rigs, relative to the start of Misc_03 at 27.6s
        private static readonly (uint Spline, uint Start)[] Shots =
        [
            (12358, 0),     // Elderoot's face from the platform while he says "Ah! My pain is relieved" (4s; the user remembers it from retail, the spline is the one of the GC036 block)
            (12367, 4000),  // Misc_03 6.067s: the side of his head, he starts to talk (the shot after it, Misc_04 6.1s-12.3s, is not a spline: this one is held)
            (12368, 12300), // Misc_05 2.733s: the foot of the trunk, the camera tilts up: he sees the blimp, "What? Wait!"
            (12369, 15067), // Misc_06 2.966s: high above the grove, next to the blimp, its turret fires
            (12370, 18067), // Misc_07 1.533s: his face
            (12371, 19633), // Misc_08 3.734s: up at the blimp above the origin, the missiles hit the trunk
            (12372, 23400), // Misc_09 6.933s: his face at crown level (the spline is 4.467s, the camera then stays on its last position): the roar
            (12373, 30367)  // Misc_10 6.833s: the crown, burning, pulling back: his last words
        ];

        private const uint SkyLookShot      = 2u;
        private const uint LastWordsShot    = 7u;

        // end of the last sequence, Misc_10, at 64.8s - 27.6s
        private const uint SceneLength = 37200u;

        // the cinematic ends this long before the end of its last sequence (asked by the user: the last shot, the crown pulling back, lasts too long)
        private const uint EndTrim = 2000u;

        // Elderoot's first reply (voice clip 01) starts at 0.5s and lasts 10.5s (measured in game)
        private const uint VoiceOneStart = 500u;

        // the only localized texts that are exactly a digit (found by searching the text table), used as a seconds counter by the timing test
        private static readonly uint[] DigitTexts = [156726, 177059, 177058, 177057, 186451, 186452, 186459, 206844, 206845, 206846];

        public bool ExplicitVoices { get; set; } = true;
        public ElderootBurnsMode Mode { get; set; }
        public ElderootBurnsParts Excluded { get; set; }


        public uint SkyShotSpline { get; set; } = Shots[SkyLookShot].Spline;
        // chosen by the user by trying values (elderootaudio): the camera of the spline is under the platform, this one is 3 units above it and 5 back
        public float SkyShotRaise { get; set; } = 3f;
        public float SkyShotBack { get; set; } = 5f;
        public float SkyShotYawOffset { get; set; }
        public float SkyShotPitchOffset { get; set; }
        public uint SkyShotMode { get; set; }
        // the attack sound of the effects bed is 10.5s into it (measured in game) and the first missile hits the trunk ~14.5s into the cinematic (retail
        // video), so the bed starts at 4s. The roar follows "What? Wait!" and the Chua laugh at 24s: chosen by the user by trying them (elderootaudio).
        public uint BedDelay { get; set; } = 4000u;
        public uint RoarDelay { get; set; } = 14600u;
        public uint? LaughDelay { get; set; } = 24000u;

        // camera 12368 (the sky shot): where it is and which way it looks (the mean of its nodes, they only differ by noise)
        private static readonly Vector3 SkyShotPosition = new(-389.76126f, -897.1938f, -3247.5256f);
        private static readonly Vector3 SkyShotForward  = Vector3.Normalize(new Vector3(0.087f, 0.804f, -0.585f));

        public uint BlimpSequenceFrom { get; set; } = WholeSequence;
        public uint BlimpSequenceTo { get; set; } = WholeSequence;
        public float BlimpAngle { get; set; } = 3.1415929794311523f;

        /// <remarks>
        /// The rig plays its whole timeline from the start of the cinematic: the cameras and the blimp's animation are cut from the same scene.
        /// </remarks>
        public uint BlimpDelay { get; set; } = 0u;

        // the type 0 VisualEffect that plays "Cinematic_Misc_N" on its target, for N = 0 to 30 (first one of each sequence in the VisualEffect table)
        private static readonly uint[] MiscSequenceEffects =
        [
            45237, 11096, 11097, 11098, 15318, 15319, 15320, 15321, 15322, 18572, 18190,
            18573, 18574, 18575, 18576, 18577, 20013, 20014, 20015, 20016, 19480,
            45227, 45228, 45229, 45230, 45231, 45232, 45233, 45234, 45235, 45236
        ];

        // the voice length test plays the four clips this far apart, each one starting on a "0" of the counter
        private static readonly uint[] VoiceTestStarts = [500, 20500, 30500, 40500];

        protected override void Setup()
        {
            Duration          = Mode == ElderootBurnsMode.Voices ? 52000u : SceneLength + 1300u - EndTrim;
            InitialFlags      = CinematicFlags.EndImmediate | CinematicFlags.Unknown2 | CinematicFlags.NotifyServer;
            InitialCancelMode = CancelType.EndImmediate;
            CinematicId       = 37;
            StartTransition   = new Transition(0, CameraAddFlags.AddCamera, 2, 1000, 0, 1500);
            EndTransition     = new Transition(Duration - 1000, CameraAddFlags.WhiteOut, 0, 1000, 0, 1000);

            if (Mode == ElderootBurnsMode.Voices)
            {
                SetupTexts();
                SetupCamera();

                uint[] clips = [VisualEffectVoice01, VisualEffectVoice02, VisualEffectVoice03, VisualEffectVoice04];
                if (!Excluded.HasFlag(ElderootBurnsParts.Mute))
                    Keyframes.Add(new VisualEffect(VisualEffectMuteGameAudio, Player.Guid));

                if (ExplicitVoices)
                {
                    for (int i = 0; i < clips.Length; i++)
                        Keyframes.Add(new VisualEffect(clips[i], Player.Guid, delay: VoiceTestStarts[i]));
                }

                return;
            }

            // the cinematic hides every unit when it starts, the player's character included: it stands on the platform in retail
            Keyframes.Add(new UnitVisibility(PlayerShownAt, Player.Guid, hide: false));

            if (!Excluded.HasFlag(ElderootBurnsParts.Blimp))
                SetupActors();

            if (!Excluded.HasFlag(ElderootBurnsParts.Tree))
                SetupTree();

            SetupTexts();
            SetupCamera();

            if (!Excluded.HasFlag(ElderootBurnsParts.Mute))
                Keyframes.Add(new VisualEffect(VisualEffectMuteGameAudio, Player.Guid));

            if (!Excluded.HasFlag(ElderootBurnsParts.Bed))
                Keyframes.Add(new VisualEffect(VisualEffectBurnsSoundFx, Player.Guid, delay: BedDelay));

            if (LaughDelay.HasValue)
                Keyframes.Add(new VisualEffect(VisualEffectChuaLaughter, Player.Guid, delay: LaughDelay.Value));

            if (ExplicitVoices)
            {
                // "What? Wait!" as he sees the blimp, the roar and his last words on the shots that were found for them
                Keyframes.AddRange(
                [
                    new VisualEffect(VisualEffectVoice01, Player.Guid, delay: VoiceOneStart),
                    new VisualEffect(VisualEffectVoice02, Player.Guid, delay: Shots[SkyLookShot].Start + 100u),
                    new VisualEffect(VisualEffectVoice03, Player.Guid, delay: RoarDelay),
                    new VisualEffect(VisualEffectVoice04, Player.Guid, delay: Shots[LastWordsShot].Start + 100u)
                ]);
            }
        }

        private void SetupActors()
        {
            // the cameras start here, as the actor of GC035 sits on the first node of its cameras
            var origin = new Position(new Vector3(-338.65405f, -909.6348f, -3263.0547f));

            // normally one blimp that plays Misc_20; a range of sequences can be asked for to try them all, one blimp each
            uint to = Math.Min(BlimpSequenceTo, (uint)MiscSequenceEffects.Length - 1u);
            for (uint sequence = Math.Min(BlimpSequenceFrom, to); sequence <= to; sequence++)
            {
                var blimp = new Actor(ActorBlimp, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, BlimpAngle, origin, initialDelay: BlimpDelay);

                // the angle that Actor sends has no delay, so it reaches the client before a delayed actor exists and is lost: send it again
                // for the moment the actor is created
                if (BlimpDelay > 0u)
                {
                    blimp.AddPacketToSend(new ServerCinematicActorAngle
                    {
                        Delay  = BlimpDelay,
                        UnitId = blimp.UnitId,
                        Angle  = BlimpAngle
                    });
                }

                AddActor(blimp,
                [
                    new VisualEffect(MiscSequenceEffects[sequence], delay: BlimpDelay)
                ]);
            }
        }

        /// <summary>
        /// Elderoot's face reacts (looks at the sky, flinches at the missiles, burns): the tree is an actor of the cinematic bound to the map's prop, that
        /// plays the whole sequence of the cinematic.
        /// </summary>
        /// <remarks>
        /// Checked in game: playing the sequence on the world entities (Elderoot's head, the entity that animates the prop) does not move the face, and
        /// hides the blimp; the actor bound to the prop (the ActivePropId of the actor packet) does, with the rest of the cinematic.
        /// </remarks>
        private void SetupTree()
        {
            var origin = new Position(new Vector3(-338.65405f, -909.6348f, -3263.0547f));

            var tree = new Actor(CreatureTreeMarker, EntityCreateFlag.Immediate | EntityCreateFlag.HasInteractionPrereq, null, origin, activePropId: TreeActivePropId);
            AddActor(tree,
            [
                new VisualEffect(MiscSequenceEffects[WholeSequence])
            ]);
        }

        private void SetupTexts()
        {
            if (Mode != ElderootBurnsMode.Cinematic)
            {
                for (uint second = 0u; second < Duration / 1000u; second++)
                    AddText(DigitTexts[second % 10u], second * 1000u + 100u, second * 1000u + 900u);

                return;
            }

            // starts and ends must all be different, they are the keys of the text dictionary
            AddText(578492, 700, 4300);
            AddText(578493, 4400, 10900);
            AddText(578494, Shots[SkyLookShot].Start + 200u, Shots[SkyLookShot].Start + 1500u);
            AddText(578495, RoarDelay, RoarDelay + 4300u);
            AddText(578496, Shots[LastWordsShot].Start + 200u, Shots[LastWordsShot].Start + 6000u);
        }

        private void SetupCamera()
        {
            if (Mode != ElderootBurnsMode.Cinematic)
            {
                // 12373 is the widest shot: from far west it pulls back to a view that holds the foot of the trunk, the crown, the head and the
                // place above the origin where the blimp hovers, and it stays there once its spline is over
                var wide = new Camera(12373, 0, 0, 1f, useRotation: true);
                AddCamera(wide);
                wide.AddTransition(0, 0, 1500, 0, 1500);
                return;
            }

            for (int i = 0; i < Shots.Length; i++)
            {
                (uint spline, uint delay) = Shots[i];
                if (i == SkyLookShot)
                    spline = SkyShotSpline;

                Camera camera;
                if (i == SkyLookShot && SkyShotSpline == Shots[SkyLookShot].Spline)
                {
                    // yaw 0 looks towards -Z and a positive yaw turns towards -X (the convention of the entities' rotation); the client's pitch is
                    // positive DOWN, so the pitch of a camera that looks up is negative
                    float yaw   = MathF.Atan2(-SkyShotForward.X, -SkyShotForward.Z) + SkyShotYawOffset * MathF.PI / 180f;
                    float pitch = -(MathF.Asin(SkyShotForward.Y) + SkyShotPitchOffset * MathF.PI / 180f);
                    while (yaw < 0f)
                        yaw += 2f * MathF.PI;

                    camera = new Camera();
                    var back = Vector3.Normalize(new Vector3(-SkyShotForward.X, 0f, -SkyShotForward.Z));
                    Vector3 position = SkyShotPosition + back * SkyShotBack + new Vector3(0f, SkyShotRaise, 0f);

                    if (SkyShotMode == 1u)
                        camera.AddView(delay, position, yaw, pitch);
                    else
                    {
                        // the direction of the spline's camera, turned by the offsets (pitch positive up here), 100 units ahead
                        float up      = MathF.Asin(SkyShotForward.Y) + SkyShotPitchOffset * MathF.PI / 180f;
                        float heading = yaw;
                        var forward   = new Vector3(-MathF.Sin(heading) * MathF.Cos(up), MathF.Sin(up), -MathF.Cos(heading) * MathF.Cos(up));
                        camera.AddLookAt(delay, position, position + forward * 100f);
                    }
                }
                else
                    camera = new Camera(spline, 0, delay, 1f, useRotation: true);

                AddCamera(camera);

                // the first shot fades in with the start transition, the short ones need a shorter cut. The camera stays on the last
                // position of a spline when it is over (GC035's second camera does for 6 seconds), which holds the first shot on his face.
                uint length = i + 1 < Shots.Length ? Shots[i + 1].Start - delay : SceneLength - delay;
                ushort cut = (ushort)(delay == 0u ? 1500u : length < 2000u ? 250u : 500u);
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
