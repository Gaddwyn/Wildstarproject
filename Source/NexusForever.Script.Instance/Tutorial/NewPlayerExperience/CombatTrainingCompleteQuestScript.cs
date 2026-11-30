using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Filter;

namespace NexusForever.Script.Instance.Tutorial.NewPlayerExperience
{
    /// <summary>
    /// Attached to "The Face of the Enemy" (10518 Exile / 10524 Dominion), the combat training quest granted
    /// by <see cref="CombatHologramActivateEntityScript"/>. Its objectives (kill/detonate/interrupt) progress
    /// automatically through the existing generic kill-credit and activation systems, but the quest has no
    /// in-world receiver to hand it in to, so it's completed automatically as soon as it's achieved.
    /// </summary>
    [ScriptFilterOwnerId(10518, 10524)]
    public class CombatTrainingCompleteQuestScript : IQuestScript, IOwnedScript<IQuest>
    {
        private IQuest owner;

        public void OnLoad(IQuest quest)
        {
            owner = quest;
        }

        public void OnQuestStateChange(QuestState newState, QuestState oldState)
        {
            if (newState == QuestState.Achieved)
                owner.Player.QuestManager.QuestCompleteAuto(owner.Id);
        }
    }
}
