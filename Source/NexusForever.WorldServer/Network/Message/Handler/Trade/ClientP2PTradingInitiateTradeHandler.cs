using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;
using GameTrade = NexusForever.Game.Trade.Trade;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingInitiateTradeHandler : IMessageHandler<IWorldSession, ClientP2PTradingInitiateTrade>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingInitiateTrade initiateTrade)
        {
            IPlayer initiator = session.Player;
            IPlayer target = initiator.GetVisible<IPlayer>(initiateTrade.TargetUnitId);

            ServerP2PTradeResult.P2PTradeResult? failure = Validate(initiator, target);
            if (failure.HasValue)
            {
                initiator.Session.EnqueueMessageEncrypted(new ServerP2PTradeResult
                {
                    Result    = failure.Value,
                    Cancelled = true
                });
                return;
            }

            var trade = new GameTrade(initiator, target);
            initiator.SetTrade(trade);
            target.SetTrade(trade);
        }

        private static ServerP2PTradeResult.P2PTradeResult? Validate(IPlayer initiator, IPlayer target)
        {
            if (target == null || target == initiator)
                return ServerP2PTradeResult.P2PTradeResult.MissingPlayer;

            if (initiator.Trade != null || target.Trade != null)
                return ServerP2PTradeResult.P2PTradeResult.TargetBusy;

            return null;
        }
    }
}
