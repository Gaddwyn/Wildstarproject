namespace NexusForever.Game.Abstract.Cinematic.Cinematics
{
    public enum ElderootBurnsMode
    {
        /// <summary>
        /// The cinematic.
        /// </summary>
        Cinematic = 0,

        /// <summary>
        /// Timing test of the blimp: its sounds and animation seen from a single wide camera, with a seconds counter in place of the subtitles.
        /// </summary>
        Timing = 1,

        /// <summary>
        /// Length test of the voice clips: each one is played alone, a long time after the previous one, with a seconds counter.
        /// </summary>
        Voices = 2
    }

    [Flags]
    public enum ElderootBurnsParts
    {
        None = 0,

        /// <summary>
        /// The effects bed (Play_gc037_elderoot_burns_SoundFX).
        /// </summary>
        Bed = 1,

        /// <summary>
        /// The blimp actor.
        /// </summary>
        Blimp = 2,

        /// <summary>
        /// The effect that mutes the game audio during cinematics.
        /// </summary>
        Mute = 4,

        /// <summary>
        /// The actor bound to the tree's prop that plays Elderoot's reactions.
        /// </summary>
        Tree = 8
    }

    public interface IElderootBurns : ICinematicBase
    {
        /// <summary>
        /// Send Elderoot's voice clips from the server (default), instead of leaving them to the blimp's animation.
        /// </summary>
        bool ExplicitVoices { get; set; }

        /// <summary>
        /// What to play: the cinematic or one of the tests used to measure the timings it needs. The tests use a single wide camera that holds on
        /// its last frame and a seconds counter (0 to 9, repeating) in place of the subtitles.
        /// </summary>
        ElderootBurnsMode Mode { get; set; }

        /// <summary>
        /// Parts of the cinematic that are left out, to find which one causes a problem (default none).
        /// </summary>
        ElderootBurnsParts Excluded { get; set; }

        /// <summary>
        /// Milliseconds after the start of the cinematic at which the blimp appears and starts its animation.
        /// </summary>
        uint BlimpDelay { get; set; }

        /// <summary>
        /// Numbers N of the model animation "Cinematic_Misc_N" to play on the blimp, one blimp per number (default 1 to 1). The sequence that the
        /// blimp model really has is not in the client tables, so this is used to find it by trying several at once.
        /// </summary>
        uint BlimpSequenceFrom { get; set; }

        /// <summary>
        /// Rotation of the blimp around the vertical axis, in radians (default 180 degrees). The animation of the blimp is relative to the blimp
        /// actor, so this is the side of the scene that the blimp flies in on.
        /// </summary>
        float BlimpAngle { get; set; }

        /// <inheritdoc cref="BlimpSequenceFrom"/>
        uint BlimpSequenceTo { get; set; }

        /// <summary>
        /// Spline2 camera used for the shot where Elderoot looks at the sky (12.3s to 15.1s). The camera of the client data for it (12368) sits 4 units
        /// under the floor of the platform, which hides the sky, so other cameras of the same scene can be tried.
        /// </summary>
        uint SkyShotSpline { get; set; }

        /// <summary>
        /// The sky shot is filmed from a fixed place instead of the Spline2 camera 12368 (unless <see cref="SkyShotSpline"/> is another one): where
        /// that camera is, raised by this many units (it is 4 units under the floor of the platform, the retail camera is at its level), looking the
        /// same way.
        /// </summary>
        float SkyShotRaise { get; set; }

        /// <summary>
        /// Units that the fixed sky camera is moved back, away from where it looks (horizontally).
        /// </summary>
        float SkyShotBack { get; set; }

        /// <summary>
        /// Degrees added to the yaw of the fixed sky camera, to find the convention of the client's camera rotation message if it is not the one of the
        /// entities.
        /// </summary>
        float SkyShotYawOffset { get; set; }

        /// <summary>
        /// Degrees added to the pitch of the fixed sky camera (positive looks further up).
        /// </summary>
        float SkyShotPitchOffset { get; set; }

        /// <summary>
        /// How the fixed sky camera is pointed: 0 at a point in front of it (default, the position message flagged as the target), 1 with the rotation
        /// message (yaw and pitch).
        /// </summary>
        uint SkyShotMode { get; set; }

        /// <summary>
        /// Milliseconds after the start of the cinematic at which the effects bed (Play_gc037_elderoot_burns_SoundFX) starts, its attack sound being
        /// 10.5s into it (default 4000, so at 14.5s, the first missile impact).
        /// </summary>
        uint BedDelay { get; set; }

        /// <summary>
        /// Milliseconds after the start at which Elderoot's roar (voice clip 03) and its subtitle start (default 14600, right after "What? Wait!").
        /// </summary>
        uint RoarDelay { get; set; }

        /// <summary>
        /// Milliseconds after the start at which the Chua's laughter (Play_gc037_Elderoot_Chua_Laughter, the only other sound event named after the
        /// cinematic) is played, null for never (default 24000).
        /// </summary>
        uint? LaughDelay { get; set; }
    }
}
