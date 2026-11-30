using System.Linq;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network;

namespace NexusForever.WorldServer.Network.Message.Handler.Entity.Player
{
    public class ClientRapidTransportHandler : IMessageHandler<IWorldSession, ClientRapidTransport>
    {
        #region Dependency Injection

        private readonly IGameTableManager gameTableManager;

        public ClientRapidTransportHandler(
            IGameTableManager gameTableManager)
        {
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public void HandleMessage(IWorldSession session, ClientRapidTransport rapidTransport)
        {
            GameFormulaEntry gameFormulaEntry = gameTableManager.GameFormula.GetEntry(1307);
            if (gameFormulaEntry == null)
                return;

            uint publicTransportSpellId = gameFormulaEntry.Dataint0;
            if (session.Player.SpellManager.GetSpellCooldown(gameFormulaEntry.Dataint0) > 0d)
                publicTransportSpellId = gameFormulaEntry.Dataint01;

            TaxiNodeEntry taxiNode = gameTableManager.TaxiNode.GetEntry(rapidTransport.TaxiNode);
            if (taxiNode == null)
                throw new InvalidPacketValueException();

            if (session.Player.Level < taxiNode.AutoUnlockLevel)
                throw new InvalidPacketValueException();

            // the client only ever sends the requested destination, never an origin - the last taxi kiosk the
            // player interacted with (ClientEntityInteractionHandler case 48) is used to resolve one
            if (!session.Player.TaxiManager.IsDiscovered(rapidTransport.TaxiNode))
                throw new InvalidPacketValueException();

            WorldLocation2Entry worldLocation = gameTableManager.WorldLocation2.GetEntry(taxiNode.WorldLocation2Id);
            if (worldLocation == null)
                throw new InvalidPacketValueException();

            // first-pass: TaxiRouteEntry.Price is only charged when a route row for the current origin/destination
            // pair actually exists - currency type (Credits) is a reasoned assumption, not confirmed against real
            // client behaviour
            if (session.Player.CurrentTaxiNode is uint currentTaxiNode)
            {
                TaxiRouteEntry route = gameTableManager.TaxiRoute.Entries
                    .FirstOrDefault(r => r.TaxiNodeIdSource == currentTaxiNode && r.TaxiNodeIdDestination == rapidTransport.TaxiNode);

                if (route != null && route.Price > 0)
                {
                    if (!session.Player.CurrencyManager.CanAfford(CurrencyType.Credits, route.Price))
                        throw new InvalidPacketValueException();

                    session.Player.CurrencyManager.CurrencySubtractAmount(CurrencyType.Credits, route.Price);
                }
            }

            session.Player.CastSpell(publicTransportSpellId, new SpellParameters
            {
                TaxiNode = rapidTransport.TaxiNode
            });
        }
    }
}
