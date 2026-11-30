using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Static.Cinematic;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ICinematicManager
    {
        /// <summary>
        /// The <see cref="ICinematicBase"/> that is being played, null if none. The visibility of an entity can depend on it (see CanSeeMe scripts), it is
        /// refreshed whenever a cinematic starts and ends.
        /// </summary>
        ICinematicBase CurrentCinematic { get; }

        /// <summary>
        /// Queue a <see cref="ICinematicBase"/> to be played.
        /// </summary>
        void QueueCinematic(ICinematicBase cinematic);

        /// <summary>
        /// Handle the <see cref="CinematicState"/> the Client sent back. Only to be called from Client Handlers.
        /// </summary>
        void HandleClientCinematicState(CinematicState cinematicState);
    }
}