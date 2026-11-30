using NexusForever.Game.Static.Challenges;
using NexusForever.Network;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Challenges;

namespace NexusForever.WorldServer.Network.Message.Handler.Challenges
{
    public class ClientChallengeChoiceHandler : IMessageHandler<IWorldSession, ClientChallengeChoice>
    {
        public void HandleMessage(IWorldSession session, ClientChallengeChoice challengeChoice)
        {
            switch (challengeChoice.Choice)
            {
                case ChallengeChoice.Activate:
                    session.Player.ChallengeManager.Activate(challengeChoice.ChallengeId);
                    break;
                case ChallengeChoice.Abandon:
                    session.Player.ChallengeManager.Abandon(challengeChoice.ChallengeId);
                    break;
                default:
                    // sharing a challenge with the group is not handled
                    break;
            }
        }
    }
}
