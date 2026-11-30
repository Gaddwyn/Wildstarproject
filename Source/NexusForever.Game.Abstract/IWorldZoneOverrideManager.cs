using System.Numerics;

namespace NexusForever.Game.Abstract
{
    /// <summary>
    /// Manual overrides for WorldZoneId resolution in pockets where the game's terrain zone data has no
    /// coverage at all - eg. an interior/underground space reusing the same X/Z footprint as an outdoor area
    /// above it, which the 2D-only terrain-cell zone lookup structurally cannot distinguish.
    /// </summary>
    public interface IWorldZoneOverrideManager
    {
        void Initialise();

        /// <summary>
        /// Return a WorldZoneId override for the supplied world and position, if any.
        /// </summary>
        uint? GetOverride(ushort worldId, Vector3 position);

        /// <summary>
        /// Persist a new override volume spanning the two supplied corners and reload the in-memory cache.
        /// </summary>
        void AddOverride(ushort worldId, Vector3 corner0, Vector3 corner1, uint worldZoneId, string note);
    }
}
