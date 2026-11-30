using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the target unit is the player's own unit.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.UnitIsPlayersUnit)]
    public class PrerequisiteCheckUnitIsPlayersUnit : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckUnitIsPlayersUnit> log;

        public PrerequisiteCheckUnitIsPlayersUnit(
            ILogger<PrerequisiteCheckUnitIsPlayersUnit> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isPlayersUnit = parameters.Target?.Guid == player.Guid;
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isPlayersUnit;
                case PrerequisiteComparison.NotEqual:
                    return !isPlayersUnit;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.UnitIsPlayersUnit}!");
                    return false;
            }
        }
    }
}
