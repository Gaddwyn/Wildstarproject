using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the target unit is a member of at least one guild.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.Guild)]
    public class PrerequisiteCheckGuild : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckGuild> log;

        public PrerequisiteCheckGuild(
            ILogger<PrerequisiteCheckGuild> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isInGuild = parameters.Target is IPlayer targetPlayer && targetPlayer.GuildManager.Any();
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isInGuild;
                case PrerequisiteComparison.NotEqual:
                    return !isInGuild;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.Guild}!");
                    return false;
            }
        }
    }
}
