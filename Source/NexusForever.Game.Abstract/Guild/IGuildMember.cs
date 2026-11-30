using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Network.Message;
using NexusForever.Network.World.Message.Model.Guild;

namespace NexusForever.Game.Abstract.Guild
{
    public interface IGuildMember : IDatabaseCharacter, IDatabaseState, INetworkBuildable<GuildMember>
    {
        IGuildBase Guild { get; }
        public Identity PlayerIdentity { get; }
        public ulong CharacterId { get => PlayerIdentity.Id; }
        IGuildRank Rank { get; set; }
        string Note { get; set; }
        int CommunityPlotReservation { get; set; }

        /// <summary>
        /// Returns the total guild bank money this member has withdrawn since the last daily reset.
        /// </summary>
        ulong BankMoneyWithdrawnToday { get; }

        /// <summary>
        /// Record a guild bank money withdrawal of <paramref name="amount"/> against today's rolling total,
        /// resetting the daily counters first if the day has changed since the last recorded withdrawal.
        /// </summary>
        void RecordBankMoneyWithdrawal(ulong amount);

        /// <summary>
        /// Record a guild bank item withdrawal from the supplied bank tab against today's rolling counters,
        /// resetting the daily counters first if the day has changed since the last recorded withdrawal.
        /// </summary>
        void RecordBankTabWithdrawal(byte tabIndex);

        /// <summary>
        /// Build a <see cref="GuildWithdrawlInfo"/> reflecting this member's current daily withdrawal totals.
        /// </summary>
        GuildWithdrawlInfo BuildWithdrawlInfo();
    }
}