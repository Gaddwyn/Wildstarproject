using System.Linq;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Alizar.EverstarGrove
{
    /// <summary>
    /// Attached to the three Exo-Lab 71 storyline quests - 7499/8804 "The Arboretum" (Exile/Dominion variants)
    /// and 6438 "The Serum is the Life". All three share the same tail shape: real, trackable objectives before
    /// index 2 (VirtualCollect mushrooms for 7499/8804, the Dead Alchemist corpses for 6438), followed by a silent
    /// transition objective at index 2 ("Begin your journey toward Elderoot Refuge", QuestObjectiveType.EnterArea)
    /// with no completion path anywhere in the codebase. It has no real travel/interaction to perform - it's
    /// narrative connective tissue that should complete the instant the real objectives before it finish,
    /// unblocking what comes after it (the "check in with an NPC in Elderoot Refuge" objective of 7499/8804, the
    /// report to the NPC of 6438).
    /// </summary>
    /// <remarks>
    /// <para>
    /// Quest 6438 has two objectives for the same action: index 0 (9908, VirtualCollect of the Vitalus Serum, optional) and index 1 (10022,
    /// the hidden ActivateTargetGroupChecklist on the same corpses). Both are counted by the same extraction, but in an order that the engine does
    /// not promise, and the transition objective needs both: it is sequential, and was only tried when index 1 completed, which is too early when
    /// index 0 completes after it. The transition is now tried after every update of the quest, and the two objectives complete each other,
    /// which also repairs a character that had only one of them.
    /// </para>
    /// </remarks>
    [ScriptFilterOwnerId(6438, 7499, 8804)]
    public class ArboretumQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private const ushort SerumQuestId = 6438;
        private const byte BeginJourneyObjectiveIndex = 2;

        // the two objectives of the serum quest that are one action: the visible collect and the hidden checklist
        private const byte SerumCollectObjectiveIndex = 0;
        private const byte SerumChecklistObjectiveIndex = 1;

        private IQuest owner;

        public void OnLoad(IQuest owner)
        {
            this.owner = owner;

            // catches players who already finished the real objectives before this script existed and are
            // otherwise permanently stuck, since OnObjectiveUpdate only reacts to updates that happen from now on
            Advance();
        }

        public void OnObjectiveUpdate(IQuestObjective objective)
        {
            Advance();
        }

        private void Advance()
        {
            if (owner.Id == SerumQuestId)
            {
                CompleteMirror(SerumCollectObjectiveIndex, SerumChecklistObjectiveIndex);
                CompleteMirror(SerumChecklistObjectiveIndex, SerumCollectObjectiveIndex);
            }

            TryCompleteBeginJourney();
        }

        /// <summary>
        /// Complete the objective at <paramref name="targetIndex"/> when the one at <paramref name="sourceIndex"/> is complete.
        /// </summary>
        private void CompleteMirror(byte sourceIndex, byte targetIndex)
        {
            IQuestObjective source = owner.SingleOrDefault(o => o.Index == sourceIndex);
            IQuestObjective target = owner.SingleOrDefault(o => o.Index == targetIndex);
            if (source?.IsComplete() != true || target == null || target.IsComplete())
                return;

            owner.Player.QuestManager.ObjectiveUpdate(target.ObjectiveInfo.Id, target.ObjectiveInfo.Entry.Count - target.Progress);
        }

        private void TryCompleteBeginJourney()
        {
            // the real objectives are all the ones before the transition
            if (owner.Where(o => o.Index < BeginJourneyObjectiveIndex).Any(o => !o.IsComplete()))
                return;

            IQuestObjective beginJourney = owner.SingleOrDefault(o => o.Index == BeginJourneyObjectiveIndex);
            if (beginJourney == null || beginJourney.IsComplete())
                return;

            owner.Player.QuestManager.ObjectiveUpdate(beginJourney.ObjectiveInfo.Id, 1u);
        }
    }
}
