using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Map;
using NexusForever.Game.Static.Reputation;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;
using NexusForever.Shared.Game.Events;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    [ScriptFilterOwnerId(426)]
    public class NorthernWildsMapScript : IMapScript, IOwnedScript<IBaseMap>
    {
        public enum Quest : ushort
        {
            ReportingForDuty = 3480,
            SpatialAnomaly   = 4526
        }

        // the datachron call of Scientist Pristan (CommunicatorMessages 2082: creature 12560, world 426, quest 4526) is only offered once the client has the quest "mentioned" (the quest manager
        // does this for the calls that a quest state triggers), and no quest state triggers this one: it is for "when the player gets to the zone", which nothing in the server did, so the player
        // never got the call nor the quest. It is given a few seconds after the player enters the world, for the client to be ready for it
        private static readonly TimeSpan CallDelay = TimeSpan.FromSeconds(8d);

        #region Dependency Injection

        private readonly ICinematicFactory cinematicFactory;

        public NorthernWildsMapScript(
            ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        #endregion

        public void OnAddToMap(IGridEntity entity)
        {
            if (entity is not IPlayer player)
                return;

            if (player.QuestManager.GetQuestState(Quest.ReportingForDuty) == null)
            {
                player.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INorthernWildsOnCreate>());
            }

            player.Session.Events.EnqueueEvent(new DelayEvent(CallDelay, () => OfferSpatialAnomaly(player)));
        }

        /// <summary>
        /// Make the client ring with the call of Scientist Pristan for "Spatial Anomaly" (4526), unless the player has the quest in their log or already got the call.
        /// </summary>
        private static void OfferSpatialAnomaly(IPlayer player)
        {
            if (player.Map == null || player.Map.Entry.Id != 426u || player.Faction1 != Faction.Exile)
                return;

            if (player.QuestManager.GetQuestState(Quest.SpatialAnomaly) != null)
                return;

            player.QuestManager.QuestMention((ushort)Quest.SpatialAnomaly);
        }

        // the "Empowered Tower" quest (3486) follows the zone of the player in EmpoweredTowerQuestScript
    }
}
