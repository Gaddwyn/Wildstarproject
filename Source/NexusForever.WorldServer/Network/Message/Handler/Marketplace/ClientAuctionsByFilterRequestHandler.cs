using System.Collections.Generic;
using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.WorldServer.Network.Message.Handler.Marketplace
{
    public class ClientAuctionsByFilterRequestHandler : IMessageHandler<IWorldSession, ClientAuctionsByFilterRequest>
    {
        #region Dependency Injection

        private readonly IGlobalAuctionManager globalAuctionManager;

        public ClientAuctionsByFilterRequestHandler(
            IGlobalAuctionManager globalAuctionManager)
        {
            this.globalAuctionManager = globalAuctionManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientAuctionsByFilterRequest filterRequest)
        {
            (List<IAuction> results, uint totalCount) = globalAuctionManager.Search(
                item2FamilyIds: filterRequest.Item2FamilyId != 0u ? [filterRequest.Item2FamilyId] : null,
                item2CategoryId: filterRequest.Item2CategoryId,
                item2TypeId: filterRequest.Item2TypeId,
                item2Ids: filterRequest.Item2Ids,
                filters: filterRequest.Filters,
                sort: filterRequest.AuctionSort,
                reverseSort: filterRequest.ReverseSort != 0u,
                page: filterRequest.Page);

            var searchResults = new ServerAuctionSearchResults
            {
                TotalResultCount = totalCount,
                CurrentPage      = filterRequest.Page
            };

            foreach (IAuction auction in results)
                searchResults.Auctions.Add(auction.Build());

            session.EnqueueMessageEncrypted(searchResults);
        }
    }
}
