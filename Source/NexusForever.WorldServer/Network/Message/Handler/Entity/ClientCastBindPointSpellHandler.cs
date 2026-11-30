using NexusForever.Game.Abstract.Entity;
using NexusForever.Network;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Spell;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity
{
    /// <summary>
    /// Sent when the player uses a transmat terminal (bind point) to bind there: the player is bound to the bind point of the terminal (Recall - Transmat returns there), then the activation of
    /// the terminal goes on as for any entity.
    /// </summary>
    /// <remarks>
    /// The binding (the table character_bind, ServerBindPoint and the bind point of ServerPlayerCreate) is the contribution of djjuno, NexusForever pull request 599: the character could never
    /// bind and, without a bind point, the client hides Recall - Transmat.
    /// </remarks>
    public class ClientCastBindPointSpellHandler : IMessageHandler<IWorldSession, ClientCastBindPointSpell>
    {
        public void HandleMessage(IWorldSession session, ClientCastBindPointSpell castBindPointSpell)
        {
            IWorldEntity entity = session.Player.GetVisible<IWorldEntity>(castBindPointSpell.UnitId);
            if (entity == null)
                throw new InvalidPacketValueException();

            uint bindPointId = entity.CreatureInfo?.Entry?.BindPointId ?? 0u;
            if (bindPointId != 0u)
            {
                // TODO: sanity check for range etc.
                session.Player.SetBindPoint((ushort)bindPointId, (ushort)session.Player.Map.Entry.Id, session.Player.Position);
            }

            entity.OnActivateCast(session.Player, castBindPointSpell.ClientSpellCastUniqueId);
        }
    }
}
