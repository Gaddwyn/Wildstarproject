using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;

namespace NexusForever.Game.Abstract.Guild
{
    /// <summary>
    /// Manages the 10 bank tabs and shared money balance for a <see cref="IGuild"/>.
    /// </summary>
    public interface IGuildBank
    {
        /// <summary>
        /// Populate this <see cref="IGuildBank"/> from an existing database model.
        /// </summary>
        void Initialise(GuildModel model);

        /// <summary>
        /// Number of tabs available in this <see cref="IGuildBank"/>.
        /// </summary>
        byte TabCount { get; }

        ulong Money { get; }

        /// <summary>
        /// Returns whether or not <see cref="Money"/> has changed since the last save.
        /// </summary>
        /// <remarks>
        /// Money is persisted as part of the owning guild's own data row rather than by <see cref="Save"/>,
        /// to avoid attaching the same database row to the save context twice in one cycle.
        /// </remarks>
        bool IsMoneyDirty { get; }

        void ClearMoneyDirty();

        string GetTabName(byte tabIndex);

        /// <summary>
        /// Rename the supplied bank tab.
        /// </summary>
        void RenameTab(byte tabIndex, string name);

        /// <summary>
        /// Deposit the supplied amount of money into this <see cref="IGuildBank"/>.
        /// </summary>
        void DepositMoney(ulong amount);

        /// <summary>
        /// Attempt to withdraw the supplied amount of money from this <see cref="IGuildBank"/>, returns false if there isn't enough.
        /// </summary>
        bool TryWithdrawMoney(ulong amount);

        /// <summary>
        /// Return all <see cref="IGuildBankItem"/>'s stored in the supplied tab.
        /// </summary>
        IEnumerable<IGuildBankItem> GetTabItems(byte tabIndex);

        /// <summary>
        /// Return the <see cref="IGuildBankItem"/> with the supplied guid, if it exists.
        /// </summary>
        IGuildBankItem GetItem(ulong itemGuid);

        /// <summary>
        /// Return the first unused bag index in the supplied tab, or null if the tab is full.
        /// </summary>
        uint? GetFirstFreeBagIndex(byte tabIndex);

        /// <summary>
        /// Create and store a new <see cref="IGuildBankItem"/> in the supplied tab and bag index.
        /// </summary>
        IGuildBankItem AddItem(byte tabIndex, uint bagIndex, uint itemId, uint stackCount, uint charges, float durability);

        /// <summary>
        /// Remove the supplied <see cref="IGuildBankItem"/> from this <see cref="IGuildBank"/>.
        /// </summary>
        void RemoveItem(IGuildBankItem item);

        void Save(CharacterContext context);
    }
}
