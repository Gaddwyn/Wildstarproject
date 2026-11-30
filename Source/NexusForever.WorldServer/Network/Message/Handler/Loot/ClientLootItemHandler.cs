using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Loot;

namespace NexusForever.WorldServer.Network.Message.Handler.Loot
{
    public class ClientLootItemHandler : IMessageHandler<IWorldSession, ClientLootItem>
    {
        public void HandleMessage(IWorldSession session, ClientLootItem lootItem)
        {
            IPlayer player = session.Player;
            if (player.Guid != lootItem.OwnerUnitId)
                return;

            if (player.Map?.GetEntity<INonPlayerEntity>(lootItem.LootUnitId) is not INonPlayerEntity lootUnit)
                return;

            if (lootItem.Request)
                lootUnit.SendLootWindow(player);
            else
                lootUnit.LootAll(player);
        }
    }
}
