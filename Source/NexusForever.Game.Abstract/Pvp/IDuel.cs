using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Pvp;

namespace NexusForever.Game.Abstract.Pvp
{
    /// <summary>
    /// Represents a duel between two <see cref="IPlayer"/>'s, from challenge through to a finished result.
    /// </summary>
    public interface IDuel
    {
        IPlayer Challenger { get; }
        IPlayer Opponent { get; }
        DuelState State { get; }

        bool IsParticipant(IPlayer player);

        /// <summary>
        /// Return the other participant of this <see cref="IDuel"/> relative to <paramref name="player"/>.
        /// </summary>
        IPlayer GetOpponentOf(IPlayer player);

        void Update(double lastTick);

        /// <summary>
        /// Invoked when the challenged <see cref="IPlayer"/> accepts the duel request.
        /// </summary>
        void Accept(IPlayer player);

        /// <summary>
        /// Invoked when the challenged <see cref="IPlayer"/> declines the duel request.
        /// </summary>
        void Decline(IPlayer player);

        /// <summary>
        /// Invoked when a participant forfeits an in-progress duel.
        /// </summary>
        void Forfeit(IPlayer player);

        /// <summary>
        /// Invoked when a participant would otherwise die as a result of duel combat.
        /// </summary>
        void OnParticipantDefeated(IPlayer loser);

        /// <summary>
        /// Invoked when a participant leaves the map (logout, teleport, disconnect) while this <see cref="IDuel"/> is unresolved.
        /// </summary>
        void OnParticipantRemoved(IPlayer player);
    }
}
