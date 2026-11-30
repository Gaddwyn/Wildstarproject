namespace NexusForever.Database.Character.Model
{
    public class GuildBankItemModel
    {
        public ulong Id { get; set; }
        public ulong GuildId { get; set; }
        public byte TabIndex { get; set; }
        public uint BagIndex { get; set; }
        public uint ItemId { get; set; }
        public uint StackCount { get; set; }
        public uint Charges { get; set; }
        public float Durability { get; set; }

        public GuildModel Guild { get; set; }
    }
}
