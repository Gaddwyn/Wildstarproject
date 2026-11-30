namespace NexusForever.Game.Abstract.Cinematic.Cinematics
{
    public interface INorthernWildsShuttlesDeparture : ICinematicBase
    {
        /// <summary>
        /// Milliseconds after the start at which the first Dominion shuttle lifts off (default 9800: its flight, Spline2 4050, stays on the pad for its first 2.8 seconds, so it starts at 7.0).
        /// </summary>
        uint FirstShuttleDelay { get; set; }

        /// <summary>
        /// Milliseconds after the start at which the second Dominion shuttle lifts off (default 11600: its flight, Spline2 4086, stays on the pad for its first 3.8 seconds, so it starts at 7.8).
        /// </summary>
        uint SecondShuttleDelay { get; set; }

        /// <summary>
        /// What makes the shuttles leave, a sum (default 25): 1 the takeoff animation of their model, 2 the baked cameras 4050 and 4086 as flights of cinematic actors (the first test: they did not
        /// move), 4 the paths 3481 and 3482 near the pads as flights of cinematic actors (they went into the ground), 8 creatures of the world that follow 4050 and 4086 (the flights of the
        /// cinematic), 16 with 8: the rotation of the shuttles follows the nodes of the spline instead of the direction of the movement, 32 with 8: the shuttles are in the Move state while they fly
        /// (it shook them).
        /// </summary>
        uint Mode { get; set; }
    }
}
