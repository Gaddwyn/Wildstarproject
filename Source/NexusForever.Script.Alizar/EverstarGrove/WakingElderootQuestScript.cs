using System.Linq;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached to quest 6302 "Waking Elderoot". Its hidden second objective (15731, ActivateEntity/Data=0/
    /// Hidden flag) has no client-side text or waypoint data, matching the same "completed by script" pattern
    /// as quest 6296's hidden finale - completed here once the one real, visible objective (9675, "Access the
    /// Espernetic Interface") is done.
    /// </summary>
    /// <remarks>
    /// TODO: objective 9675's target, "Espernetic Interface" (creature 28080), uses the same Spell4IdActivate00
    /// (1817 "Placing") confirmed elsewhere in this session to never send a single ClientActivateUnit/
    /// ClientActivateUnitCast packet regardless of entity type tried - this quest is likely stuck at 9675
    /// itself for the same still-unresolved reason (see Psygill Mushroom/Elderoot Seed). This script is still
    /// correct and ready for whenever that's resolved.
    /// </remarks>
    [ScriptFilterOwnerId(6302)]
    public class WakingElderootQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const byte AccessInterfaceObjectiveIndex = 0;
        private const uint HiddenObjectiveId = 15731;

        private IQuest owner;

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;
        }

        public void OnObjectiveUpdate(IQuestObjective objective)
        {
            if (objective.Index != AccessInterfaceObjectiveIndex)
                return;

            IQuestObjective accessInterface = owner.SingleOrDefault(o => o.Index == AccessInterfaceObjectiveIndex);
            if (accessInterface?.IsComplete() != true)
                return;

            owner.Player.QuestManager.ObjectiveUpdate(HiddenObjectiveId, 1u);
        }
    }
}
