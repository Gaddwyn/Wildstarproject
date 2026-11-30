using System.Linq;
using System.Numerics;
using NexusForever.Game.Abstract.Cinematic;
using NexusForever.Game.Abstract.Cinematic.Cinematics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// Attached to quest 3486 "Empowered Tower". Its first objective (4987, ActivateEntity with no data, "Follow the power cables that lead north of the Ancient Tower") has no
    /// creature and no target group: the client data only gives its marker (WorldLocation2 7807, 96 units around (4109, -683, -5881), in the zone Exo-Lab 729).
    /// </summary>
    /// <remarks>
    /// It is completed here when the player is in that zone, which is the "TODO: OnEnterZone work for empowered tower" of <see cref="NorthernWildsMapScript"/>. That reaching the zone
    /// is what retail asks for is a guess from the text of the next objective (collect the crystals "outside Exo-Lab 729") and the marker; the data has no trigger.
    /// The quest is completed with the Master Control Panel (11194, "Interact with the Master Control Panel"), and the tower powers up in a cinematic (<see cref="INorthernWildsTowerRestored"/>)
    /// that the video of the quests of the zone shows right after the reward screen.
    /// </remarks>
    [ScriptFilterOwnerId(3486)]
    public class EmpoweredTowerQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const uint FollowCablesObjectiveId = 4987u;

        // "Exo-Lab 729", the zone of the marker (853 is the second zone of the same name)
        private const uint ExoLab729ZoneId = 729u;
        private const uint ExoLab729SecondZoneId = 853u;

        private const float MarkerX      = 4109.37f;
        private const float MarkerZ      = -5880.66f;
        private const float MarkerRadius = 96.5f;

        private readonly ICinematicFactory cinematicFactory;

        private IQuest owner;

        public EmpoweredTowerQuestScript(
            ICinematicFactory cinematicFactory)
        {
            this.cinematicFactory = cinematicFactory;
        }

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;
        }

        public void OnQuestStateChange(QuestState newState, QuestState oldState)
        {
            if (newState != QuestState.Completed || oldState == QuestState.Completed)
                return;

            owner.Player.CinematicManager.QueueCinematic(cinematicFactory.CreateCinematic<INorthernWildsTowerRestored>());
        }

        public void Update(double lastTick)
        {
            IQuestObjective followCables = owner.SingleOrDefault(o => o.ObjectiveInfo.Entry.Id == FollowCablesObjectiveId);
            if (followCables == null || followCables.IsComplete())
                return;

            // in the zone of the marker, or within the radius of the marker (WorldLocation2 7807, 96.5 units): the zone of a player is found from the map and the crystals of the next
            // objective lie around the marker, so one of the two has to be true wherever the border of the zone is
            IPlayer player = owner.Player;
            bool inZone = player.Zone?.Id is ExoLab729ZoneId or ExoLab729SecondZoneId;
            bool inMarker = new Vector2(player.Position.X - MarkerX, player.Position.Z - MarkerZ).Length() <= MarkerRadius;
            if (!inZone && !inMarker)
                return;

            player.QuestManager.ObjectiveUpdate(FollowCablesObjectiveId, 1u);
        }
    }
}
