using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingDeclineInviteHandler : IMessageHandler<IWorldSession, ClientP2PTradingDeclineInvite>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingDeclineInvite _)
        {
            session.Player.Trade?.Decline(session.Player);
        }
    }
}
