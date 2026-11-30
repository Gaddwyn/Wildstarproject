using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Crafting;

namespace NexusForever.WorldServer.Network.Message.Handler.Crafting
{
    public class ClientCraftingComplexCraftHandler : IMessageHandler<IWorldSession, ClientCraftingComplexCraft>
    {
        public void HandleMessage(IWorldSession session, ClientCraftingComplexCraft complexCraft)
        {
            // TODO: CraftStats.CircuitComplete (the circuit minigame's completion score, meant to drive
            // crit/fail quality tiers) can't be trusted yet - CraftStats.Read() packs 5 stat bytes + 2 more
            // bytes + a 4-byte CircuitComplete into a single 8-byte ulong, which is 11 bytes into an 8-byte
            // field - it always reads back as 0 regardless of what the real client sent. Every successful
            // complex craft resolves as a plain pass for now via the same pipeline as a simple craft;
            // Item2IdOutputCrit/Item2IdOutputFail stay unreachable until the real CraftStats bit layout is
            // verified (eg. via a packet capture).
            CraftingHandler.Craft(session, complexCraft.TradeskillSchematic2Id, complexCraft.CraftingStationUnitId);
        }
    }
}
