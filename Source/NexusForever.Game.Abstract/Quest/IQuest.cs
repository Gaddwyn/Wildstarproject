using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Shared;

namespace NexusForever.Game.Abstract.Quest
{
    public interface IQuest : IDisposable, IUpdate, IDatabaseCharacter, IDatabaseState, IEnumerable<IQuestObjective>
    {
        ushort Id { get; }
        IPlayer Player { get; }
        IQuestInfo Info { get; }
        QuestState State { get; set; }
        QuestStateFlags Flags { get; set; }
        uint? Timer { get; set; }
        DateTime? Reset { get; set; }

        /// <summary>
        /// Create a new <see cref="IQuest"/> from an existing database model.
        /// </summary>
        void Initialise(IPlayer owner, IQuestInfo info, CharacterQuestModel model);

        /// <summary>
        /// Create a new <see cref="IQuest"/> from supplied <see cref="IQuestInfo"/>.
        /// </summary>
        void Initialise(IPlayer owner, IQuestInfo info);

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be deleted.
        /// </summary>
        bool CanDelete();

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be abandoned.
        /// </summary>
        bool CanAbandon();

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be shared with another <see cref="IPlayer"/>.
        /// </summary>
        bool CanShare();

        /// <summary>
        /// Returns the owner <see cref="IPlayer"/> of the <see cref="IQuest"/>.
        /// </summary>
        IPlayer GetOwner();

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied id.
        /// </summary>
        IQuestObjective GetQuestObjective(uint id);

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied index.
        /// </summary>
        IQuestObjective GetQuestObjectiveByIndex(byte index);

        /// <summary>
        /// Complete the <see cref="IQuest"/> without rewards.
        /// </summary>
        void CompleteQuest();

        /// <summary>
        /// Complete the <see cref="IQuest"/> with the specified reward.
        /// </summary>
        void RewardQuest(ushort reward);

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress);

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s of the supplied <see cref="QuestObjectiveType"/> that are about the supplied target group with progress.
        /// </summary>
        void ObjectiveUpdateTargetGroup(QuestObjectiveType type, uint targetGroupId, uint progress);

        /// <summary>
        /// Tick the entry of the supplied index of any checklist <see cref="IQuestObjective"/> of the supplied target group.
        /// </summary>
        void ObjectiveUpdateChecklist(uint targetGroupId, uint index);

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s of the supplied <see cref="QuestObjectiveType"/> whose reward pane target group is the supplied one with progress.
        /// Returns whether the progress of an objective changed.
        /// </summary>
        bool ObjectiveUpdateRewardPane(QuestObjectiveType type, uint targetGroupId, uint progress);

        /// <summary>
        /// Return the item rewards (item id and amount) that completing the quest with the supplied chosen reward gives: the ones that are not chosen and the chosen one.
        /// </summary>
        IEnumerable<(uint ItemId, uint Count)> GetRewardItems(ushort reward);

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        void ObjectiveUpdate(uint id, uint progress);

        /// <summary>
        /// Reset progress on the <see cref="IQuestObjective"/> at the supplied index back to zero, reverting
        /// this quest's own <see cref="QuestState"/> back to Accepted if it had already reached Achieved.
        /// </summary>
        void ResetObjective(byte index);
    }
}