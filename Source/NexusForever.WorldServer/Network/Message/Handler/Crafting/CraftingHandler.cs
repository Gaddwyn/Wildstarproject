using System.Linq;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model.Crafting;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    /// <summary>
    /// Shared validate/consume/grant pipeline for simple and complex crafts - the two only differ in the
    /// incoming message shape (complex carries a CraftStats circuit result on top), not in what happens once
    /// the schematic/station/materials have been validated.
    /// </summary>
    internal static class CraftingHandler
    {
        /// <summary>
        /// Validate, consume materials for, and grant the output of a single craft. Returns whether it
        /// succeeded, so callers doing multiple crafts in a row (auto-craft) know when to stop.
        /// </summary>
        public static bool Craft(IWorldSession session, uint tradeskillSchematic2Id, uint craftingStationUnitId)
        {
            IPlayer player = session.Player;

            TradeskillSchematic2Entry schematicEntry = GameTableManager.Instance.TradeskillSchematic2.GetEntry(tradeskillSchematic2Id);
            if (schematicEntry == null || !player.TradeskillManager.HasSchematic(schematicEntry.Id))
            {
                Fail(player);
                return false;
            }

            if (player.Map?.GetEntity<INonPlayerEntity>(craftingStationUnitId) is not INonPlayerEntity station
                || !station.TradeskillStationId.ServesTradeskill((TradeskillType)schematicEntry.TradeSkillId))
            {
                Fail(player);
                return false;
            }

            CraftingMaterialCost materialCost = BuildMaterialCost(schematicEntry);
            if (!materialCost.CanAfford(player))
            {
                Fail(player);
                return false;
            }

            materialCost.Charge(player);

            uint outputCount = schematicEntry.OutputCount > 0u ? schematicEntry.OutputCount : 1u;
            uint notGranted = player.Inventory.ItemCreate(InventoryLocation.Inventory, schematicEntry.Item2IdOutput, outputCount, ItemUpdateReason.Crafting);
            if (notGranted > 0u)
            {
                // couldn't fit the output (bags full) - undo the material charge rather than destroy them
                materialCost.Refund(player);
                Fail(player);
                return false;
            }

            uint earnedXp = GrantCraftXp(player, schematicEntry);

            player.QuestManager.ObjectiveUpdate(QuestObjectiveType.CraftSchematic, schematicEntry.Id, outputCount);

            session.EnqueueMessageEncrypted(new ServerCraftingFinish
            {
                Pass                          = true,
                TradeskillSchematic2IdCrafted  = schematicEntry.Id,
                Item2IdCrafted                 = schematicEntry.Item2IdOutput,
                HotOrCold                      = CraftingDiscovery.Success,
                Direction                      = CraftingDirection.None,
                EarnedXp                       = earnedXp
            });

            return true;
        }

        private static CraftingMaterialCost BuildMaterialCost(TradeskillSchematic2Entry schematicEntry)
        {
            var cost = new CraftingMaterialCost();
            cost.AddItemCost(schematicEntry.Item2IdMaterial00, schematicEntry.MaterialCost00);
            cost.AddItemCost(schematicEntry.Item2IdMaterial01, schematicEntry.MaterialCost01);
            cost.AddItemCost(schematicEntry.Item2IdMaterial02, schematicEntry.MaterialCost02);
            cost.AddItemCost(schematicEntry.Item2IdMaterial03, schematicEntry.MaterialCost03);
            cost.AddItemCost(schematicEntry.Item2IdMaterial04, schematicEntry.MaterialCost04);
            return cost;
        }

        private static uint GrantCraftXp(IPlayer player, TradeskillSchematic2Entry schematicEntry)
        {
            IPlayerTradeskillEntry tradeskillEntry = player.TradeskillManager
                .FirstOrDefault(t => t.TradeskillId == (TradeskillType)schematicEntry.TradeSkillId);
            if (tradeskillEntry == null)
                return 0u;

            TradeskillTierEntry tierEntry = GameTableManager.Instance.TradeskillTier.Entries
                .FirstOrDefault(t => t.TradeSkillId == schematicEntry.TradeSkillId && t.Tier == tradeskillEntry.Tier);
            if (tierEntry == null)
                return 0u;

            tradeskillEntry.Xp += tierEntry.CraftXp;
            return tierEntry.CraftXp;
        }

        public static void Fail(IPlayer player)
        {
            player.Session.EnqueueMessageEncrypted(new ServerCraftingFinish
            {
                Pass = false
            });
        }
    }
}
