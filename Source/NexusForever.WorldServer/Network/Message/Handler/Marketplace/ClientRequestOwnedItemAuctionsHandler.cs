using NexusForever.Game.Abstract.Marketplace;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Marketplace;

namespace NexusForever.WorldServer.Network.Message.Handler.Marketplace
{
    public class ClientRequestOwnedItemAuctionsHandler : IMessageHandler<IWorldSession, ClientRequestOwnedItemAuctions>
    {
        #region Dependency Injection

        private readonly IGlobalAuctionManager globalAuctionManager;

        public ClientRequestOwnedItemAuctionsHandler(
            IGlobalAuctionManager globalAuctionManager)
        {
            this.globalAuctionManager = globalAuctionManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientRequestOwnedItemAuctions requestOwnedItemAuctions)
        {
            var ownedAuctions = new ServerOwnedItemAuctions();
            foreach (IAuction auction in globalAuctionManager.GetOwnedAuctions(session.Player.CharacterId))
                ownedAuctions.Auctions.Add(auction.Build());

            session.EnqueueMessageEncrypted(ownedAuctions);
        }
    }
}
