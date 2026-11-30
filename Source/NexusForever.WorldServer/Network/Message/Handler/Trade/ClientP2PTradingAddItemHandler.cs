using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingAddItemHandler : IMessageHandler<IWorldSession, ClientP2PTradingAddItem>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingAddItem addItem)
        {
            session.Player.Trade?.AddItem(session.Player, addItem.ItemGuid);
        }
    }
}
