using Microsoft.Extensions.Logging;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Prerequisite;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Prerequisite;

namespace NexusForever.Game.Prerequisite.Check
{
    /// <summary>
    /// Checks whether an objective of an active quest is currently the one the player is working on.
    /// </summary>
    /// <remarks>
    /// <para>
    /// In the client data <c>ObjectId</c> is the quest id and <c>Value</c> is the objective index (verified against quest 6306
    /// "Mender Bender", whose three Livingroot Menders are gated on indexes 0, 1 and 2 of that quest).
    /// </para>
    /// <para>
    /// TODO: "active" is assumed to mean the quest is accepted, the objective is not complete yet and, for sequential
    /// objectives, every earlier objective is complete. Whether retail also treats completed objectives as active is not
    /// verified; the creatures gated on this today (6306 Menders, 6297 Infected Alchemists) behave the same either way
    /// except for the sequential gating of the latter.
    /// </para>
    /// </remarks>
    [PrerequisiteCheck(PrerequisiteType.IsObjectiveActive)]
    public class PrerequisiteCheckIsObjectiveActive : IPrerequisiteCheck
    {
        #region Dependency Injection

        private readonly ILogger<PrerequisiteCheckIsObjectiveActive> log;

        public PrerequisiteCheckIsObjectiveActive(
            ILogger<PrerequisiteCheckIsObjectiveActive> log)
        {
            this.log = log;
        }

        #endregion

        public bool Meets(IPlayer player, PrerequisiteComparison comparison, uint value, uint objectId, IPrerequisiteParameters parameters)
        {
            switch (comparison)
            {
                case PrerequisiteComparison.Equal:
                    return IsObjectiveActive(player, objectId, value);
                case PrerequisiteComparison.NotEqual:
                    return !IsObjectiveActive(player, objectId, value);
                default:
                    log.LogWarning($"Unhandled PrerequisiteComparison {comparison} for {PrerequisiteType.IsObjectiveActive}!");
                    return false;
            }
        }

        private static bool IsObjectiveActive(IPlayer player, uint questId, uint objectiveIndex)
        {
            IQuest quest = player.QuestManager.GetActiveQuest((ushort)questId);
            if (quest == null)
                return false;

            IQuestObjective objective = quest.GetQuestObjectiveByIndex((byte)objectiveIndex);
            if (objective == null || objective.IsComplete())
                return false;

            if (objective.ObjectiveInfo.IsSequential())
            {
                for (byte i = 0; i < objective.Index; i++)
                {
                    IQuestObjective previous = quest.GetQuestObjectiveByIndex(i);
                    if (previous != null && !previous.IsComplete())
                        return false;
                }
            }

            return true;
        }
    }
}
