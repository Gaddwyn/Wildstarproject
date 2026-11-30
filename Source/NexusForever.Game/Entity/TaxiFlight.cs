using System.Numerics;
using Microsoft.Extensions.DependencyInjection;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Entity.Creature;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game.Entity
{
    /// <summary>
    /// Rapid transport (taxi) destination handling shared between the RapidTransport spell effect (the real cast
    /// path) and the <c>!teleport taxi</c> GM command (which bypasses the spell's cast prerequisites entirely).
    /// </summary>
    /// <remarks>
    /// Costs and cooldowns are the caller's responsibility - this only moves the player, either by flying them
    /// there aboard a server-driven shuttle, or by falling back to the plain instant teleport.
    /// </remarks>
    public static class TaxiFlight
    {
        // the shuttle vehicle's Creature2 entry, resolved from the client's own taxi vehicle data
        // (NumberPilots=0, NumberPassengers=1, CreationTypeEnum=9/EntityType.Taxi), not guessed
        private const uint TaxiCreatureId = 72909u;

        public static void Execute(IPlayer player, ushort taxiNodeId)
        {
            TaxiNodeEntry destinationNode = GameTableManager.Instance.TaxiNode.GetEntry(taxiNodeId);
            if (destinationNode == null)
                return;

            WorldLocation2Entry destinationLocation = GameTableManager.Instance.WorldLocation2.GetEntry(destinationNode.WorldLocation2Id);
            if (destinationLocation == null)
                return;

            if (!player.CanTeleport())
                return;

            var destinationRotation = new Quaternion(destinationLocation.Facing0, destinationLocation.Facing0, destinationLocation.Facing2, destinationLocation.Facing3);
            var destinationPosition = new Vector3(destinationLocation.Position0, destinationLocation.Position1, destinationLocation.Position2);

            // the client never sends the flight's origin, only the requested destination - fall back to the
            // known-working instant teleport if we don't know a starting kiosk, if it's on a different world
            // to the destination (a TaxiRouteEntry carries no waypoints for crossing a world boundary
            // mid-flight - unverified assumption), or if it's the same node as the destination (a zero-length
            // flight would never finalise its spline and strand the passenger)
            WorldLocation2Entry originLocation = player.CurrentTaxiNode is uint currentTaxiNodeId
                ? GameTableManager.Instance.WorldLocation2.GetEntry(GameTableManager.Instance.TaxiNode.GetEntry(currentTaxiNodeId)?.WorldLocation2Id ?? 0u)
                : null;

            ICreatureInfo creatureInfo = LegacyServiceProvider.Provider.GetService<ICreatureInfoManager>().GetCreatureInfo(TaxiCreatureId);

            if (originLocation == null || originLocation.WorldId != destinationLocation.WorldId
                || player.CurrentTaxiNode == taxiNodeId || creatureInfo == null)
            {
                player.Rotation = destinationRotation.ToEuler();
                player.TeleportTo((ushort)destinationLocation.WorldId, destinationPosition.X, destinationPosition.Y, destinationPosition.Z);
                return;
            }

            var originPosition = new Vector3(originLocation.Position0, originLocation.Position1, originLocation.Position2);
            var originRotation = new Quaternion(originLocation.Facing0, originLocation.Facing0, originLocation.Facing2, originLocation.Facing3);

            var factory = LegacyServiceProvider.Provider.GetService<IEntityFactory>();

            var taxi = factory.CreateEntity<ITaxiEntity>();
            taxi.Initialise(creatureInfo, 0u, originPosition, originRotation.ToEuler(), destinationPosition);

            taxi.AddToMap(player.Map, originPosition);
            taxi.EnqueuePassengerAdd(player, VehicleSeatType.Passenger, 0);

            // experiment: summoning a mount always casts these two ("Riding License"/"Mount Sprint") - untested
            // whether the client actually needs the rider to know these to render/animate ANY vehicle it's
            // seated in, but cheap and harmless to try
            player.CastSpell(52539, LegacyServiceProvider.Provider.GetService<IFactory<Abstract.Spell.ISpellParameters>>().Resolve());
            player.CastSpell(80530, LegacyServiceProvider.Provider.GetService<IFactory<Abstract.Spell.ISpellParameters>>().Resolve());
        }
    }
}
