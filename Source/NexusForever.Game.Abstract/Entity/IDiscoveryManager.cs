using NexusForever.Database.Character;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IDiscoveryManager : IDatabaseCharacter
    {
        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        void Update(double lastTick);

        /// <summary>
        /// Returns whether the supplied <see cref="IWorldEntity"/> is a "Discovery" of the world, a glowing spot that the player reveals with a short cast.
        /// </summary>
        bool IsDiscovery(IWorldEntity entity);

        /// <summary>
        /// Returns whether this character took the supplied entity and it has not come back yet: it is not shown to them.
        /// </summary>
        bool HasUncovered(IWorldEntity entity);

        /// <summary>
        /// Mark the supplied entity as taken by this character, it is no longer shown to them.
        /// </summary>
        /// <remarks>
        /// A "Discovery" comes back after a while, anything else that is taken (the Explorer Trailblazing flags) never does.
        /// </remarks>
        void Uncover(IWorldEntity entity);

        /// <summary>
        /// Mark the supplied entity as taken by this character, it comes back to them after the supplied time (the flitterflies of the Everstar Grove).
        /// </summary>
        void Uncover(IWorldEntity entity, TimeSpan respawn);

        /// <summary>
        /// Returns whether this character, as a Scientist, already scanned the supplied entity.
        /// </summary>
        bool HasScanned(IWorldEntity entity);

        /// <summary>
        /// Mark the supplied entity as scanned by this character, it stays shown to them.
        /// </summary>
        void MarkScanned(IWorldEntity entity);

        /// <summary>
        /// Return how many entities of the supplied creatures this character scanned.
        /// </summary>
        int CountScanned(IReadOnlyCollection<uint> creatureIds);
    }
}
