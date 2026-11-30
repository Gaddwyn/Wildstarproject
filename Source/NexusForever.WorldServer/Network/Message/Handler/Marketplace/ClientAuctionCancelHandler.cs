using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.WorldServer.Network.Message.Handler.Marketplace
{
    public class ClientAuctionCancelHandler : IMessageHandler<IWorldSession, ClientAuctionCancel>
    {
        #region Dependency Injection

        private readonly IGlobalAuctionManager globalAuctionManager;

        public ClientAuctionCancelHandler(
            IGlobalAuctionManager globalAuctionManager)
        {
            this.globalAuctionManager = globalAuctionManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientAuctionCancel auctionCancel)
        {
            (var result, IAuction auction) = globalAuctionManager.CancelAuction(session.Player, auctionCancel.AuctionId);

            session.EnqueueMessageEncrypted(new ServerAuctionCancelResult
            {
                Auction = auction?.Build() ?? new AuctionInfo(),
                Result  = result
            });
        }
    }
}
