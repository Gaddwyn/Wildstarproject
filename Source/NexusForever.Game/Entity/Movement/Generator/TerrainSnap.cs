using NexusForever.Game.Abstract.Map;

namespace NexusForever.Game.Entity.Movement.Generator
{
    /// <summary>
    /// Resolves the height of a waypoint from the terrain height map without lifting creatures into the air.
    /// </summary>
    /// <remarks>
    /// The terrain height map is 2D and only describes the surface. A creature underground (the Blighted Glen and its tunnels, the
    /// Arboretum) can have a "terrain height" over 100 units above it - snapping to it made wandering Barkblight creatures float high
    /// above the ground, out of reach of every attack. The terrain is only followed while it stays close to the previous waypoint.
    /// </remarks>
    internal static class TerrainSnap
    {
        /// <summary>
        /// Largest height change between two consecutive waypoints (2 units apart) that is still considered walkable terrain.
        /// </summary>
        public const float MaxStep = 4f;

        public static float Height(IBaseMap map, float x, float z, float referenceY)
        {
            return Height(map, x, z, referenceY, referenceY);
        }

        /// <summary>
        /// Same, the height is the one of the terrain when it is close to <paramref name="previousY"/> (the previous waypoint) and <paramref name="fallbackY"/> where the map has no
        /// terrain or the terrain is not where a creature walks (underground, a cliff): a path that is a straight line between its ends then follows the slope instead of
        /// staying at the height of its start.
        /// </summary>
        public static float Height(IBaseMap map, float x, float z, float previousY, float fallbackY)
        {
            float? terrainHeight = map?.GetTerrainHeight(x, z);
            if (!terrainHeight.HasValue)
                return fallbackY;

            return MathF.Abs(terrainHeight.Value - previousY) <= MaxStep ? terrainHeight.Value : fallbackY;
        }
    }
}
