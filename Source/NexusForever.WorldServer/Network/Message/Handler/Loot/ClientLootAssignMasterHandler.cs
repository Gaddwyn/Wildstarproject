using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Loot;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Loot;

namespace NexusForever.WorldServer.Network.Message.Handler.Loot
{
    public class ClientLootAssignMasterHandler : IMessageHandler<IWorldSession, ClientLootAssignMaster>
    {
        /// <remarks>
        /// Master looter assignment is tracked purely on WorldServer (see <see cref="GroupLootManager"/>) since
        /// GroupServer has no field for it and adding one is out of scope here. As a result this can't verify
        /// the requester is actually the group leader (that check only exists on GroupServer, eg.
        /// Group.SetLootRulesAsync) - any grouped member can currently reassign the master looter.
        /// </remarks>
        public void HandleMessage(IWorldSession session, ClientLootAssignMaster lootAssignMaster)
        {
            IPlayer player = session.Player;
            if (player.Guid != lootAssignMaster.OwnerUnitId)
                return;

            if (player.GroupAssociation == 0)
                return;

            GroupLootManager.Instance.SetMasterLooter(player.GroupAssociation, lootAssignMaster.Assignee.Id);
        }
    }
}
