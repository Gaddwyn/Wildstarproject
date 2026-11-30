using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Reward;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network;
using NexusForever.Network.World.Message.Model.Reward;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Reward
{
    /// <summary>
    /// The reward tracks of a player. Only what the challenges need: a track is filled with points (100 for each challenge completed, the video of the challenges of the Everstar Grove says
    /// "100 challenge points"), each reward point of the track (<c>RewardTrackRewards</c>, in the order of their ids, costing <c>RewardPointCost00</c> and the next ones) can be claimed
    /// once enough points are earned, the player picks one of its item choices.
    /// </summary>
    /// <remarks>
    /// The network messages are named from a client capture that is not available here. The client works out what can be claimed from the points and the costs it already has from the
    /// tables, the server tells it the points, the claimed reward points (a bit for each) and <c>Unlocked</c>, which "needs more research": all the bits of the reward points are sent
    /// (everything unlocked), a guess. What is not done: the other kinds of track (contracts, ...), a reward point that is currency or has prerequisites, a choice that is not an item.
    /// </remarks>
    public class RewardTrackManager : IRewardTrackManager
    {
        private sealed class TrackProgress
        {
            public uint Points { get; set; }

            /// <summary>
            /// One bit for each reward point of the track.
            /// </summary>
            public uint Claimed { get; set; }

            public bool Persisted { get; set; }
            public bool Changed { get; set; }
        }

        private readonly IPlayer owner;
        private readonly Dictionary<uint, TrackProgress> tracks = [];

        public RewardTrackManager(IPlayer owner, CharacterModel model)
        {
            this.owner = owner;

            foreach (CharacterRewardTrackModel trackModel in model.RewardTrack)
            {
                tracks[trackModel.RewardTrackId] = new TrackProgress
                {
                    Points    = trackModel.RewardPointsEarned,
                    Claimed   = trackModel.ClaimedRewards,
                    Persisted = true
                };
            }
        }

        public void Save(CharacterContext context)
        {
            foreach ((uint trackId, TrackProgress progress) in tracks)
            {
                if (!progress.Changed)
                    continue;

                var model = new CharacterRewardTrackModel
                {
                    Id                 = owner.CharacterId,
                    RewardTrackId      = (ushort)trackId,
                    RewardPointsEarned = progress.Points,
                    ClaimedRewards     = progress.Claimed
                };

                if (progress.Persisted)
                    context.Update(model);
                else
                    context.Add(model);

                progress.Persisted = true;
                progress.Changed   = false;
            }
        }

        /// <summary>
        /// Send the progress of the reward tracks that the player has points in, on login.
        /// </summary>
        public void SendInitialPackets()
        {
            foreach (uint trackId in tracks.Keys)
                SendAdd(trackId);
        }

        /// <summary>
        /// Add points to the reward track with the supplied id.
        /// </summary>
        public void AddPoints(uint rewardTrackId, uint points)
        {
            RewardTrackEntry track = GameTableManager.Instance.RewardTrack.GetEntry(rewardTrackId);
            if (track == null || points == 0u)
                return;

            uint max = GetCosts(track).LastOrDefault();
            if (max == 0u)
                return;

            // the client only has the progress of a track once the track was added to it (found with the user: the updates of the first points did not move the bar of the
            // challenge log), the updates that follow change it
            bool added = tracks.TryGetValue(rewardTrackId, out TrackProgress progress);
            if (!added)
            {
                progress = new TrackProgress();
                tracks.Add(rewardTrackId, progress);
            }

            progress.Points  = Math.Min(progress.Points + points, max);
            progress.Changed = true;

            if (added)
                SendUpdate(rewardTrackId);
            else
                SendAdd(rewardTrackId);
        }

        /// <summary>
        /// Empty the reward tracks of the player.
        /// </summary>
        public void Reset()
        {
            foreach ((uint trackId, TrackProgress progress) in tracks)
            {
                progress.Points  = 0u;
                progress.Claimed = 0u;
                progress.Changed = true;

                SendAdd(trackId);
            }
        }

        /// <summary>
        /// Claim the reward point that the client asks for.
        /// </summary>
        public void ClaimReward(uint rewardTrackRewardsId, uint choiceIndex)
        {
            RewardTrackRewardsEntry reward = GameTableManager.Instance.RewardTrackRewards.GetEntry(rewardTrackRewardsId);
            if (reward == null)
                return;

            RewardTrackEntry track = GameTableManager.Instance.RewardTrack.GetEntry(reward.RewardTrackId);
            if (track == null || !tracks.TryGetValue(track.Id, out TrackProgress progress))
                return;

            List<RewardTrackRewardsEntry> rewards = GetRewards(track.Id);
            int index = rewards.FindIndex(r => r.Id == reward.Id);
            List<uint> costs = GetCosts(track);
            if (index < 0 || index >= costs.Count)
                return;

            // enough points, and not claimed before
            uint bit = 1u << index;
            if (progress.Points < costs[index] || (progress.Claimed & bit) != 0u)
                return;

            uint[] choiceIds    = [reward.RewardChoiceId00, reward.RewardChoiceId01, reward.RewardChoiceId02];
            uint[] choiceCounts = [reward.RewardChoiceCount00, reward.RewardChoiceCount01, reward.RewardChoiceCount02];

            if (choiceIds.Any(c => c != 0u))
            {
                if (choiceIndex >= choiceIds.Length || choiceIds[choiceIndex] == 0u)
                    return;

                uint count = Math.Max(choiceCounts[choiceIndex], 1u);
                try
                {
                    // nothing fits: the bags are full, the reward point stays to be claimed
                    if (owner.Inventory.ItemCreate(InventoryLocation.Inventory, choiceIds[choiceIndex], count, ItemUpdateReason.Script) == count)
                        return;
                }
                catch (ArgumentNullException)
                {
                    // an item that does not exist in the tables of the game: nothing to give
                    return;
                }
            }

            progress.Claimed |= bit;
            progress.Changed  = true;

            SendUpdate(track.Id);
        }

        private void SendAdd(uint trackId)
        {
            RewardTrackEntry track = GameTableManager.Instance.RewardTrack.GetEntry(trackId);
            if (track == null || !tracks.TryGetValue(trackId, out TrackProgress progress))
                return;

            var claimed = new NetworkBitArray(32, NetworkBitArray.BitOrder.LeastSignificantBit);
            int rewardCount = GetCosts(track).Count;
            for (uint i = 0; i < rewardCount; i++)
                claimed.SetBit(i, (progress.Claimed & (1u << (int)i)) != 0u);

            owner.Session.EnqueueMessageEncrypted(new ServerRewardTrackAdd
            {
                RewardTrack = new RewardTrack
                {
                    RewardTrackId       = trackId,
                    RewardPointsEarned  = progress.Points,
                    ClaimedRewards      = claimed,
                    Unlocked            = rewardCount >= 32 ? uint.MaxValue : (1u << rewardCount) - 1u,
                    RewardTrackRewardsIds = GetRewards(trackId).Select(r => r.Id).ToList(),
                    IsActive            = true
                }
            });
        }

        private void SendUpdate(uint trackId)
        {
            RewardTrackEntry track = GameTableManager.Instance.RewardTrack.GetEntry(trackId);
            if (track == null || !tracks.TryGetValue(trackId, out TrackProgress progress))
                return;

            var claimed = new NetworkBitArray(32, NetworkBitArray.BitOrder.LeastSignificantBit);
            int rewardCount = GetCosts(track).Count;
            for (uint i = 0; i < rewardCount; i++)
                claimed.SetBit(i, (progress.Claimed & (1u << (int)i)) != 0u);

            owner.Session.EnqueueMessageEncrypted(new ServerRewardTrackUpdate
            {
                RewardTrackId      = trackId,
                RewardPointsEarned = progress.Points,
                ClaimedRewards     = claimed,
                Unlocked           = rewardCount >= 32 ? uint.MaxValue : (1u << rewardCount) - 1u,
                IsActive           = true
            });
        }

        /// <summary>
        /// The reward points of the track, in the order of their ids.
        /// </summary>
        private static List<RewardTrackRewardsEntry> GetRewards(uint trackId)
        {
            return GameTableManager.Instance.RewardTrackRewards.Entries
                .Where(r => r.RewardTrackId == trackId)
                .OrderBy(r => r.Id)
                .ToList();
        }

        /// <summary>
        /// The cost of each reward point of the track, as many as there are reward points.
        /// </summary>
        private static List<uint> GetCosts(RewardTrackEntry track)
        {
            uint[] all =
            [
                track.RewardPointCost00, track.RewardPointCost01, track.RewardPointCost02, track.RewardPointCost03, track.RewardPointCost04,
                track.RewardPointCost05, track.RewardPointCost06, track.RewardPointCost07, track.RewardPointCost08, track.RewardPointCost09
            ];

            return all.TakeWhile(c => c != 0u).ToList();
        }
    }
}
