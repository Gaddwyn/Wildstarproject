using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Trade
{
    public class ClientP2PTradingCommitHandler : IMessageHandler<IWorldSession, ClientP2PTradingCommit>
    {
        public void HandleMessage(IWorldSession session, ClientP2PTradingCommit _)
        {
            session.Player.Trade?.Commit(session.Player);
        }
    }
}
