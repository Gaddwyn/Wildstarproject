using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Combat.CrowdControl;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <remarks>
    /// The type has no description in the client data. Its object is a <see cref="CCState"/> (2, 3, 5, 6, 7, 8, 9 and 11 only: the hard crowd controls) and its value 0, and the
    /// prerequisites that use it come in complementary pairs (38654 = OR of "Equal" 3 and 8, 38325 = AND of "NotEqual" 3 and 8). The persistence of the improvement stations of the
    /// Settler (22735 -> 30464 -> 30684 = "NotEqual" Fear, Vulnerability and Disorient) says what the comparison is: "Equal" is "affected by the crowd control", "NotEqual" "not affected",
    /// the cast of the stations goes on unless the Settler is crowd controlled. Guessed from that, nothing else confirms it.
    /// </remarks>
    [PrerequisiteCheck(PrerequisiteType.Unknown240)]
    public class PrerequisiteCheckCrowdControl240 : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckCrowdControl240> log;

        public PrerequisiteCheckCrowdControl240(
            ILogger<PrerequisiteCheckCrowdControl240> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool affected = player.CrowdControlManager.GetCCStates().Contains((CCState)objectId);

            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return affected;
                case PrerequisiteComparison.NotEqual:
                    return !affected;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.Unknown240}!");
                    return false;
            }
        }
    }
}
