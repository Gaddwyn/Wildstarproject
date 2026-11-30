using NexusForever.Network.Message;

namespace NexusForever.Network.World.Message.Model
{
    [Message(GameMessageOpcode.ClientPurchaseFlightPathTakeShuttle)]
    public class ClientPurchaseFlightPathTakeShuttle : IReadable
    {
        public uint[] TaxiRouteId { get; private set; } // When array length is 1, the value is a TaxiRouteId for TakeShuttle 

        public void Read(GamePacketReader reader)
        {
            // the values are TaxiRoute ids in order, not TaxiNode ids; the array was never allocated, the first read threw
            uint count = reader.ReadUInt();
            TaxiRouteId = new uint[Math.Min(count, 64u)];
            for (uint i = 0; i < count; i++)
            {
                uint id = reader.ReadUInt();
                if (i < TaxiRouteId.Length)
                    TaxiRouteId[i] = id;
            }
        }
    }
}
