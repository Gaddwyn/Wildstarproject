namespace NexusForever.Game.Abstract.Entity
{
    public interface IHarvestUnitEntity : IWorldEntity
    {
        /// <summary>
        /// TradeskillHarvestingInfoId from this node's Creature2Entry - governs the tradeskill tier required to
        /// gather it. Null if this node has no gate (shouldn't normally happen for a real harvest node, but the
        /// data is author-controlled so it's not guaranteed).
        /// </summary>
        uint? TradeskillHarvestingInfoId { get; }

        /// <summary>
        /// Roll and grant this node's loot directly to <paramref name="player"/> - unlike combat loot there's
        /// no shared pool, corpse window, or group distribution, the gathering player gets their own roll
        /// immediately. Returns false when nothing was granted because the inventory of the player has no room left: the node is not used up.
        /// </summary>
        bool HarvestGrant(IPlayer player);
    }
}
