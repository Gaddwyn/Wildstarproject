using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.PlayerPath;

namespace NexusForever.WorldServer.Network.Message.Handler.Path
{
    public class ClientPathScientistRequestScanbotHandler : IMessageHandler<IWorldSession, ClientPathScientistRequestScanbot>
    {
        public void HandleMessage(IWorldSession session, ClientPathScientistRequestScanbot requestScanbot)
        {
            session.Player.PathManager.RequestScanbot(requestScanbot.ScanbotProfile);
        }
    }
}
