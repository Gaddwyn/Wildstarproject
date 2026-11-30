using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.PlayerPath;

namespace NexusForever.WorldServer.Network.Message.Handler.Path
{
    public class ClientPathScientistDismissScanbotHandler : IMessageHandler<IWorldSession, ClientPathScientistDismissScanbot>
    {
        public void HandleMessage(IWorldSession session, ClientPathScientistDismissScanbot dismissScanbot)
        {
            session.Player.PathManager.DismissScanbot();
        }
    }
}
