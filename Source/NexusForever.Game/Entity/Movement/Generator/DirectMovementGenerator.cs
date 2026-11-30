using System.Numerics;
using NexusForever.Game.Abstract.Entity.Movement.Generator;
using NexusForever.Game.Abstract.Map;
using NexusForever.Shared;

namespace NexusForever.Game.Entity.Movement.Generator
{
    public class DirectMovementGenerator : IDirectMovementGenerator
    {
        /// <summary>
        /// Distance between two nodes of the path. The client moves in a straight line from a node to the next one, so the creature is under the terrain where it bulges between two
        /// nodes and over it where it dips: measured on the terrain of the Eastern continent (monsters that chase a player down slopes), 2 units gave up to 0.5 under the ground and
        /// 0.6 over it, 1 unit gives 0.2.
        /// </summary>
        private const float StepSize = 1f;

        /// <summary>
        /// Largest height change between two nodes that is still terrain that is walked on (<see cref="TerrainSnap.MaxStep"/> is for nodes 2 units apart).
        /// </summary>
        private const float MaxStep = TerrainSnap.MaxStep * StepSize / 2f;

        /// <summary>
        /// A creature that is this close to the terrain, over or under it, is on it: its path starts on the terrain and does not carry the difference.
        /// </summary>
        private const float OnTerrainDistance = 0.75f;

        /// <summary>
        /// A node closer than this to the last one of the path is not added: two nodes on the same point make a spline of a length of 0, that has no position.
        /// </summary>
        private const float MinNodeDistance = 0.05f;

        public Vector3 Begin { get; set; }
        public Vector3 Final { get; set; }
        public IBaseMap Map { get; set; }
        public bool StopAtLedge { get; set; }
        public bool DestinationOnTerrain { get; set; }

        public List<Vector3> CalculatePath()
        {
            Vector3 begin = Begin;

            // where the creature stands on the terrain the path starts on it (the point it is at on the path it follows is in the straight line between two nodes, a little under
            // or over the terrain). Over or under it by more (a prop, a ramp, a creature that is above the ground) the difference goes away evenly along the path, instead of the
            // creature going down or up through what it stands on at the first node.
            float? beginGround = Map?.GetTerrainHeight(begin.X, begin.Z);
            bool standsOnTerrain = false;
            float offset = 0f;
            float reference = begin.Y;
            if (beginGround.HasValue)
            {
                float over = begin.Y - beginGround.Value;
                if (MathF.Abs(over) <= OnTerrainDistance)
                {
                    begin.Y = beginGround.Value;
                    standsOnTerrain = true;
                    reference = begin.Y;
                }
                else if (MathF.Abs(over) <= TerrainSnap.MaxStep)
                {
                    offset = over;
                    standsOnTerrain = true;
                    reference = beginGround.Value;
                }
            }

            var points = new List<Vector3> { begin };

            // the steps are along the ground: the horizontal distance, a creature that chases something far above or below it does not run past it
            float horizontal = Vector2.Distance(new Vector2(begin.X, begin.Z), new Vector2(Final.X, Final.Z));
            int steps = (int)MathF.Floor(horizontal / StepSize);

            float angle = MathF.Atan2(Final.Z - begin.Z, Final.X - begin.X);
            for (int i = 0; i < steps; i++)
            {
                Vector3 last = points[points.Count - 1];
                Vector3 next = last.GetPoint2D(angle, StepSize);

                // how far along the path it is, where the terrain cannot be used the height goes from the start to the end of the path
                float progress = (i + 1) * StepSize / horizontal;
                float fallback = begin.Y + (Final.Y - begin.Y) * progress;

                if (!TryGetHeight(next, progress, offset, standsOnTerrain, fallback, ref reference, out float height))
                    return points;

                next.Y = height;
                points.Add(next);
            }

            Vector3 final = Final;
            if (!TryGetHeight(final, 1f, offset, standsOnTerrain, Final.Y, ref reference, out float finalHeight))
                return points;

            final.Y = finalHeight;

            // the last step can end on the destination
            Vector3 lastNode = points[points.Count - 1];
            if (points.Count > 1 && Vector2.Distance(new Vector2(lastNode.X, lastNode.Z), new Vector2(final.X, final.Z)) < MinNodeDistance)
                points[points.Count - 1] = final;
            else
                points.Add(final);

            return points;
        }

        /// <summary>
        /// Resolve the height of a node of the path. Returns false if the path stops before it, at the edge of a ledge.
        /// </summary>
        private bool TryGetHeight(Vector3 node, float progress, float offset, bool standsOnTerrain, float fallback, ref float reference, out float height)
        {
            float? terrain = Map?.GetTerrainHeight(node.X, node.Z);
            if (terrain.HasValue && MathF.Abs(terrain.Value - reference) <= MaxStep)
            {
                reference = terrain.Value;
                height    = terrain.Value + offset * (1f - progress);
                return true;
            }

            // a creature on the ground does not cross a drop in the air (found with the user: monsters that chased a player who jumped from a ledge flew over the drop, or went into
            // the rock of a cliff the player was on). Over the terrain that is higher (a hill, the entrance of a tunnel under it) the old line between the ends is kept, unless the
            // destination is on the terrain too: the wall is then a cliff.
            if (StopAtLedge && standsOnTerrain && terrain.HasValue
                && (terrain.Value < reference - MaxStep || (DestinationOnTerrain && terrain.Value > reference + MaxStep)))
            {
                height = fallback;
                return false;
            }

            reference = fallback;
            height    = fallback;
            return true;
        }
    }
}
