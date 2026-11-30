using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.PlayerPath;

namespace NexusForever.WorldServer.Network.Message.Handler.Path
{
    public class ClientPathExplorerCastSearchingHandler : IMessageHandler<IWorldSession, ClientPathExplorerCastSearching>
    {
        public void HandleMessage(IWorldSession session, ClientPathExplorerCastSearching castSearching)
        {
            session.Player.PathManager.ReportExplorerSearching(castSearching.PathExplorerScavengerClueId);
        }
    }
}
