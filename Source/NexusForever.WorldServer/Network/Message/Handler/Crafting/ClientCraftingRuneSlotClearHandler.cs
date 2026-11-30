using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    /// <remarks>
    /// No verified clear cost exists (credits or group currency), so this is free either way -
    /// <see cref="ClientCraftingRuneSlotClear.UseGroupCurrency"/> is read but not acted on.
    /// </remarks>
    public class ClientCraftingRuneSlotClearHandler : IMessageHandler<IWorldSession, ClientCraftingRuneSlotClear>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingRuneSlotClear runeSlotClear)
        {
            IPlayer player = session.Player;

            IItem item = player.Inventory.GetItem(runeSlotClear.ItemGuid);
            if (item == null)
                return;

            uint runeItem2Id = item.GetRuneSlotItem(runeSlotClear.RuneSlotIndex);
            if (runeItem2Id == 0u)
                return;

            if (!item.SetRuneSlotItem(runeSlotClear.RuneSlotIndex, 0u))
                return;

            if (runeSlotClear.RecoverRune)
                player.Inventory.ItemCreate(InventoryLocation.Inventory, runeItem2Id, 1u, ItemUpdateReason.TradeskillGlyph);
        }
    }
}
