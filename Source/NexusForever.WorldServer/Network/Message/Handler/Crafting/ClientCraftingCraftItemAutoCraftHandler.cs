using System;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    public class ClientCraftingCraftItemAutoCraftHandler : IMessageHandler<IWorldSession, ClientCraftingCraftItemAutoCraft>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingCraftItemAutoCraft autoCraft)
        {
            IPlayer player = session.Player;

            uint count = Math.Max(1u, autoCraft.SchematicCount);

            // the same fixed catalyst is applied to every craft in the batch, one consumed per successful
            // craft - make sure there's enough for the whole run before starting rather than partway through
            if (autoCraft.CatalystItem2Id != 0u && !player.Inventory.HasItemCount(autoCraft.CatalystItem2Id, count))
            {
                CraftingHandler.Fail(player);
                return;
            }

            for (uint i = 0; i < count; i++)
            {
                if (autoCraft.CatalystItem2Id != 0u)
                    player.Inventory.ItemDelete(autoCraft.CatalystItem2Id, 1u, ItemUpdateReason.Crafting);

                if (!CraftingHandler.Craft(session, autoCraft.TradeskillSchematic2Id, autoCraft.CraftingStationUnitId))
                    break;
            }
        }
    }
}
