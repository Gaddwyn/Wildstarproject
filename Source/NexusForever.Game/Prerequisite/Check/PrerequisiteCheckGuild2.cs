using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Guild;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the target unit is a member of the same guild as the player.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.Guild2)]
    public class PrerequisiteCheckGuild2 : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckGuild2> log;

        public PrerequisiteCheckGuild2(
            ILogger<PrerequisiteCheckGuild2> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool sameGuild = parameters.Target is IPlayer targetPlayer
                && player.GuildManager.Any(g => targetPlayer.GuildManager.Any((IGuildBase g2) => g2.Id == g.Id));

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return sameGuild;
                case PrerequisiteComparison.NotEqual:
                    return !sameGuild;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.Guild2}!");
                    return false;
            }
        }
    }
}
