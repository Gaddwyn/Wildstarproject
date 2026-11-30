using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    public class ClientCraftingRuneInstallHandler : IMessageHandler<IWorldSession, ClientCraftingRuneInstall>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingRuneInstall runeInstall)
        {
            IPlayer player = session.Player;

            IItem item = player.Inventory.GetItem(runeInstall.ItemGuid);
            if (item == null)
                return;

            for (uint slotIndex = 0; slotIndex < runeInstall.RuneSlotItem2Id.Length; slotIndex++)
            {
                if (item.GetRuneSlotType(slotIndex) == null)
                    continue;

                uint newRuneItem2Id = runeInstall.RuneSlotItem2Id[slotIndex];
                uint previousRuneItem2Id = item.GetRuneSlotItem(slotIndex);
                if (newRuneItem2Id == previousRuneItem2Id)
                    continue;

                if (newRuneItem2Id != 0u)
                {
                    if (!player.Inventory.HasItemCount(newRuneItem2Id, 1u))
                        continue;

                    player.Inventory.ItemDelete(newRuneItem2Id, 1u, ItemUpdateReason.TradeskillGlyph);
                }

                if (!item.SetRuneSlotItem(slotIndex, newRuneItem2Id))
                    continue;

                // give back whatever was previously socketed rather than destroy it
                if (previousRuneItem2Id != 0u)
                    player.Inventory.ItemCreate(InventoryLocation.Inventory, previousRuneItem2Id, 1u, ItemUpdateReason.TradeskillGlyph);
            }
        }
    }
}
