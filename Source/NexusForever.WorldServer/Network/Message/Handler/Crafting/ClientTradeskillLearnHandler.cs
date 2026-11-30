using NexusForever.Game.Static.Crafting;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    public class ClientTradeskillLearnHandler : IMessageHandler<IWorldSession, ClientTradeskillLearn>
    {
        public void HandleMessage(IWorldSession session, ClientTradeskillLearn clientTradeskillLearn)
        {
            if (clientTradeskillLearn.ToDropTradeskillId != 0
                && session.Player.TradeskillManager.HasTradeskill(clientTradeskillLearn.ToDropTradeskillId))
                session.Player.TradeskillManager.Drop(clientTradeskillLearn.ToDropTradeskillId);

            if (clientTradeskillLearn.ToLearnTradeskillId != 0
                && !session.Player.TradeskillManager.HasTradeskill(clientTradeskillLearn.ToLearnTradeskillId))
                session.Player.TradeskillManager.Learn(clientTradeskillLearn.ToLearnTradeskillId);
        }
    }
}
