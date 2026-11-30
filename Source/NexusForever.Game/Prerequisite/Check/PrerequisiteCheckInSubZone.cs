using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Static.Prerequisite;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Prerequisite.Check
{
    [PrerequisiteCheck(PrerequisiteType.InSubZone)]
    public class PrerequisiteCheckInSubZone : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckInSubZone> log;

        public PrerequisiteCheckInSubZone(
            ILogger<PrerequisiteCheckInSubZone> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            bool inZone = IsInZone(player.Zone, value);
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return inZone;
                case PrerequisiteComparison.NotEqual:
                    return !inZone;
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.InSubZone}!");
                    return false;
            }
        }

        /// <summary>
        /// Return whether the supplied zone is the zone with the supplied id, or one of its sub-zones.
        /// </summary>
        /// <remarks>
        /// The zone of a player is the most specific one at its position, while a prerequisite names the zone it is about: the four Path recruiters of the
        /// Everstar Grove (quests 10075 to 10078) stand in Greenleaf Glade (1417) and ask for the Everstar Grove (1414), which that zone belongs to.
        /// TODO: not verified against retail for the prerequisites that name a zone with sub-zones other than this one, an exact match was used until now.
        /// </remarks>
        private static bool IsInZone(WorldZoneEntry zone, uint value)
        {
            for (int depth = 0; zone != null && depth < 8; depth++)
            {
                if (zone.Id == value)
                    return true;

                zone = zone.ParentZoneId != 0u ? GameTableManager.Instance.WorldZone.GetEntry(zone.ParentZoneId) : null;
            }

            return false;
        }
    }
}
