using System.Numerics;
using NexusForever.Game.Abstract.Map;

namespace NexusForever.Game.Abstract.Entity.Movement.Generator
{
    public interface IDirectMovementGenerator : IMovementGenerator
    {
        Vector3 Begin { get; set; }
        Vector3 Final { get; set; }
        IBaseMap Map { get; set; }

        /// <summary>
        /// Whether the path ends at the edge of a ledge, where the terrain falls away too steeply to walk down, instead of crossing the drop in the air.
        /// </summary>
        bool StopAtLedge { get; set; }

        /// <summary>
        /// Whether the destination is on the terrain (and not under it, in a tunnel). A wall of terrain between the ends is then a cliff and, with <see cref="StopAtLedge"/>, the
        /// path ends at its foot instead of going through it.
        /// </summary>
        bool DestinationOnTerrain { get; set; }
    }
}