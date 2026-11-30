using NexusForever.Database.Character;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Challenges
{
    public interface IChallengeManager : IUpdate, IDatabaseCharacter
    {
        /// <summary>
        /// Send the challenges of the zone the player is in (and of its parent zones) that the client does not know yet, invoked when the zone of the player changes.
        /// </summary>
        void OnZoneUpdate();

        /// <summary>
        /// Start the challenge with the supplied id, invoked when the client asks for it (the start button of the challenge log, the interact key at the start location).
        /// </summary>
        void Activate(uint challengeId);

        /// <summary>
        /// Abandon the active challenge with the supplied id.
        /// </summary>
        void Abandon(uint challengeId);

        /// <summary>
        /// Count the death of the supplied <see cref="IUnitEntity"/> for the combat challenges that target a group it belongs to, starting the ones that are not active.
        /// </summary>
        void OnKill(IUnitEntity victim);

        /// <summary>
        /// Count the supplied amount for the challenge with the supplied id, starting it if it is not active, for the challenges whose progress is not a kill (the flitterflies caught).
        /// </summary>
        void AddProgress(uint challengeId, uint count);

        /// <summary>
        /// Forget everything that the player completed and ends the challenges that are active, to start over (the <c>!challenge reset</c> command, for tests).
        /// </summary>
        void Reset();

        /// <summary>
        /// Returns whether the challenge with the supplied id is active for the player.
        /// </summary>
        bool IsActive(uint challengeId);
    }
}
