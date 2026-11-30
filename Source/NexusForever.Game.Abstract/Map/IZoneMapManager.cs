using System.Numerics;
using NexusForever.Database.Character;
using NexusForever.Game.Abstract.Entity;

namespace NexusForever.Game.Abstract.Map
{
    public interface IZoneMapManager : IDatabaseCharacter
    {
        void SendInitialPackets();
        void SendZoneMaps();

        /// <summary>
        /// Return the <see cref="IZoneMap"/> of the supplied <see cref="NexusForever.GameTable.Model.MapZoneEntry"/> id, null if the player has not been in it yet.
        /// </summary>
        IZoneMap GetZoneMap(ushort zoneMapId);

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> moves to a new <see cref="Vector3"/>.
        /// </summary>
        void OnRelocate(Vector3 vector);

        /// <summary>
        /// Invoked when <see cref="IPlayer"/> moves to a new zone.
        /// </summary>
        void OnZoneUpdate();

        /// <summary>
        /// Reveal the part of the map of the current zone around the supplied position, without the player having to go there: what an Explorer
        /// uncovers by completing a discovery or a mission.
        /// </summary>
        void RevealAt(Vector3 position);
    }
}