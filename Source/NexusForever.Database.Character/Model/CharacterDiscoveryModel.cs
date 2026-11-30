using System;

namespace NexusForever.Database.Character.Model
{
    /// <summary>
    /// A "Discovery" of the world that a character uncovered: the world, the creature and the position (in tenths of a unit) identify it.
    /// </summary>
    public class CharacterDiscoveryModel
    {
        public ulong Id { get; set; }
        public ushort WorldId { get; set; }
        public uint CreatureId { get; set; }
        public int PositionX { get; set; }
        public int PositionZ { get; set; }

        /// <summary>
        /// When the discovery comes back for the character, null when it never does.
        /// </summary>
        public DateTime? ExpiresAt { get; set; }

        public CharacterModel Character { get; set; }
    }
}
