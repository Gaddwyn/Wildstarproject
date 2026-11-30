using NexusForever.Game.Abstract.Entity;
using NexusForever.Network;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity
{
    public class ClientActivateUnitCastHandler : IMessageHandler<IWorldSession, ClientActivateUnitCast>
    {
        public void HandleMessage(IWorldSession session, ClientActivateUnitCast activateUnitCast)
        {
            IWorldEntity entity = session.Player.GetVisible<IWorldEntity>(activateUnitCast.UnitId);
            if (entity == null)
                // the targeted entity can legitimately go out of visibility between the client sending this
                // (eg. during a zone transition) and the server processing it - this isn't a malformed packet,
                // so just ignore it rather than force disconnecting the player
                return;

            entity.OnActivateCast(session.Player, activateUnitCast.ClientSpellCastUniqueId);
        }
    }
}
