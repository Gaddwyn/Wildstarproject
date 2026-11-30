using System.Numerics;
using NexusForever.Game.Abstract.Map;

namespace NexusForever.Game.Entity.Movement.Generator
{
    /// <summary>
    /// Resolves the height at which a creature that chases (or follows) a unit ends its path.
    /// </summary>
    /// <remarks>
    /// The destination used to be the target's own height. A target that jumps, falls or is knocked up is not standing where it is, so a creature that
    /// started to chase it at that moment walked up into the air, and stayed there once the target had landed (a new chase only starts when the target is
    /// far enough, measured in 3D, from a creature that is now in the air as well): mobs levitated during a fight. The height now follows the target only
    /// as fast as ground can rise, and not at all while the target is in the air.
    /// </remarks>
    internal static class ChaseGround
    {
        /// <summary>
        /// Largest slope, in height per unit of horizontal distance, that a creature climbs or descends on its way to the target (about 37 degrees).
        /// </summary>
        private const float MaxSlope = 0.75f;

        /// <summary>
        /// Height change that is always allowed, however short the path is (steps, stairs, small bumps).
        /// </summary>
        private const float MinStep = 1f;

        /// <summary>
        /// How far from the walkable slope the terrain can be and still be the ground of a creature (it may be a little above or below the ground already, after a step or a jump).
        /// </summary>
        private const float TerrainTolerance = 4f;

        /// <summary>
        /// How far over or under the terrain something is still standing on it (the ground of a player on a slope is a little under or over the height map).
        /// </summary>
        private const float OnTerrainDistance = 1.5f;

        /// <summary>
        /// How far, horizontally, from the destination a place where the target stood on the ground is still taken for the ground of the destination.
        /// </summary>
        public const float GroundSampleRadius = 3f;

        /// <summary>
        /// How far over or under the height of the creature a place where the target stood (<see cref="GroundTrail"/>) can be, on top of the slope that the creature can walk.
        /// </summary>
        private const float GroundSampleTolerance = 1f;

        /// <summary>
        /// Return whether something at the supplied position stands on the terrain of the map (and is not in a tunnel under it, on a prop above it or in the air).
        /// </summary>
        public static bool OnTerrain(IBaseMap map, Vector3 position)
        {
            float? terrain = map?.GetTerrainHeight(position.X, position.Z);
            return terrain.HasValue && MathF.Abs(terrain.Value - position.Y) <= OnTerrainDistance;
        }

        /// <param name="map">Map of the creature, used for the terrain height when it has one.</param>
        /// <param name="start">Where the creature is.</param>
        /// <param name="destination">Where the creature goes, its height is the one that is resolved.</param>
        /// <param name="targetHeight">Height of the target.</param>
        /// <param name="targetInAir">Whether the target jumps, double jumps or falls: its height is then not the one of the ground.</param>
        /// <param name="targetOnTerrain">Whether the target stands on the terrain (see <see cref="OnTerrain"/>): the destination, a few units from it, is on the terrain too.</param>
        /// <param name="groundSample">Height of the ground where the target stood, within <see cref="GroundSampleRadius"/> of the destination, if it did.</param>
        public static float Height(IBaseMap map, Vector3 start, Vector3 destination, float targetHeight, bool targetInAir, bool targetOnTerrain = false, float? groundSample = null)
        {
            // a target on the terrain is on the surface, so is its destination: whatever the height difference with the creature is (a cliff, a ledge) the path then goes to the
            // surface and stops where it cannot be walked
            if (targetOnTerrain)
            {
                float? surface = map?.GetTerrainHeight(destination.X, destination.Z);
                if (surface.HasValue && MathF.Abs(surface.Value - targetHeight) <= TerrainSnap.MaxStep)
                    return surface.Value;
            }

            float horizontal = Vector2.Distance(new Vector2(start.X, start.Z), new Vector2(destination.X, destination.Z));
            float reach = MathF.Max(MinStep, horizontal * MaxSlope);

            // the ground that the target walked on to get there is the ground of the destination, wherever the terrain says the surface is (a cave, a tunnel or a prop has
            // its floor under it, or its ceiling over it) as long as it is a slope that can be walked from where the creature is
            if (groundSample.HasValue && MathF.Abs(groundSample.Value - start.Y) <= reach + GroundSampleTolerance)
                return groundSample.Value;

            // the ground first (found with the user: a monster that chased a player over a slope flew a few metres above it): where the map has terrain, a creature on the ground is
            // on it, whatever the target does (a player that runs down a slope is "falling" for the server, and the creature then stayed at the height where it was, in the air) as
            // long as the terrain is a slope that can be walked from where the creature is, which keeps it out of the terrain of the levels above or under it (the tunnels)
            float? terrain = map?.GetTerrainHeight(destination.X, destination.Z);
            if (terrain.HasValue && MathF.Abs(terrain.Value - start.Y) <= reach + TerrainTolerance)
                return terrain.Value;

            float wanted = targetInAir ? start.Y : targetHeight;

            float height = start.Y + Math.Clamp(wanted - start.Y, -reach, reach);

            // when the map has terrain data (most content maps have not), the ground is where the terrain is
            return TerrainSnap.Height(map, destination.X, destination.Z, height);
        }
    }
}
