using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingCancelTradeHandler : IMessageHandler<IWorldSession, ClientP2PTradingCancelTrade>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingCancelTrade _)
        {
            session.Player.Trade?.Cancel(session.Player, ServerP2PTradeResult.P2PTradeResult.PlayerCanceled);
        }
    }
}
