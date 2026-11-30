namespace NexusForever.Database.Character.Model
{
    public class ItemRuneSlotModel
    {
        public ulong ItemId { get; set; }
        public uint SlotIndex { get; set; }
        public byte RuneType { get; set; }
        public uint RuneItem2Id { get; set; }

        public ItemModel Item { get; set; }
    }
}
