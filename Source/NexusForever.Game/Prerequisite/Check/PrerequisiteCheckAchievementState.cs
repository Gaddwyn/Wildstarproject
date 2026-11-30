using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.AchievementState)]
    public class PrerequisiteCheckAchievementState : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckAchievementState> log;

        public PrerequisiteCheckAchievementState(
            ILogger<PrerequisiteCheckAchievementState> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            // the value is the state that is compared: 1 for an achievement that is completed, 0 for one that is not (the client data has "Equal 1" 593 times, "Equal 0" 397 times and
            // "NotEqual 1" 105 times). Equal was taken for "completed" whatever the value, which turned the "Equal 0" ones (eg. the signal of the dawngrazer stampede or the progress of the
            // avalanche, "only if the achievement is not completed") upside down.
            uint state = player.AchievementManager.HasCompletedAchievement((ushort)objectId) ? 1u : 0u;
            switch (comparison)
            {
                case PrerequisiteComparison.NotEqual:
                    return state != value;
                case PrerequisiteComparison.Equal:
                    return state == value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.AchievementState}!");
                    return false;
            }
        }
    }
}
