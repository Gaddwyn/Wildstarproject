using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.WorldServer.Network.Message.Handler.Marketplace
{
    public class ClientAuctionBuyOrderSubmitHandler : IMessageHandler<IWorldSession, ClientAuctionBuyOrderSubmit>
    {
        #region Dependency Injection

        private readonly IGlobalAuctionManager globalAuctionManager;

        public ClientAuctionBuyOrderSubmitHandler(
            IGlobalAuctionManager globalAuctionManager)
        {
            this.globalAuctionManager = globalAuctionManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientAuctionBuyOrderSubmit buyOrderSubmit)
        {
            (var result, IAuction auction) = globalAuctionManager.PlaceBid(session.Player, buyOrderSubmit.AuctionId,
                buyOrderSubmit.AmountOffered);

            session.EnqueueMessageEncrypted(new ServerAuctionBidResult
            {
                Result  = result,
                Auction = auction?.Build() ?? new AuctionInfo()
            });
        }
    }
}
