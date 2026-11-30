using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Loot;

namespace NexusForever.WorldServer.Network.Message.Handler.Loot
{
    public class ClientLootRollActionHandler : IMessageHandler<IWorldSession, ClientLootRollAction>
    {
        public void HandleMessage(IWorldSession session, ClientLootRollAction lootRollAction)
        {
            IPlayer player = session.Player;
            if (player.Guid != lootRollAction.OwnerUnitId)
                return;

            if (player.Map?.GetEntity<INonPlayerEntity>(lootRollAction.LootUnitId) is not INonPlayerEntity lootUnit)
                return;

            lootUnit.HandleLootRollAction(player, lootRollAction.Action);
        }
    }
}
