using System.Linq;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached to quest 6296 "Nature's Uprising". On the real client, killing the Mystwing Shredders/Boomers
    /// and rescuing the Exiles from Bramble Traps is the whole quest - it turns green and is ready to turn in
    /// to Lucy Lazarin as soon as those 2 are done, confirmed by the user against authentic client footage.
    /// An earlier version of this script speculatively added a "Fierce Mystwing Ravenok" mini-boss to satisfy
    /// the quest's hidden third objective (id 16132, ActivateEntity/Data=0/Hidden flag) based on a jabbithole
    /// design-tag match - that was wrong and has been removed. The hidden objective still exists in the real
    /// QuestObjectiveEntry data and Quest.ObjectiveUpdate requires every objective (including hidden ones) to
    /// be complete before the quest can turn in, so it's completed here silently the moment the other two are.
    /// </summary>
    [ScriptFilterOwnerId(6296)]
    public class NaturesUprisingQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const byte KillMystwingObjectiveIndex = 0;
        private const byte RescueExilesObjectiveIndex = 1;
        private const uint HiddenObjectiveId = 16132;

        private IQuest owner;

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;
        }

        public void OnObjectiveUpdate(IQuestObjective objective)
        {
            if (objective.Index != KillMystwingObjectiveIndex && objective.Index != RescueExilesObjectiveIndex)
                return;

            IQuestObjective killMystwing = owner.SingleOrDefault(o => o.Index == KillMystwingObjectiveIndex);
            IQuestObjective rescueExiles = owner.SingleOrDefault(o => o.Index == RescueExilesObjectiveIndex);
            if (killMystwing?.IsComplete() != true || rescueExiles?.IsComplete() != true)
                return;

            owner.Player.QuestManager.ObjectiveUpdate(HiddenObjectiveId, 1u);
        }
    }
}
