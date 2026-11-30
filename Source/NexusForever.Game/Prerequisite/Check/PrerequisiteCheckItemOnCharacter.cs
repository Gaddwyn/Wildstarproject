using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the player has the Item2Id supplied by objectId equipped or in their backpack. Documented
    /// behaviour also covers "category 5/6" bag containers, but this codebase has no equivalent concept of
    /// those container categories to check against, so only Equipped/Inventory are covered here.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.ItemOnCharacter)]
    public class PrerequisiteCheckItemOnCharacter : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckItemOnCharacter> log;

        public PrerequisiteCheckItemOnCharacter(
            ILogger<PrerequisiteCheckItemOnCharacter> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool hasItem = player.Inventory
                .Where(bag => bag.Location is InventoryLocation.Equipped or InventoryLocation.Inventory)
                .Any(bag => bag.Any(item => item.Info.Id == objectId));

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return hasItem;
                case PrerequisiteComparison.NotEqual:
                    return !hasItem;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.ItemOnCharacter}!");
                    return false;
            }
        }
    }
}
