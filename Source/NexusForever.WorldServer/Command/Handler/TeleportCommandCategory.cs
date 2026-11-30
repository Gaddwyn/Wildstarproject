using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Spell;
using NexusForever.Game.Static.RBAC;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.GameTable.Text.Search;
using NexusForever.Shared;
using NexusForever.WorldServer.Command.Context;
using NexusForever.Game.Entity;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.Teleport, "A collection of commands to manage teleporting characters.", "teleport", "port", "tele")]
    [CommandTarget(typeof(IPlayer))]
    public class TeleportCommandCategory : CommandCategory
    {
        [Command(Permission.TeleportCoordinates, "Teleport to the specified coordinates optionally specifying the world.", "coordinates")]
        public void HandleTeleportCoordinates(ICommandContext context,
            [Parameter("X coordinate for target teleport position.")]
            float x,
            [Parameter("Y coordinate for target teleport position.")]
            float y,
            [Parameter("Z coordinate for target teleport position.")]
            float z,
            [Parameter("Optional world id for target teleport position.")]
            ushort? worldId)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!target.CanTeleport())
            {
                context.SendMessage("You have a pending teleport! Please wait to use this command.");
                return;
            }

            if (worldId.HasValue)
                target.TeleportTo(worldId.Value, x, y, z);
            else
                target.TeleportToLocal(new Vector3(x, y, z));
        }

        [Command(Permission.TeleportLocation, "Teleport to the specified world location.", "location")]
        public void HandleTeleportLocation(ICommandContext context,
            [Parameter("World location id for target teleport position.")]
            uint worldLocation2Id)
        {
            WorldLocation2Entry entry = GameTableManager.Instance.WorldLocation2.GetEntry(worldLocation2Id);
            if (entry == null)
            {
                context.SendMessage($"WorldLocation2 entry not found: {worldLocation2Id}");
                return;
            }

            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!target.CanTeleport())
            {
                context.SendMessage("You have a pending teleport! Please wait to use this command.");
                return;
            }

            var rotation = new Quaternion(entry.Facing0, entry.Facing1, entry.Facing2, entry.Facing3);
            target.Rotation = rotation.ToEuler();

            if (target.Map.Entry.Id == entry.WorldId)
                target.TeleportToLocal(new Vector3(entry.Position0, entry.Position1, entry.Position2));
            else
                target.TeleportTo((ushort)entry.WorldId, entry.Position0, entry.Position1, entry.Position2);
        }

        [Command(Permission.TeleportName, "Teleport to the specified zone name.", "name")]
        public void HandleTeleportName(ICommandContext context,
            [Parameter("Name of the zone for target teleport position.")]
            string name)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!target.CanTeleport())
            {
                context.SendMessage("You have a pending teleport! Please wait to use this command.");
                return;
            }

            WorldLocation2Entry zone = SearchManager.Instance.Search<WorldLocation2Entry>(name, context.Language, GetTextIds)
                .FirstOrDefault();
            if (zone == null)
                context.SendMessage($"Unknown zone: {name}");
            else
            {
                if (target.Map.Entry.Id == zone.WorldId)
                    target.TeleportToLocal(new Vector3(zone.Position0, zone.Position1, zone.Position2));
                else
                    target.TeleportTo((ushort)zone.WorldId, zone.Position0, zone.Position1, zone.Position2);

                context.SendMessage($"{name}: {zone.WorldId} {zone.Position0} {zone.Position1} {zone.Position2}");
            }
        }

        // Calls SpellHandler.ExecuteRapidTransport() directly rather than casting the real spell (Spell4
        // 82922, via GameFormula 1307) - that spell's PrereqCasterCast (prerequisite 37806) references
        // PrerequisiteType.HealthyGamingState (identified from a reverse-engineered PrerequisiteType.tbl dump,
        // was previously an unnamed Unknown269 with no registered IPrerequisiteCheck handler, confirmed live to
        // block the spell for every character unconditionally, unrelated to anything taxi-specific). Now that
        // PrerequisiteCheckHealthyGamingState is registered, this real bypass reason should no longer apply -
        // this command is kept as a direct-invocation testing shortcut regardless.
        [Command(Permission.TeleportLocation, "Request a taxi flight to the specified TaxiNode, bypassing the client's flight-map confirm click (which currently sends nothing over the network) and the RapidTransport spell's cast prerequisites (see remarks) - for testing the taxi vehicle/flight implementation directly.", "taxi")]
        public void HandleTeleportTaxi(ICommandContext context,
            [Parameter("TaxiNode id for the requested destination.")]
            ushort taxiNodeId)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            TaxiFlight.Execute(target, taxiNodeId);
        }

        [Command(Permission.TeleportLocation, "Teleport to Exo-Lab 71: The Arboretum, the underground lab beneath Everstar Grove's Mystwood Forest.", "arboretum")]
        public void HandleTeleportArboretum(ICommandContext context)
        {
            IPlayer target = context.GetTargetOrInvoker<IPlayer>();
            if (!target.CanTeleport())
            {
                context.SendMessage("You have a pending teleport! Please wait to use this command.");
                return;
            }

            // same landing point as the Mystwood Forest entrance gate (ArboretumEntranceTriggerEntityScript), world 990 = Everstar Grove
            target.TeleportTo(990, -241.87196f, -1119.0529f, -3012.3289f);
        }

        private IEnumerable<uint> GetTextIds(WorldLocation2Entry entry)
        {
            WorldZoneEntry worldZone = GameTableManager.Instance.WorldZone.GetEntry(entry.WorldZoneId);
            if (worldZone != null && worldZone.LocalizedTextIdName != 0)
                yield return worldZone.LocalizedTextIdName;
            WorldEntry world = GameTableManager.Instance.World.GetEntry(entry.WorldId);
            if (world != null && world.LocalizedTextIdName != 0)
                yield return world.LocalizedTextIdName;
        }
    }
}
