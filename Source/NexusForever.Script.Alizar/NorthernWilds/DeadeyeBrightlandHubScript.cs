using System.Numerics;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.NorthernWilds
{
    /// <summary>
    /// The "[PH] Deadeye Brightland - Northern Wilds - Major Hub" (creature 11063): the NPC that gives and receives the quests of the Arrival episode at the Ancient Tower and, once that episode is done,
    /// those of the Shipwrecked episode at Settler's Reach ("Setting Up Camp" 3671, "Indigenous Intelligence" 3668, "Calm Before the Storm" 3670 and "Contact with Thayd" 3673, which he gives).
    /// </summary>
    /// <remarks>
    /// <para>
    /// What is known (from the video of the quests of the zone by CutenessDoom and the client data): the creature is the receiver of 3671 and the giver of 3668, 3670 and 3673, and the receiver
    /// of 3671 is a place at Settler's Reach (the world location 9340, (4341.3, -751.8, -5682.9)), but the retail sniff only has him at the Ancient Tower ((4185.6, -722.7, -5695.5), where
    /// he gives "The Tower" 3667 and receives "Reporting for Duty" 3480). In the video "Setting Up Camp" is accepted by datachron right after the Arrival episode is done (4:58), handed in at
    /// Settler's Reach (5:30, "Speak with Deadeye Brightland", (4337.9, -751.8, -5683.5)) and "Contact with Thayd" is accepted there (10:07). The second spawn at Settler's Reach is at the end of
    /// NorthernWilds.sql; the other Brightland of the zone, 12959 of Camp Icefury, is shown once "Contact with Thayd" is achieved (the prerequisite of the creature, see
    /// <c>QuestPhaseVisibilityEntityScript</c>).
    /// </para>
    /// <para>
    /// TODO: not compared to retail. When each spawn is shown is a guess from that order: the one at the tower until "Empowered Tower" (3486, the last quest of the Arrival episode) is completed, the one at
    /// Settler's Reach from then on until "Contact with Thayd" is achieved.
    /// </para>
    /// </remarks>
    [ScriptFilterCreatureId(11063)]
    public class DeadeyeBrightlandHubEntityScript : ICanSeeMeScript, IOwnedScript<IWorldEntity>
    {
        // "Empowered Tower", the last quest of the Arrival episode
        private const ushort ArrivalLastQuestId = 3486;

        // "Contact with Thayd", after which the Brightland of Camp Icefury takes over
        private const ushort ContactWithThaydQuestId = 3673;

        // the world location 9340, the receiver of "Setting Up Camp"
        private static readonly Vector3 SettlersReach = new(4341.2656f, -751.7649f, -5682.9277f);
        private const float SettlersReachRadius = 60f;

        private IWorldEntity entity;

        public void OnLoad(IWorldEntity owner)
        {
            entity = owner;
        }

        /// <summary>
        /// Determines whether the specified <see cref="IGridEntity"/> can see this entity.
        /// </summary>
        public bool CanSeeMe(IGridEntity gridEntity)
        {
            if (gridEntity is not IPlayer player)
                return true;

            bool arrivalDone = player.QuestManager.GetQuestState(ArrivalLastQuestId) == QuestState.Completed;

            if (Vector3.Distance(entity.Position, SettlersReach) > SettlersReachRadius)
                return !arrivalDone;

            QuestState? contact = player.QuestManager.GetQuestState(ContactWithThaydQuestId);
            return arrivalDone && contact is not (QuestState.Achieved or QuestState.Completed);
        }
    }
}
