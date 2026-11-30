using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the Item2Id supplied by objectId is unlocked in the account's costume unlocks.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.CostumeUnlocked)]
    public class PrerequisiteCheckCostumeUnlocked : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckCostumeUnlocked> log;

        public PrerequisiteCheckCostumeUnlocked(
            ILogger<PrerequisiteCheckCostumeUnlocked> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isUnlocked = player.Account.CostumeManager.HasItemUnlock(objectId);
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isUnlocked;
                case PrerequisiteComparison.NotEqual:
                    return !isUnlocked;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.CostumeUnlocked}!");
                    return false;
            }
        }
    }
}
