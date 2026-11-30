using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compares the total count of completed path missions in the PathEpisode specified by objectId (PathEpisodeId).
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.PathMissionCount)]
    public class PrerequisiteCheckPathMissionCount : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckPathMissionCount> log;

        public PrerequisiteCheckPathMissionCount(
            ILogger<PrerequisiteCheckPathMissionCount> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            uint count = player.PathManager.GetCompletedMissionCount(objectId);
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return count == value;
                case PrerequisiteComparison.NotEqual:
                    return count != value;
                case PrerequisiteComparison.GreaterThan:
                    return count > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return count >= value;
                case PrerequisiteComparison.LessThan:
                    return count < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return count <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.PathMissionCount}!");
                    return false;
            }
        }
    }
}
