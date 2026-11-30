using NexusForever.Game.Abstract.Entity.Creature;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IPetEntity : IWorldEntity
    {
        uint OwnerGuid { get; }

        /// <summary>
        /// Whether this pet is a Scientist path scanbot rather than a vanity pet - changes what its owner is
        /// notified of once it's added to the map (<see cref="IPathManager"/> instead of <see cref="IPlayer.VanityPetGuid"/>).
        /// </summary>
        bool IsScanBot { get; set; }

        /// <summary>
        /// Whether this scanbot is flying to a creature to scan it: it does not follow its owner until it is done.
        /// </summary>
        bool IsScanning { get; set; }

        void Initialise(IPlayer owner, ICreatureInfo creatureInfo);
    }
}
