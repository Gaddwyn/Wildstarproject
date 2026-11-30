using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Trade;
using NexusForever.Network.World.Message.Model;

namespace NexusForever.Game.Abstract.Trade
{
    /// <summary>
    /// Represents a player-to-player trade between two <see cref="IPlayer"/>'s.
    /// </summary>
    public interface ITrade
    {
        IPlayer Initiator { get; }
        IPlayer Target { get; }
        TradeState State { get; }

        bool IsParticipant(IPlayer player);

        void Accept(IPlayer player);
        void Decline(IPlayer player);

        /// <summary>
        /// Cancel the trade for whatever reason, notifying both participants.
        /// </summary>
        void Cancel(IPlayer player, ServerP2PTradeResult.P2PTradeResult reason);

        void AddItem(IPlayer player, ulong itemGuid);
        void RemoveItem(IPlayer player, ulong itemGuid);
        void SetMoney(IPlayer player, ulong credits);

        /// <summary>
        /// Toggle whether <paramref name="player"/> has committed to the trade as currently offered.
        /// </summary>
        void Commit(IPlayer player);

        /// <summary>
        /// Invoked when a participant leaves the map (logout, teleport, disconnect) while this <see cref="ITrade"/> is unresolved.
        /// </summary>
        void OnParticipantRemoved(IPlayer player);
    }
}
