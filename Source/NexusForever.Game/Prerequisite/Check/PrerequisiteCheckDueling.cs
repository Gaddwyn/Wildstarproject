using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.Dueling)]
    public class PrerequisiteCheckDueling : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckDueling> log;

        public PrerequisiteCheckDueling(
            ILogger<PrerequisiteCheckDueling> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isDueling = player.Duel != null;
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isDueling;
                case PrerequisiteComparison.NotEqual:
                    return !isDueling;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.Dueling}!");
                    return false;
            }
        }
    }
}
