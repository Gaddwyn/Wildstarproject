using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Entity
{
    /// <summary>
    /// Represents the material cost of crafting a schematic - same check-then-consume pattern as
    /// <see cref="VendorItemPurchaseCost"/>, just items only (no currency).
    /// </summary>
    public class CraftingMaterialCost
    {
        private readonly Dictionary<uint, uint> itemCost = new();

        /// <summary>
        /// Add an item cost to the material cost.
        /// </summary>
        public void AddItemCost(uint itemId, uint count)
        {
            if (itemId == 0u || count == 0u)
                return;

            if (itemCost.ContainsKey(itemId))
                itemCost[itemId] += count;
            else
                itemCost.Add(itemId, count);
        }

        /// <summary>
        /// Returns if the <see cref="IPlayer"/> has every material required.
        /// </summary>
        public bool CanAfford(IPlayer player)
        {
            foreach ((uint itemId, uint count) in itemCost)
                if (!player.Inventory.HasItemCount(itemId, count))
                    return false;

            return true;
        }

        /// <summary>
        /// Consume the material cost from the <see cref="IPlayer"/>'s inventory.
        /// </summary>
        public void Charge(IPlayer player)
        {
            foreach ((uint itemId, uint count) in itemCost)
                player.Inventory.ItemDelete(itemId, count, ItemUpdateReason.Crafting);
        }

        /// <summary>
        /// Return a previously <see cref="Charge"/>d material cost to the <see cref="IPlayer"/>'s inventory -
        /// used when a craft was validated and materials charged, but granting the output afterwards failed
        /// (eg. bags full), so the materials aren't silently destroyed.
        /// </summary>
        public void Refund(IPlayer player)
        {
            foreach ((uint itemId, uint count) in itemCost)
                player.Inventory.ItemCreate(InventoryLocation.Inventory, itemId, count, ItemUpdateReason.Crafting);
        }
    }
}
