using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    /// <remarks>
    /// The real client most likely rolls the new type client-side against a weighted table
    /// (ItemRuneSlotRandomizationEntry) and tells us the result - that weighting isn't verified/wired up here,
    /// so the requested <see cref="NexusForever.Game.Static.Crafting.RuneType"/> is just honoured directly.
    /// </remarks>
    public class ClientCraftingRuneSlotRerollHandler : IMessageHandler<IWorldSession, ClientCraftingRuneSlotReroll>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingRuneSlotReroll runeSlotReroll)
        {
            IPlayer player = session.Player;

            IItem item = player.Inventory.GetItem(runeSlotReroll.ItemGuid);
            if (item == null)
                return;

            item.RerollRuneSlot(runeSlotReroll.SlotIndex, runeSlotReroll.Type);
        }
    }
}
