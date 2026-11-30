using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the player and the target unit share the same group association. WorldServer has no
    /// synchronous access to the authoritative group roster owned by GroupServer, so this only compares the
    /// group association id mirrored locally on each <see cref="IPlayer"/> - it cannot distinguish foreground
    /// from background group membership, unlike the documented client behaviour.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.UnitIsForegroundGroupMember)]
    public class PrerequisiteCheckUnitIsForegroundGroupMember : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckUnitIsForegroundGroupMember> log;

        public PrerequisiteCheckUnitIsForegroundGroupMember(
            ILogger<PrerequisiteCheckUnitIsForegroundGroupMember> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isGroupMember = parameters.Target is IPlayer targetPlayer
                && player.GroupAssociation != 0
                && player.GroupAssociation == targetPlayer.GroupAssociation;

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isGroupMember;
                case PrerequisiteComparison.NotEqual:
                    return !isGroupMember;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.UnitIsForegroundGroupMember}!");
                    return false;
            }
        }
    }
}
