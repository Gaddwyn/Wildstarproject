namespace NexusForever.Database.World.Model
{
    public class WorldZoneOverrideModel
    {
        public uint Id { get; set; }
        public ushort WorldId { get; set; }
        public float MinX { get; set; }
        public float MaxX { get; set; }
        public float MinY { get; set; }
        public float MaxY { get; set; }
        public float MinZ { get; set; }
        public float MaxZ { get; set; }
        public uint WorldZoneId { get; set; }
        public string Note { get; set; }
    }
}
