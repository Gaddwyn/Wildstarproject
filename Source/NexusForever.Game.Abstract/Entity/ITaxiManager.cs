using NexusForever.Database.Character;

namespace NexusForever.Game.Abstract.Entity
{
    public interface ITaxiManager : IDatabaseCharacter
    {
        /// <summary>
        /// Returns whether the supplied TaxiNode id has been discovered by this character.
        /// </summary>
        bool IsDiscovered(uint taxiNodeId);

        /// <summary>
        /// Mark the supplied TaxiNode id as discovered for this character and send it to the client.
        /// </summary>
        void Discover(uint taxiNodeId);

        /// <summary>
        /// Send the TaxiNodes that this character discovered to the client.
        /// </summary>
        void SendInitialPackets();
    }
}
