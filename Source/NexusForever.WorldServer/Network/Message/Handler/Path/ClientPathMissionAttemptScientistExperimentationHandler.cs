using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.PlayerPath;

namespace NexusForever.WorldServer.Network.Message.Handler.Path
{
    public class ClientPathMissionAttemptScientistExperimentationHandler : IMessageHandler<IWorldSession, ClientPathMissionAttemptScientistExperimentation>
    {
        public void HandleMessage(IWorldSession session, ClientPathMissionAttemptScientistExperimentation attempt)
        {
            session.Player.PathManager.AttemptExperimentation(attempt.Choices);
        }
    }
}
