using NexusForever.Game.Abstract.Entity;
﻿using NexusForever.Game.Abstract.Spell;
using NexusForever.Game.Static.Spell;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity.Vehicle
{
    public class ClientVehicleDisembarkHandler : IMessageHandler<IWorldSession, ClientVehicleDisembark>
    {
        public void HandleMessage(IWorldSession session, ClientVehicleDisembark _)
        {
            // If player is mounted and tries to summon a different mount, the client sends this packet twice.
            // Ignore Disembark request if no vehicle.
            if (session.Player.PlatformGuid == null)
                return;

            // the taxi shuttle currently reports itself as EntityType.Mount for the client to actually render
            // it (see TaxiVehicleEntity) - the client reacts to boarding a Mount-type vehicle it didn't summon
            // itself by immediately sending this, before any real travel could happen. Reject it while the
            // shuttle is still flying so the ride can actually complete
            // (GetVisible casts to its type argument: the platform of a player that gets off a mount is not a taxi shuttle)
            if (session.Player.GetVisible<IWorldEntity>(session.Player.PlatformGuid.Value) is ITaxiEntity { IsFlying: true })
                return;

            foreach (ISpell spell in session.Player.GetSpellsByEffect(SpellEffectType.SummonMount))
                spell.Finish();
        }
    }
}
