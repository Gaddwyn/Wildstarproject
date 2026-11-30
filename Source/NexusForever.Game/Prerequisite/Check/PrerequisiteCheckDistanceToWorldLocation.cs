using System.Numerics;
using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Compares the player's distance to the <see cref="WorldLocation2Entry"/> supplied by objectId.
    /// </summary>
    [PrerequisiteCheck(PrerequisiteType.DistanceToWorldLocation)]
    public class PrerequisiteCheckDistanceToWorldLocation : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckDistanceToWorldLocation> log;
        private readonly IGameTableManager gameTableManager;

        public PrerequisiteCheckDistanceToWorldLocation(
            ILogger<PrerequisiteCheckDistanceToWorldLocation> log,
            IGameTableManager gameTableManager)
        {
            this.log              = log;
            this.gameTableManager = gameTableManager;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            WorldLocation2Entry entry = gameTableManager.WorldLocation2.GetEntry(objectId);
            if (entry == null)
                return false;

            var location = new Vector3(entry.Position0, entry.Position1, entry.Position2);
            float distance = Vector3.Distance(player.Position, location);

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
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.DistanceToWorldLocation}!");
                    return false;
            }
        }
    }
}
