using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks if the player has unlocked the datacube supplied by objectId.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.Datacube)]
    public class PrerequisiteCheckDatacube : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckDatacube> log;

        public PrerequisiteCheckDatacube(
            ILogger<PrerequisiteCheckDatacube> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool isUnlocked = player.DatacubeManager.GetDatacube((ushort)objectId, DatacubeType.Datacube) != null;
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return isUnlocked;
                case PrerequisiteComparison.NotEqual:
                    return !isUnlocked;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.Datacube}!");
                    return false;
            }
        }
    }
}
