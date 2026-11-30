using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Crafting;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    /// <remarks>
    /// No verified cost/material requirement exists for unlocking a new rune slot - this grants it for free
    /// rather than inventing an unverifiable number, the same call made for the tradeskill additive/discovery
    /// costs earlier in this pass.
    /// </remarks>
    public class ClientCraftingRuneSlotAddHandler : IMessageHandler<IWorldSession, ClientCraftingRuneSlotAdd>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingRuneSlotAdd runeSlotAdd)
        {
            IPlayer player = session.Player;

            IItem item = player.Inventory.GetItem(runeSlotAdd.ItemGuid);
            if (item == null)
                return;

            if (runeSlotAdd.IsNotFusion && runeSlotAdd.Type == RuneType.Fusion)
                return;

            item.AddRuneSlot(runeSlotAdd.Type);
        }
    }
}
