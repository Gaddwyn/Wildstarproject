using NexusForever.Game.Abstract.Entity;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The Dominion shuttles of the cinematic of the departure from Camp Icefury (20990 and 20991, "[PH] Icestalker Cruiser - Flavor - Q3963"): creatures that the cinematic summons at the pads and
    /// flies away on the splines of the flights, that only the player that watches it sees (the shuttles of the camp are the platforms of the sniff, and they stay in the world).
    /// </summary>
    /// <remarks>
    /// The cinematic manager refreshes the visibility of the player when a cinematic starts and when it ends (the same rule as <see cref="NexusForever.Script.Alizar.EverstarGrove.RefugeAftermathVisibilityEntityScript"/>).
    /// </remarks>
    [ScriptFilterCreatureId(20990, 20991)]
    public class ShuttleDepartureVisibilityEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        /// <summary>
        /// "GC005".
        /// </summary>
        private const ushort ShuttlesDepartureCinematicId = 5;

        public void OnLoad(IWorldEntity owner)
        {
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            return gridEntity is IPlayer player
                && player.CinematicManager.CurrentCinematic?.CinematicId == ShuttlesDepartureCinematicId;
        }
    }
}
