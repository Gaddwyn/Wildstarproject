using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Static.Entity.Movement.Spline;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// The "Firestorm Attack Ship" (36051) that flies over the Everstar Grove once Elderoot is dead: each ship follows a long closed route through the sky of
    /// the whole zone, not just over the Elderoot Refuge.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Who sees them is decided per player (<see cref="RefugeAftermathVisibilityEntityScript"/>): only the players that did quest 8784 and watched the
    /// cinematic of Elderoot's death. The ships fly for everybody, the others are just never sent them.
    /// </para>
    /// <para>
    /// A dedicated script also keeps the generic combat AI off it: a Dominion ship (faction 170) would otherwise try to aggro the players it flies over.
    /// </para>
    /// <para>
    /// The routes are a guess (retail has ships "in combat", they fight each other, which is not reproduced): closed loops of 1800 to 2900 units at the height
    /// of the spawn point, 90 units or more away from the Elderoot tree (-338.65, -3263.05) whose crown reaches 150 units over the ground. The route
    /// that a ship takes is the one that starts at its spawn point (see the end of EverstarGrove.sql).
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(36051)]
    public class ElderootRefugeAttackShipEntityScript : INonPlayerScript, IOwnedScript<ICreatureEntity>
    {
        private const float Speed = 16f;

        // a route is picked when its first point is this close to the spawn point (horizontally)
        private const float RouteStartRange = 30f;

        // the height changes by this much from one point of the route to the next, so the ships do not fly on a flat line
        private const float HeightVariation = 6f;

        // fallback when no route starts at the spawn point: a circle through it
        private const float FallbackRadius = 35f;
        private const int FallbackNodes    = 8;

        // x, z of the points of each route
        private static readonly Vector2[][] Routes =
        [
            // north west of the zone
            [new(-470f, -3345f), new(-620f, -3200f), new(-700f, -2900f), new(-640f, -2500f), new(-450f, -2330f), new(-300f, -2500f), new(-380f, -2850f), new(-520f, -3100f)],
            // south and south west
            [new(-575f, -3262f), new(-680f, -3450f), new(-600f, -3700f), new(-380f, -3780f), new(-150f, -3680f), new(-60f, -3480f), new(-250f, -3430f), new(-420f, -3400f)],
            // east, as far as the forward camp
            [new(-430f, -3252f), new(-400f, -3050f), new(-200f, -2950f), new(100f, -2900f), new(400f, -3000f), new(650f, -3150f), new(600f, -3450f), new(350f, -3550f), new(50f, -3500f), new(-200f, -3480f), new(-400f, -3420f)]
        ];

        private ICreatureEntity entity;

        public void OnLoad(ICreatureEntity owner)
        {
            entity = owner;
        }

        /// <summary>
        /// Invoked when <see cref="IGridEntity"/> is added to <see cref="IBaseMap"/>.
        /// </summary>
        public void OnAddToMap(IBaseMap map)
        {
            Vector3 start = entity.Position;
            var spawn = new Vector2(start.X, start.Z);

            Vector2[] route = Routes
                .Where(r => Vector2.Distance(r[0], spawn) <= RouteStartRange)
                .OrderBy(r => Vector2.Distance(r[0], spawn))
                .FirstOrDefault();

            var nodes = new List<Vector3>();
            if (route != null)
            {
                // the first point is the spawn point itself, so the ship does not jump when the spline starts
                for (int i = 0; i < route.Length; i++)
                {
                    Vector2 point = i == 0 ? spawn : route[i];
                    nodes.Add(new Vector3(point.X, start.Y + (i % 2 == 0 ? 0f : HeightVariation), point.Y));
                }
            }
            else
            {
                // a circle through the spawn point
                Vector3 centre = start - new Vector3(FallbackRadius, 0f, 0f);
                for (int i = 0; i < FallbackNodes; i++)
                {
                    float angle = MathF.PI * 2f * i / FallbackNodes;
                    nodes.Add(new Vector3(
                        centre.X + MathF.Cos(angle) * FallbackRadius,
                        start.Y + (i % 2 == 0 ? 0f : HeightVariation),
                        centre.Z + MathF.Sin(angle) * FallbackRadius));
                }
            }

            entity.MovementManager.LaunchSpline(nodes, SplineType.CatmullRom, SplineMode.Cyclic, Speed);
        }
    }
}
