using NexusForever.Game.Abstract.Achievement;
using NexusForever.Game.Abstract.Entity;
using NetworkItemLocation = NexusForever.Network.World.Message.Model.Shared.ItemLocation;

namespace NexusForever.Game.Abstract.Guild
{
    public interface IGuild : IGuildBase
    {
        IGuildStandard Standard { get; }
        IGuildAchievementManager AchievementManager { get; }
        IGuildBank Bank { get; }
        string MessageOfTheDay { get; set; }
        string AdditionalInfo { get; set; }

        /// <summary>
        /// Create a new <see cref="IGuild"/> using the supplied parameters.
        /// </summary>
        void Initialise(string name, string leaderRankName, string councilRankName, string memberRankName, IGuildStandard standard);

        /// <summary>
        /// Set if taxes are enabled for <see cref="IGuild"/>.
        /// </summary>
        void SetTaxes(bool enabled);

        /// <summary>
        /// Send the contents of the supplied bank tab to <paramref name="player"/>.
        /// </summary>
        void SendBankTabInventory(IPlayer player, byte tabIndex);

        /// <summary>
        /// Handle a deposit (negative amount) or withdrawal (positive amount) of guild bank money.
        /// </summary>
        void HandleBankMoneyTransaction(IPlayer player, long amount);

        /// <summary>
        /// Handle a transfer of a single item between a player's inventory and this guild's bank, or between two bank tabs.
        /// </summary>
        void HandleBankItemTransaction(IPlayer player, ulong sourceItemGuid, NetworkItemLocation source, NetworkItemLocation destination, bool useFirstFreeSlot = false);
    }
}