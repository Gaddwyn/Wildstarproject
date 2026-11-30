using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingSetMoneyHandler : IMessageHandler<IWorldSession, ClientP2PTradingSetMoney>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingSetMoney setMoney)
        {
            session.Player.Trade?.SetMoney(session.Player, setMoney.Credits);
        }
    }
}
