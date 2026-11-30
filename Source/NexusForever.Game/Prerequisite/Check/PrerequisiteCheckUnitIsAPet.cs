using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the target unit's <see cref="EntityType"/> is Pet or EsperPet.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.UnitIsAPet)]
    public class PrerequisiteCheckUnitIsAPet : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckUnitIsAPet> log;

        public PrerequisiteCheckUnitIsAPet(
            ILogger<PrerequisiteCheckUnitIsAPet> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isPet = parameters.Target?.Type is EntityType.Pet or EntityType.EsperPet;
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isPet;
                case PrerequisiteComparison.NotEqual:
                    return !isPet;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.UnitIsAPet}!");
                    return false;
            }
        }
    }
}
