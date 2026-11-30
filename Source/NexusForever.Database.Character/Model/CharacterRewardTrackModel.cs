namespace NexusForever.Database.Character.Model
{
    /// <summary>
    /// The progress of a character in a reward track (the "Reward Track - Introductory Zones" of the challenges): the points earned and which reward points were claimed.
    /// </summary>
    public class CharacterRewardTrackModel
    {
        public ulong Id { get; set; }
        public ushort RewardTrackId { get; set; }
        public uint RewardPointsEarned { get; set; }

        /// <summary>
        /// One bit per reward point of the track, in the order of the reward points.
        /// </summary>
        public uint ClaimedRewards { get; set; }

        public CharacterModel Character { get; set; }
    }
}
