using NexusForever.Database.Character;
using NetworkItem = NexusForever.Network.World.Message.Model.Shared.Item;

namespace NexusForever.Game.Abstract.Guild
{
    /// <summary>
    /// A single item stored in a <see cref="IGuildBank"/> tab.
    /// </summary>
    public interface IGuildBankItem
    {
        ulong Guid { get; }
        byte TabIndex { get; }
        uint BagIndex { get; set; }
        uint ItemId { get; }
        uint StackCount { get; set; }
        uint Charges { get; }
        float Durability { get; }

        bool PendingCreate { get; }
        bool PendingDelete { get; }

        /// <summary>
        /// Enqueue this <see cref="IGuildBankItem"/> to be deleted from the database.
        /// </summary>
        void EnqueueDelete();

        void Save(CharacterContext context);

        /// <summary>
        /// Return a network representation of this <see cref="IGuildBankItem"/> for use in a guild bank related packet.
        /// </summary>
        NetworkItem Build();
    }
}
