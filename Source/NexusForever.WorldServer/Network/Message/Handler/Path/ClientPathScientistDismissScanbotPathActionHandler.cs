using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.PlayerPath;

namespace NexusForever.WorldServer.Network.Message.Handler.Path
{
    public class ClientPathScientistDismissScanbotPathActionHandler : IMessageHandler<IWorldSession, ClientPathScientistDismissScanbotPathAction>
    {
        public void HandleMessage(IWorldSession session, ClientPathScientistDismissScanbotPathAction dismissScanbotPathAction)
        {
            // the client sends this when the path action is used and it has a scanbot: a scan of the selected creature, or the dismissal of the bot
            session.Player.PathManager.OnScanbotPathAction();
        }
    }
}
