using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game;

namespace NexusForever.Script.Main.PlayerPath
{
    /// <summary>
    /// The red arrows ("Path Indicator", creature 20009) that <see cref="ExplorerTrailblazingEntityScript"/> shows to the Explorer that took a flag: only
    /// that player sees them, and they go away after <see cref="Lifetime"/>.
    /// </summary>
    /// <remarks>
    /// TODO: the lifetime is a guess, not compared to retail. Any other "Path Indicator" of the world, that nothing showed to a player, is left alone.
    /// </remarks>
    [ScriptFilterCreatureId(20009)]
    public class TrailblazingArrowEntityScript : IWorldEntityScript, ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        private static readonly TimeSpan Lifetime = TimeSpan.FromSeconds(10d);

        // the arrows that were shown to a player and who it is
        private static readonly Dictionary<IWorldEntity, uint> Owners = [];

        /// <summary>
        /// Show the supplied arrow to the supplied player only.
        /// </summary>
        public static void Show(IWorldEntity arrow, IPlayer player)
        {
            Owners[arrow] = player.Guid;
        }

        private readonly UpdateTimer lifetimeTimer = new(Lifetime);

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            return !Owners.TryGetValue(entity, out uint ownerGuid) || player.Guid == ownerGuid;
        }

        public void Update(double lastTick)
        {
            if (!Owners.ContainsKey(entity))
                return;

            lifetimeTimer.Update(lastTick);
            if (!lifetimeTimer.HasElapsed)
                return;

            Owners.Remove(entity);
            entity.RemoveFromMap();
        }
    }
}
