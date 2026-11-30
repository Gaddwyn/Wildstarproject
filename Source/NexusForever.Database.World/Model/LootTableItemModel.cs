namespace NexusForever.Database.World.Model
{
    public class LootTableItemModel
    {
        public uint LootTableId { get; set; }
        public uint Index { get; set; }

        /// <summary>
        /// <see cref="NexusForever.Game.Static.Loot.LootItemType"/> stored as its underlying value.
        /// </summary>
        public byte Type { get; set; }

        /// <summary>
        /// Item2Id, CurrencyType or other identifier depending on <see cref="Type"/>.
        /// </summary>
        public uint ItemId { get; set; }

        public uint MinAmount { get; set; }
        public uint MaxAmount { get; set; }

        /// <summary>
        /// Chance for this entry to drop, from 0 (never) to 1 (always).
        /// </summary>
        public float DropChance { get; set; }

        public LootTableModel LootTable { get; set; }
    }
}
