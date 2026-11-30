using System.Numerics;

namespace NexusForever.Game.Entity.Movement.Generator
{
    /// <summary>
    /// The places where a player that is controlled by the client stood on the ground a short while ago.
    /// </summary>
    /// <remarks>
    /// The terrain height map only describes the surface of the world. Inside a cave, a tunnel or on a prop there is no ground in it, and a creature that chased a player
    /// there ended its path at the height of the player or of the surface above it, over the real floor, and stayed there (found with the user: Skeech that levitated in the
    /// Coldburrow Cavern). A player has walked on the ground that leads to where a creature that chases it goes, so where it stood is the ground there.
    /// </remarks>
    internal sealed class GroundTrail
    {
        /// <summary>
        /// Number of places that are remembered.
        /// </summary>
        private const int Capacity = 96;

        /// <summary>
        /// Horizontal distance between two places: a place that is closer than this to the last one replaces it.
        /// </summary>
        private const float Spacing = 0.75f;

        /// <summary>
        /// A place that is this far from the last one is a teleport, what was remembered is not the ground around the player any more.
        /// </summary>
        private const float TeleportDistance = 30f;

        private readonly List<Vector3> places = [];

        /// <summary>
        /// Remember that the supplied position is on the ground.
        /// </summary>
        public void Add(Vector3 position)
        {
            if (places.Count > 0)
            {
                Vector3 last = places[^1];
                if (Vector3.Distance(last, position) > TeleportDistance)
                    places.Clear();
                else if (Vector2.Distance(new Vector2(last.X, last.Z), new Vector2(position.X, position.Z)) < Spacing)
                {
                    places[^1] = position;
                    return;
                }
            }

            places.Add(position);
            if (places.Count > Capacity)
                places.RemoveAt(0);
        }

        /// <summary>
        /// Return the height of the ground at the most recent place within the supplied horizontal distance of the supplied point, if there is one.
        /// </summary>
        public bool TryGetHeight(float x, float z, float radius, out float height)
        {
            for (int i = places.Count - 1; i >= 0; i--)
            {
                Vector3 place = places[i];
                if (Vector2.Distance(new Vector2(place.X, place.Z), new Vector2(x, z)) <= radius)
                {
                    height = place.Y;
                    return true;
                }
            }

            height = 0f;
            return false;
        }
    }
}
