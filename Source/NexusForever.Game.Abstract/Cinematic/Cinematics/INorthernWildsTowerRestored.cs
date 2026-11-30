namespace NexusForever.Game.Abstract.Cinematic.Cinematics
{
    public interface INorthernWildsTowerRestored : ICinematicBase
    {
        /// <summary>
        /// The Spline2 camera of the shot (default 3881, the one that looks up at the Ancient Tower from the ice crystals south of it).
        /// </summary>
        uint CameraSpline { get; set; }

        /// <summary>
        /// How long the shot lasts, in milliseconds (default 4000).
        /// </summary>
        uint SceneLength { get; set; }
    }
}
