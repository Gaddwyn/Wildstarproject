using NexusForever.Game.Static.Loot;

namespace NexusForever.Game.Abstract.Loot
{
    /// <summary>
    /// A single rolled loot entry sitting on a lootable corpse, ready to be granted to a looter.
    /// </summary>
    public interface ILootDrop
    {
        LootItemType Type { get; }

        /// <summary>
        /// Item2Id, CurrencyType or other identifier depending on <see cref="Type"/>.
        /// </summary>
        uint ItemId { get; }

        uint Amount { get; }
    }
}
