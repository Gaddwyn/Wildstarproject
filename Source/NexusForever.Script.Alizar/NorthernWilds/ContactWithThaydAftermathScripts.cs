using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// Sadie Brightland (creature 36752), the pregnant wife of Deadeye that lies on the stretcher of the Settler's Reach hub, is gone once the rescue ship of quest 3673
    /// "Contact with Thayd" took her away (and was shot down): she is not there when the quest is Achieved or Completed.
    /// </summary>
    /// <remarks>
    /// TODO: not compared to retail. An older video of the quests of the zone showed her in the scene of the rescue ship (standing, next to Deadeye): the scene of this client has no close-up
    /// (see <c>ContactWithThayd</c>), so that she is gone and the stretcher ("Sadie Table") empty after it is a guess. Like the Deadeye of the hub (<see cref="DeadeyeBrightlandHubEntityScript"/>) she is only there once the Arrival episode is done ("Empowered Tower" 3486
    /// completed), which is also a guess from the order of the quests.
    /// </remarks>
    [ScriptFilterCreatureId(36752)]
    public class SadieBrightlandEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        // "Empowered Tower", the last quest of the Arrival episode
        private const ushort ArrivalLastQuestId = 3486;

        // "Contact with Thayd"
        private const ushort ContactWithThaydQuestId = 3673;

        public void OnLoad(IWorldEntity owner)
        {
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            if (player.QuestManager.GetQuestState(ArrivalLastQuestId) != QuestState.Completed)
                return false;

            QuestState? contact = player.QuestManager.GetQuestState(ContactWithThaydQuestId);
            return contact is not (QuestState.Achieved or QuestState.Completed);
        }
    }

    /// <summary>
    /// The wreck of the rescue ship ("Cucaracha Wreckage" 1 to 3, creatures 13659 to 13661) and the fires that burn on it ("Cucaracha Fire 1", 13662) on the landing zone of Settler's Reach: they are
    /// shown to the players that did quest 3673 "Contact with Thayd", once the cinematic of the ship's fall is over.
    /// </summary>
    /// <remarks>
    /// TODO: not compared to retail. The creatures are the ones of the quest (their names are "... - Northern Wilds - Prop") and the rule is the one of the aftermath of Elderoot
    /// (<c>RefugeAftermathVisibilityEntityScript</c>): Achieved or Completed, and not while the cinematic is played (a player that did the quest already can replay it, and in the first play the
    /// quest only gets Achieved when the cinematic is over). Their positions are guessed, see the end of NorthernWilds.sql.
    /// </remarks>
    [ScriptFilterCreatureId(13659, 13660, 13661, 13662)]
    public class ShipWreckEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        // "Contact with Thayd"
        private const ushort ContactWithThaydQuestId = 3673;

        /// <summary>
        /// "GC004 - Contact with Thayd".
        /// </summary>
        private const ushort ContactWithThaydCinematicId = 4;

        public void OnLoad(IWorldEntity owner)
        {
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            if (player.CinematicManager.CurrentCinematic?.CinematicId == ContactWithThaydCinematicId)
                return false;

            QuestState? contact = player.QuestManager.GetQuestState(ContactWithThaydQuestId);
            return contact is QuestState.Achieved or QuestState.Completed;
        }
    }
}
