using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Static.Loot;

namespace NexusForever.Game.Loot
{
    public class LootDrop : ILootDrop
    {
        public LootItemType Type { get; }
        public uint ItemId { get; }
        public uint Amount { get; }

        public LootDrop(LootItemType type, uint itemId, uint amount)
        {
            Type   = type;
            ItemId = itemId;
            Amount = amount;
        }
    }
}
