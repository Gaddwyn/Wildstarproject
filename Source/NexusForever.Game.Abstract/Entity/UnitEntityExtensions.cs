using NexusForever.Game.Static.Combat.CrowdControl;

namespace NexusForever.Game.Abstract.Entity
{
    public static class UnitEntityExtensions
    {
        /// <summary>
        /// Returns whether the <see cref="IUnitEntity"/> is currently affected by the supplied <see cref="CCState"/>.
        /// </summary>
        public static bool HasCCState(this IUnitEntity unit, CCState state)
        {
            return unit.CrowdControlManager.GetCCStates().Contains(state);
        }
    }
}
