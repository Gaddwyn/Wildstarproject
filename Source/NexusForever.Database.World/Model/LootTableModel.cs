using System.Collections.Generic;

namespace NexusForever.Database.World.Model
{
    public class LootTableModel
    {
        public uint Id { get; set; }
        public string Name { get; set; }

        public ICollection<LootTableItemModel> LootTableItem { get; set; } = new HashSet<LootTableItemModel>();
    }
}
