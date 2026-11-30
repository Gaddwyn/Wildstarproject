using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingRemoveItemHandler : IMessageHandler<IWorldSession, ClientP2PTradingRemoveItem>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingRemoveItem removeItem)
        {
            session.Player.Trade?.RemoveItem(session.Player, removeItem.ItemGuid);
        }
    }
}
