using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Marketplace;
using NexusForever.Network.World.Message.Model.Marketplace;
using NexusForever.Network.World.Message.Model.Marketplace.Filter;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Abstract.Marketplace
{
    public interface IGlobalAuctionManager
    {
        void Initialise();

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        void Update(double lastTick);

        /// <summary>
        /// List an item owned by <paramref name="seller"/> for auction.
        /// </summary>
        (GenericError Result, IAuction Auction) CreateAuction(IPlayer seller, ulong itemGuid, ulong minimumBid, ulong buyoutPrice);

        /// <summary>
        /// Place a bid (or buyout) on an existing auction on behalf of <paramref name="bidder"/>.
        /// </summary>
        (GenericError Result, IAuction Auction) PlaceBid(IPlayer bidder, ulong auctionId, ulong amount);

        /// <summary>
        /// Cancel an existing auction owned by <paramref name="seller"/>, provided it has no bids yet.
        /// </summary>
        (GenericError Result, IAuction Auction) CancelAuction(IPlayer seller, ulong auctionId);

        /// <summary>
        /// Return all currently active auctions owned by the supplied character.
        /// </summary>
        List<IAuction> GetOwnedAuctions(ulong characterId);

        /// <summary>
        /// Search active auctions matching the supplied criteria.
        /// </summary>
        (List<IAuction> Results, uint TotalCount) Search(List<uint> item2FamilyIds, uint item2CategoryId, uint item2TypeId,
            List<uint> item2Ids, List<IAuctionFilter> filters, AuctionSort sort, bool reverseSort, uint page, uint pageSize = 50u);
    }
}
