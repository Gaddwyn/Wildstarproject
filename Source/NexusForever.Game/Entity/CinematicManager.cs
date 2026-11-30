using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Cinematic;
using NLog;

namespace NexusForever.Game.Entity
{
    public class CinematicManager : ICinematicManager
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        private IPlayer owner;

        private ICinematicBase currentCinematic;
        private readonly Queue<ICinematicBase> queuedCinematics = new();

        /// <summary>
        /// The <see cref="ICinematicBase"/> that is being played, null if none.
        /// </summary>
        public ICinematicBase CurrentCinematic => currentCinematic;

        /// <summary>
        /// Initialise a <see cref="ICinematicManager"/> for this <see cref="IPlayer"/>.
        /// </summary>
        public CinematicManager(IPlayer player)
        {
            owner = player;
        }

        /// <summary>
        /// Queue a <see cref="ICinematicBase"/> to be played.
        /// </summary>
        public void QueueCinematic(ICinematicBase cinematic)
        {
            queuedCinematics.Enqueue(cinematic);
            if (currentCinematic == null && queuedCinematics.Count >= 1u)
                PlayQueuedCinematic();
        }

        /// <summary>
        /// Play the next queued <see cref="ICinematicBase"/>.
        /// </summary>
        private void PlayQueuedCinematic()
        {
            if (queuedCinematics.Count == 0)
                return;

            ICinematicBase cinematic = queuedCinematics.Dequeue();
            currentCinematic = cinematic;
            currentCinematic.StartPlayback(owner);

            // entities that are hidden while a cinematic plays leave the player's view now
            owner.VisibilityUpdate();
        }

        /// <summary>
        /// Handle the <see cref="CinematicState"/> the Client sent back. Only to be called from Client Handlers.
        /// </summary>
        public void HandleClientCinematicState(CinematicState cinematicState)
        {
            log.Trace($"Received cinematic state {cinematicState} for cinematic {currentCinematic?.CinematicId} (character {owner.CharacterId}).");

            switch (cinematicState)
            {
                case CinematicState.Initalising:
                    // Cast Spell: Generic - Cinematic Player State - Tier 1 (Spell4 ID: 49887)
                    // Make the Player invisible/immune from aggro
                    break;
                case CinematicState.Finishing:
                    // End Cinematic Player State spell
                    // Make the Player visible/remove immunity
                    break;
                case CinematicState.Ended:
                {
                    // Player is back in the world. Continue any scripts that may've been paused.
                    owner.Map?.PublicEventManager.OnCinematicFinish(owner, currentCinematic.CinematicId);

                    ICinematicBase ended = currentCinematic;
                    currentCinematic = null;

                    try
                    {
                        ended.OnEnded?.Invoke(owner);
                    }
                    catch (Exception ex)
                    {
                        log.Error(ex, $"Cinematic {ended.CinematicId} end callback failed (character {owner.CharacterId}).");
                    }

                    // entities that are hidden while a cinematic plays are shown again (a quest that the callback moved on has already refreshed this)
                    owner.VisibilityUpdate();

                    PlayQueuedCinematic();
                    break;
                }
            }
        }
    }
}
