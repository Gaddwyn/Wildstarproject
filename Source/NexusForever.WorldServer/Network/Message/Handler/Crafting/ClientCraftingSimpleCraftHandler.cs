using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    public class ClientCraftingSimpleCraftHandler : IMessageHandler<IWorldSession, ClientCraftingSimpleCraft>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingSimpleCraft simpleCraft)
        {
            CraftingHandler.Craft(session, simpleCraft.TradeskillSchematic2Id, simpleCraft.CraftingStationUnitId);
        }
    }
}
