using System.Numerics;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compares the distance between the player and the target unit.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.Distance)]
    public class PrerequisiteCheckDistance : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckDistance> log;

        public PrerequisiteCheckDistance(
            ILogger<PrerequisiteCheckDistance> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            if (parameters.Target == null)
                return false;

            float distance = Vector3.Distance(player.Position, parameters.Target.Position);
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return distance == value;
                case PrerequisiteComparison.NotEqual:
                    return distance != value;
                case PrerequisiteComparison.GreaterThan:
                    return distance > value;
                case PrerequisiteComparison.GreaterThanOrEqual:
                    return distance >= value;
                case PrerequisiteComparison.LessThan:
                    return distance < value;
                case PrerequisiteComparison.LessThanOrEqual:
                    return distance <= value;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.Distance}!");
                    return false;
            }
        }
    }
}
