using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Game.Static.Crafting;
using NexusForever.Game.Static.Entity;
using NexusForever.GameTable.Model;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Shared;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IItem : IDatabaseCharacter, IDatabaseState, INetworkBuildable<Item>
    {
        uint Id { get; }
        IItemInfo Info { get; }
        Spell4BaseEntry SpellEntry { get; }
        ulong Guid { get; }
        ulong? CharacterId { get; set; }
        InventoryLocation Location { get; set; }
        InventoryLocation PreviousLocation { get; set; }
        uint BagIndex { get; set; }
        uint PreviousBagIndex { get; set; }
        uint StackCount { get; set; }
        uint Charges { get; set; }
        float Durability { get; set; }
        uint ExpirationTimeLeft { get; set; }

        // <summary>
        /// Returns the <see cref="CurrencyType"/> this <see cref="IItem"/> sells for at a vendor.
        /// </summary>
        CurrencyType GetVendorSellCurrency(byte index);

        /// <summary>
        /// Returns the amount of <see cref="CurrencyType"/> this <see cref="IItem"/> sells for at a vendor.
        /// </summary>
        uint GetVendorSellAmount(byte index);

        /// <summary>
        /// Returns the number of currently unlocked rune slots (pre-defined + dynamically added).
        /// </summary>
        uint RuneSlotCount { get; }

        /// <summary>
        /// Returns the maximum number of rune slots this item can ever have.
        /// </summary>
        uint MaxRuneSlots { get; }

        /// <summary>
        /// Returns the <see cref="RuneType"/> of the supplied slot, or null if that slot isn't unlocked.
        /// </summary>
        RuneType? GetRuneSlotType(uint slotIndex);

        /// <summary>
        /// Returns the Item2Id of the rune installed in the supplied slot, or 0 if empty/not unlocked.
        /// </summary>
        uint GetRuneSlotItem(uint slotIndex);

        /// <summary>
        /// Unlock a new rune slot of the supplied <see cref="RuneType"/>. Returns false if already at
        /// <see cref="MaxRuneSlots"/>.
        /// </summary>
        bool AddRuneSlot(RuneType type);

        /// <summary>
        /// Reroll the <see cref="RuneType"/> of an existing, empty, dynamically-added rune slot. Returns false
        /// if the slot doesn't exist, is a pre-defined slot, or already has a rune installed.
        /// </summary>
        bool RerollRuneSlot(uint slotIndex, RuneType type);

        /// <summary>
        /// Install (or clear, with itemId 0) a rune into an existing slot. Returns false if the slot doesn't exist.
        /// </summary>
        bool SetRuneSlotItem(uint slotIndex, uint runeItem2Id);
    }
}