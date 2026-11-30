using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;

namespace NexusForever.Script.Main.Portal
{
    /// <summary>
    /// Base for a prop (typically an <see cref="EntityType.InstancePortal"/> creature) that teleports the
    /// activating player to a fixed destination. WorldEntity.OnActivate/OnActivateCast already dispatch to
    /// any attached IWorldEntityScript generically - this class exists because nothing in the engine ever
    /// gave InstancePortal props their own teleport behaviour, so every such prop in the game was inert
    /// (visible, but doing nothing when interacted with).
    /// </summary>
    /// <remarks>
    /// There's no GameTable or WorldDatabase field linking a portal creature to its destination world/position
    /// - real client data for that mapping wasn't available, so each concrete portal needs its own small
    /// subclass supplying the destination explicitly, attached by name via `entity_script` like any other
    /// scripted prop.
    /// </remarks>
    public abstract class TeleportPortalEntityScript : IWorldEntityScript, IOwnedScript<IWorldEntity>
    {
        protected abstract ushort DestinationWorldId { get; }
        protected abstract float DestinationX { get; }
        protected abstract float DestinationY { get; }
        protected abstract float DestinationZ { get; }

        public void OnActivate(IPlayer activator)
        {
            Teleport(activator);
        }

        public void OnActivateCast(IPlayer activator)
        {
            Teleport(activator);
        }

        private void Teleport(IPlayer activator)
        {
            activator.TeleportTo(DestinationWorldId, DestinationX, DestinationY, DestinationZ);
        }
    }
}
