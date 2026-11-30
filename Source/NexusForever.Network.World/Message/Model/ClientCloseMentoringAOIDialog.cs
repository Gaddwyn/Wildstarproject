using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Shared;

namespace NexusForever.Network.World.Message.Model
{
    [Message(GameMessageOpcode.ClientCloseMentoringAOIDialog)]
    public class ClientCloseMentoringAOIDialog : IReadable
    {
        public ulong GroupId { get; private set; }
        public Identity Identity { get; private set; } = new Identity(); // Identity of player that closed the dialog

        public void Read(GamePacketReader reader)
        {
            GroupId = reader.ReadULong();
            Identity.Read(reader);
        }
    }
}
