using System.Numerics;
using NexusForever.Game.Abstract.Entity.Creature;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ITaxiEntity : IVehicleEntity
    {
        /// <summary>
        /// Initialise a server-driven taxi shuttle at the supplied position/rotation - unlike other
        /// <see cref="IVehicleEntity"/> usages, a taxi has no pilot seat, so it never enters spawn under player control.
        /// </summary>
        void Initialise(ICreatureInfo creatureInfo, uint vehicleId, Vector3 position, Vector3 rotation);

        /// <summary>
        /// Initialise a server-driven taxi shuttle at the supplied position/rotation, launching a flight to
        /// <paramref name="destination"/> once added to the map.
        /// </summary>
        void Initialise(ICreatureInfo creatureInfo, uint vehicleId, Vector3 position, Vector3 rotation, Vector3 destination);

        /// <summary>
        /// Whether this shuttle is still mid-flight - the client sends a disembark request the instant it
        /// boards a <see cref="Static.Entity.EntityType.Mount"/>-reported vehicle it didn't summon itself
        /// (confirmed live: fires within ~60ms of boarding, before any real travel could happen), so this is
        /// checked to reject that premature disembark and let the flight actually complete.
        /// </summary>
        bool IsFlying { get; }
    }
}
