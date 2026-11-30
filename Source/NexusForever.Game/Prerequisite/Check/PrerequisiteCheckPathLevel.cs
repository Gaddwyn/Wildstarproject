using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.PathLevel)]
    public class PrerequisiteCheckPathLevel : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckPathLevel> log;

        public PrerequisiteCheckPathLevel(
            ILogger<PrerequisiteCheckPathLevel> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            uint level = player.PathManager.GetCurrentLevel();
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return level == value;
                case PrerequisiteComparison.NotEqual:
                    return level != value;
                case PrerequisiteComparison.GreaterThan:
                    return level > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return level >= value;
                case PrerequisiteComparison.LessThan:
                    return level < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return level <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.PathLevel}!");
                    return false;
            }
        }
    }
}
