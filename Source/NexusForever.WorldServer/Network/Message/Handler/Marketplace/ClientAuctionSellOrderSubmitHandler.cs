using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.WorldServer.Network.Message.Handler.Marketplace
{
    public class ClientAuctionSellOrderSubmitHandler : IMessageHandler<IWorldSession, ClientAuctionSellOrderSubmit>
    {
        #region Dependency Injection

        private readonly IGlobalAuctionManager globalAuctionManager;

        public ClientAuctionSellOrderSubmitHandler(
            IGlobalAuctionManager globalAuctionManager)
        {
            this.globalAuctionManager = globalAuctionManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientAuctionSellOrderSubmit sellOrderSubmit)
        {
            (var result, IAuction auction) = globalAuctionManager.CreateAuction(session.Player, sellOrderSubmit.ItemGuid,
                sellOrderSubmit.MinimumBid, sellOrderSubmit.BuyoutPrice);

            session.EnqueueMessageEncrypted(new ServerAuctionPostResult
            {
                Result  = result,
                Auction = auction?.Build() ?? new AuctionInfo()
            });
        }
    }
}
