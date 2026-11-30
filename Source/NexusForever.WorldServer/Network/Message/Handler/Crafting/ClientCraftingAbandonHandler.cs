using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    public class ClientCraftingAbandonHandler : IMessageHandler<IWorldSession, ClientCraftingAbandon>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingAbandon abandon)
        {
            IPlayer player = session.Player;

            player.CraftingTradeskill    = null;
            player.CraftingVector        = Vector2.Zero;
            player.CraftingAdditiveCount = 0u;
        }
    }
}
