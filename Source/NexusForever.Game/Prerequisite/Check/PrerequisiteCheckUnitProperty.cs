using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compares the value of the target unit's <see cref="Property"/> specified by objectId.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.UnitProperty)]
    public class PrerequisiteCheckUnitProperty : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckUnitProperty> log;

        public PrerequisiteCheckUnitProperty(
            ILogger<PrerequisiteCheckUnitProperty> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            if (parameters.Target == null)
                return false;

            float propertyValue = parameters.Target.GetPropertyValue((Property)objectId);
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return propertyValue == value;
                case PrerequisiteComparison.NotEqual:
                    return propertyValue != value;
                case PrerequisiteComparison.GreaterThan:
                    return propertyValue > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return propertyValue >= value;
                case PrerequisiteComparison.LessThan:
                    return propertyValue < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return propertyValue <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.UnitProperty}!");
                    return false;
            }
        }
    }
}
