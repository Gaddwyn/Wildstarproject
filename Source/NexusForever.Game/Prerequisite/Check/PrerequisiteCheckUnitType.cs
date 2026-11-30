using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compares the target unit's <see cref="EntityType"/> with the supplied value.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.UnitType)]
    public class PrerequisiteCheckUnitType : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckUnitType> log;

        public PrerequisiteCheckUnitType(
            ILogger<PrerequisiteCheckUnitType> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            if (parameters.Target == null)
                return false;

            bool isType = parameters.Target.Type == (EntityType)value;
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isType;
                case PrerequisiteComparison.NotEqual:
                    return !isType;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.UnitType}!");
                    return false;
            }
        }
    }
}
