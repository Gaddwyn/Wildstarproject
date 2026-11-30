using NexusForever.Database.Character;

namespace NexusForever.Game.Abstract.Reward
{
    public interface IRewardTrackManager : IDatabaseCharacter
    {
        /// <summary>
        /// Send the progress of the reward tracks that the player has points in, on login.
        /// </summary>
        void SendInitialPackets();

        /// <summary>
        /// Add points to the reward track with the supplied id (the 100 points of a completed challenge go to the track of its zone), capped at the cost of its last reward.
        /// </summary>
        void AddPoints(uint rewardTrackId, uint points);

        /// <summary>
        /// Empty the reward tracks of the player: no points, nothing claimed (the <c>!challenge reset</c> command, for tests).
        /// </summary>
        void Reset();

        /// <summary>
        /// Claim the reward point of the track that the client asks for, giving the choice that it picked.
        /// </summary>
        void ClaimReward(uint rewardTrackRewardsId, uint choiceIndex);
    }
}
