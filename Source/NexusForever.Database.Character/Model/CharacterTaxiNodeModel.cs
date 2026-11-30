namespace NexusForever.Database.Character.Model
{
    public class CharacterTaxiNodeModel
    {
        public ulong Id { get; set; }
        public uint TaxiNodeId { get; set; }

        public CharacterModel Character { get; set; }
    }
}
