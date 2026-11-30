using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the player has the Item2Id supplied by objectId equipped.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.ItemEquipped)]
    public class PrerequisiteCheckItemEquipped : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckItemEquipped> log;

        public PrerequisiteCheckItemEquipped(
            ILogger<PrerequisiteCheckItemEquipped> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isEquipped = player.Inventory
                .Where(bag => bag.Location == InventoryLocation.Equipped)
                .Any(bag => bag.Any(item => item.Info.Id == objectId));

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isEquipped;
                case PrerequisiteComparison.NotEqual:
                    return !isEquipped;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.ItemEquipped}!");
                    return false;
            }
        }
    }
}
