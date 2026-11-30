using System.Numerics;

namespace NexusForever.Game.Abstract.Cinematic.Cinematics
{
    public interface IContactWithThayd : ICinematicBase
    {
        /// <summary>
        /// Where the rescue ship lands: the last node of its flight, Spline2 3123 (default (4386, -5603): x and z, 22 units along the camera's left of the third node of its flight, from where the animation of the model lands it; the height is the one of the terrain unless it is given, NaN).
        /// </summary>
        Vector3 ShipPosition { get; set; }

        /// <summary>
        /// Which way the ship faces once landed, as the angle of an entity (default 0.335, the heading of the end of its flight); it is also the way it faces when it does not follow a spline.
        /// </summary>
        float ShipAngle { get; set; }

        /// <summary>
        /// Milliseconds after the start at which the ship takes off (default 35000, from the video of the scene).
        /// </summary>
        uint TakeoffDelay { get; set; }

        /// <summary>
        /// Milliseconds after the start at which the ship is shot down (default 38200: its damage shows 3.3s after, at the "We're hit!" of the pilot; the explosion, the flash that ends the scene, is always at 53.5s).
        /// </summary>
        uint DeathDelay { get; set; }

        /// <summary>
        /// The Spline2 camera of the shot (default 3877, 52.8 seconds from the camp).
        /// </summary>
        uint CameraSpline { get; set; }

        /// <summary>
        /// Whether the actors follow the splines of the client data (the ship flies in, the evacuees and Sadie walk to it). The message that makes an actor follow a spline was never used before, so
        /// false (the ship is on the ground from the start, nobody moves) is there to tell whether it is what goes wrong. Default true.
        /// </summary>
        bool UseSplines { get; set; }

        /// <summary>
        /// The movement mode of the people that board the ship, as a number: 0 Walk (default: they are on the ground, so they are hidden when they reach the foot of the ramp), 1 Swim, 3 Free (they climb
        /// the ramp, but the Free mode showed nobody in the tenth version).
        /// </summary>
        uint BoarderMode { get; set; }

        /// <summary>
        /// Milliseconds that the flight of the ship lasts, which sets its speed along the spline (default 8500).
        /// </summary>
        uint ArrivalDuration { get; set; }
    }
}
