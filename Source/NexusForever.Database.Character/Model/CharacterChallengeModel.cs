namespace NexusForever.Database.Character.Model
{
    /// <summary>
    /// A challenge that a character completed, and how many times.
    /// </summary>
    public class CharacterChallengeModel
    {
        public ulong Id { get; set; }
        public ushort ChallengeId { get; set; }
        public uint CompletionCount { get; set; }

        public CharacterModel Character { get; set; }
    }
}
