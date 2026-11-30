using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity.Movement.Command.Mode;
using NexusForever.Game.Static.Entity.Movement.Spline;

namespace NexusForever.Script.Template.Event
{
    /// <summary>
    /// Walks the owning creature to a random point within range of its leash position, at the same height as
    /// the leash position (the destination is not looked up in the terrain: most content maps have no terrain
    /// height data loaded, and a lookup that fails would give a destination far below/above the real ground).
    /// The path itself follows the terrain where the map has some, and rises or falls evenly to the destination
    /// where it has not (<see cref="IMovementManager.LaunchPathTo"/>).
    /// </summary>
    public class EntityWanderEvent : IEntityWanderEvent
    {
        private ICreatureEntity owner;
        private float range;
        private float speed;

        public void Initialise(ICreatureEntity owner, float range, float speed)
        {
            this.owner = owner;
            this.range = range;
            this.speed = speed;
        }

        public void Invoke()
        {
            double angle = Random.Shared.NextDouble() * Math.PI * 2d;
            float distance = (float)Random.Shared.NextDouble() * range;

            Vector3 leash = owner.LeashPosition;
            var destination = new Vector3(
                leash.X + (float)Math.Cos(angle) * distance,
                leash.Y,
                leash.Z + (float)Math.Sin(angle) * distance);

            owner.MovementManager.SetMode(ModeType.Walk);
            owner.MovementManager.LaunchPathTo(destination, speed);
        }
    }
}
