using System;
using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.Game.Abstract.Marketplace
{
    public interface IAuction : IDatabaseCharacter, IDatabaseState
    {
        ulong Id { get; }
        ulong SellerCharacterId { get; }
        uint ItemId { get; }
        uint StackCount { get; }
        uint Charges { get; }
        float Durability { get; }
        ulong MinimumBid { get; }
        ulong BuyoutPrice { get; }
        ulong CurrentBid { get; }

        /// <summary>
        /// Character id of the current highest bidder, or 0 if the auction has no bids yet.
        /// </summary>
        ulong TopBidderCharacterId { get; }

        DateTime CreateTime { get; }
        DateTime ExpirationTime { get; }

        /// <summary>
        /// Returns if this <see cref="IAuction"/> is a buyout - <paramref name="amount"/> matches or exceeds
        /// <see cref="BuyoutPrice"/> (and a buyout price is actually set).
        /// </summary>
        bool IsBuyout(ulong amount);

        /// <summary>
        /// Record a new high bid from the supplied character.
        /// </summary>
        void PlaceBid(ulong bidderCharacterId, ulong amount);

        /// <summary>
        /// Build a <see cref="AuctionInfo"/> packet representation of this <see cref="IAuction"/>.
        /// </summary>
        AuctionInfo Build();
    }
}
