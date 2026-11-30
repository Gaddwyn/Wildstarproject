using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    /// <summary>
    /// Handles placing an additive (+ optional catalyst) at a crafting station, accumulating a position on
    /// that tradeskill's discovery graph and revealing a new schematic once it lands close enough to one.
    /// </summary>
    /// <remarks>
    /// The exact accumulation/threshold formula isn't verified against any real client data - this sums each
    /// additive's raw VectorX/VectorY (ignoring the catalyst's own modifier fields, whose semantics aren't
    /// confirmed either) and reveals the nearest undiscovered, tier-eligible schematic once within its
    /// DiscoverableRadius. Hot/cold/direction feedback while still searching is left to the client, which has
    /// its own copy of TradeskillSchematic2.tbl to compute that from the DiscoveryCoordinates we report back.
    /// </remarks>
    public class ClientCraftingAdditiveHandler : IMessageHandler<IWorldSession, ClientCraftingAdditive>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingAdditive additive)
        {
            IPlayer player = session.Player;

            Item2Entry additiveItemEntry = GameTableManager.Instance.Item.GetEntry(additive.AdditiveItem2Id);
            TradeskillAdditiveEntry additiveEntry = additiveItemEntry != null
                ? GameTableManager.Instance.TradeskillAdditive.GetEntry(additiveItemEntry.TradeskillAdditiveId)
                : null;
            if (additiveEntry == null)
            {
                CraftingHandler.Fail(player);
                return;
            }

            var tradeskill = (TradeskillType)additiveEntry.TradeSkillId;

            if (player.Map?.GetEntity<INonPlayerEntity>(additive.CraftingStationUnitId) is not INonPlayerEntity station
                || !station.TradeskillStationId.ServesTradeskill(tradeskill))
            {
                CraftingHandler.Fail(player);
                return;
            }

            IPlayerTradeskillEntry tradeskillEntry = player.TradeskillManager.FirstOrDefault(t => t.TradeskillId == tradeskill);
            if (tradeskillEntry == null)
            {
                CraftingHandler.Fail(player);
                return;
            }

            if (!player.Inventory.HasItemCount(additive.AdditiveItem2Id, 1u)
                || (additive.CatalystItem2Id != 0u && !player.Inventory.HasItemCount(additive.CatalystItem2Id, 1u)))
            {
                CraftingHandler.Fail(player);
                return;
            }

            // switching tradeskill/station mid-session restarts the accumulated position rather than mixing
            // vectors from two unrelated discovery graphs
            if (player.CraftingTradeskill != tradeskill)
            {
                player.CraftingTradeskill    = tradeskill;
                player.CraftingVector        = Vector2.Zero;
                player.CraftingAdditiveCount = 0u;
            }

            player.Inventory.ItemDelete(additive.AdditiveItem2Id, 1u, ItemUpdateReason.TradeskillAdditiveCost);
            if (additive.CatalystItem2Id != 0u)
                player.Inventory.ItemDelete(additive.CatalystItem2Id, 1u, ItemUpdateReason.TradeskillAdditiveCost);

            player.CraftingVector += new Vector2(additiveEntry.VectorX, additiveEntry.VectorY);
            player.CraftingAdditiveCount++;

            TradeskillSchematic2Entry discovered = GameTableManager.Instance.TradeskillSchematic2.Entries
                .Where(e => e.TradeSkillId == (uint)tradeskill && e.Tier <= tradeskillEntry.Tier)
                .Where(e => !player.TradeskillManager.HasSchematic(e.Id))
                .Select(e => new { Entry = e, Distance = Vector2.Distance(player.CraftingVector, new Vector2(e.VectorX, e.VectorY)) })
                .Where(x => x.Entry.DiscoverableRadius <= 0f || x.Distance <= x.Entry.DiscoverableRadius)
                .OrderBy(x => x.Distance)
                .Select(x => x.Entry)
                .FirstOrDefault();

            if (discovered != null)
            {
                player.TradeskillManager.LearnSchematic(discovered.Id, player.CraftingVector);

                session.EnqueueMessageEncrypted(new ServerCraftingFinish
                {
                    Pass                          = true,
                    TradeskillSchematic2IdCrafted = discovered.Id,
                    HotOrCold                     = CraftingDiscovery.Success,
                    Direction                     = CraftingDirection.None
                });

                player.CraftingTradeskill    = null;
                player.CraftingVector        = Vector2.Zero;
                player.CraftingAdditiveCount = 0u;
                return;
            }

            session.EnqueueMessageEncrypted(new ServerCraftingCurrentCraft
            {
                AdditiveCount        = player.CraftingAdditiveCount,
                DiscoveryCoordinates = player.CraftingVector
            });
        }
    }
}
