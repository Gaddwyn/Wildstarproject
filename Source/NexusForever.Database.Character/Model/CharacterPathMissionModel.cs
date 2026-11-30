namespace NexusForever.Database.Character.Model
{
    public class CharacterPathMissionModel
    {
        public ulong Id { get; set; }
        public uint PathMissionId { get; set; }
        public byte State { get; set; }
        public uint ObjectiveCompletionFlags { get; set; }
        public byte Completed { get; set; }

        public CharacterModel Character { get; set; }
    }
}
