namespace NexusForever.Database.World.Model
{
    /// <summary>
    /// Maps a Creature2Id (game table) to the <see cref="LootTableModel"/> it drops on death.
    /// </summary>
    public class CreatureLootModel
    {
        public uint CreatureId { get; set; }
        public uint LootTableId { get; set; }

        public LootTableModel LootTable { get; set; }
    }
}
