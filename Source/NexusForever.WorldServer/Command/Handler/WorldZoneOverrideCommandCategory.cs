using System.Collections.Generic;
using System.Numerics;
using NexusForever.Game.Abstract;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Map;
using NexusForever.Game.Static.RBAC;
using NexusForever.GameTable;
using NexusForever.Shared;
using NexusForever.WorldServer.Command.Context;

namespace NexusForever.WorldServer.Command.Handler
{
    [Command(Permission.WorldZoneOverride, "A collection of commands to manage manual world zone overrides, for pockets where the terrain-cell zone lookup can't tell an interior apart from the outdoor area directly above it.", "zoneoverride")]
    [CommandTarget(typeof(IPlayer))]
    public class WorldZoneOverrideCommandCategory : CommandCategory
    {
        // command category instances are re-created by the command framework on every invocation, so pending
        // corner captures need to live outside the instance - keyed per player so multiple GMs can work at once.
        private static readonly Dictionary<uint, Vector3> pendingCorner = new();

        [Command(Permission.WorldZoneOverrideCorner, "Mark your current position as the first corner of a new override volume.", "corner1")]
        public void HandleCorner1(ICommandContext context)
        {
            IPlayer player = context.GetTargetOrInvoker<IPlayer>();
            pendingCorner[player.Guid] = player.Position;
            context.SendMessage($"First corner recorded at ({player.Position.X:F2}, {player.Position.Y:F2}, {player.Position.Z:F2}). Move to the opposite corner of the broken pocket and use 'zoneoverride corner2 <worldZoneId>'.");
        }

        [Command(Permission.WorldZoneOverrideCorner, "Mark your current position as the second corner and create the override volume spanning both corners.", "corner2")]
        public void HandleCorner2(ICommandContext context,
            [Parameter("WorldZoneId to force for any position inside the volume.")]
            uint worldZoneId,
            [Parameter("Optional note describing this override.")]
            string note)
        {
            IPlayer player = context.GetTargetOrInvoker<IPlayer>();
            if (!pendingCorner.TryGetValue(player.Guid, out Vector3 corner0))
            {
                context.SendMessage("No first corner recorded - use 'zoneoverride corner1' first.");
                return;
            }

            if (GameTableManager.Instance.WorldZone.GetEntry(worldZoneId) == null)
            {
                context.SendMessage($"Invalid WorldZoneId {worldZoneId}!");
                return;
            }

            Singleton<IWorldZoneOverrideManager>.Instance.AddOverride((ushort)player.Map.Entry.Id, corner0, player.Position, worldZoneId, note ?? string.Empty);
            pendingCorner.Remove(player.Guid);

            context.SendMessage($"Zone override created for world {player.Map.Entry.Id}, forcing WorldZoneId {worldZoneId} within the captured volume.");
        }

        [Command(Permission.WorldZoneOverrideReload, "Reload world zone overrides from the database.", "reload")]
        public void HandleReload(ICommandContext context)
        {
            Singleton<IWorldZoneOverrideManager>.Instance.Initialise();
            context.SendMessage("Reloaded world zone overrides.");
        }
    }
}
