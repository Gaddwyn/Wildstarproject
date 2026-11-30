namespace NexusForever.Database.Character.Model
{
    public class GuildBankTabModel
    {
        public ulong Id { get; set; }
        public byte TabIndex { get; set; }
        public string Name { get; set; }

        public GuildModel Guild { get; set; }
    }
}
