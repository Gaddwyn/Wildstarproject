using Microsoft.Extensions.Logging;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Prerequisite;
using NexusForever.Game.Quest;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reputation;
using NexusForever.Game.Static.Reward;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Static;
using NexusForever.Shared;
using NLog;

namespace NexusForever.Game.Entity
{
    public class QuestManager : IQuestManager
    {
        [Flags]
        private enum GetQuestFlags
        {
            Completed = 0x01,
            Inactive  = 0x02,
            Active    = 0x04,
            All       = Completed | Inactive | Active
        }

        private IPlayer player;

        private readonly Dictionary<ushort, IQuest> completedQuests = [];
        private readonly Dictionary<ushort, IQuest> inactiveQuests = [];
        private readonly Dictionary<ushort, IQuest> activeQuests = [];

        #region Dependency Injection

        private readonly ILogger<QuestManager> log;
        private readonly IFactory<IQuest> questFactory;

        public QuestManager(
            ILogger<QuestManager> log,
            IFactory<IQuest> questFactory)
        {
            this.log          = log;
            this.questFactory = questFactory;
        }

        #endregion

        private readonly Dictionary<ushort, uint> pendingSharedQuests = new();

        /// <summary>
        /// Initialise a new <see cref="IQuestManager"/> from existing <see cref="CharacterModel"/> database model.
        /// </summary>
        public void Initialise(IPlayer owner, CharacterModel model)
        {
            if (player != null)
                throw new InvalidOperationException("QuestManager has already been initialised!");

            player = owner;

            foreach (CharacterQuestModel questModel in model.Quest)
            {
                IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questModel.QuestId);
                if (info == null)
                {
                    log.LogError($"Player {player.CharacterId} has an invalid quest {questModel.QuestId}!");
                    continue;
                }

                IQuest quest = questFactory.Resolve();
                quest.Initialise(player, info, questModel);

                switch (quest.State)
                {
                    case QuestState.Completed:
                        completedQuests.Add(quest.Id, quest);
                        break;
                    case QuestState.Botched:
                    case QuestState.Ignored:
                    case QuestState.Mentioned:
                        inactiveQuests.Add(quest.Id, quest);
                        break;
                    case QuestState.Accepted:
                    case QuestState.Achieved:
                        activeQuests.Add(quest.Id, quest);
                        break;
                }
            }
        }

        public void Dispose()
        {
            foreach (IQuest quest in completedQuests.Values
                .Concat(inactiveQuests.Values)
                .Concat(activeQuests.Values))
                quest.Dispose();
        }

        public void Save(CharacterContext context)
        {
            foreach (IQuest quest in completedQuests.Values)
                quest.Save(context);

            foreach (IQuest quest in inactiveQuests.Values.ToList())
            {
                if (quest.PendingDelete)
                    inactiveQuests.Remove(quest.Id);

                quest.Save(context);
            }

            foreach (IQuest quest in activeQuests.Values.ToList())
            {
                if (quest.PendingDelete)
                    activeQuests.Remove(quest.Id);

                quest.Save(context);
            }
        }

        /// <summary>
        /// Invoked each world tick with the delta since the previous tick occurred.
        /// </summary>
        public void Update(double lastTick)
        {
            var botchedQuests = new List<IQuest>();
            // snapshot since a quest script reacting to this update may complete/remove its own quest
            foreach (IQuest quest in activeQuests.Values.ToList())
            {
                quest.Update(lastTick);
                if (quest.State == QuestState.Botched)
                    botchedQuests.Add(quest);
            }

            foreach (IQuest quest in botchedQuests)
            {
                activeQuests.Remove(quest.Id);
                inactiveQuests.Add(quest.Id, quest);

                log.LogTrace($"Failed to complete quest {quest.Id} before the timer expired!");
            }
        }

        public void SendInitialPackets()
        {
            DateTime now = DateTime.UtcNow;
            player.Session.EnqueueMessageEncrypted(new ServerQuestInit
            {
                Completed = completedQuests.Values
                    .Select(q => new ServerQuestInit.QuestComplete
                    {
                        QuestId        = q.Id,
                        CompletedToday = now < q.Reset
                    }).ToList(),
                Inactive = inactiveQuests.Values
                    .Select(q => new ServerQuestInit.QuestInactive
                    {
                        QuestId = q.Id,
                        State   = q.State
                    }).ToList(),
                Active = activeQuests.Values
                    .Select(q => new ServerQuestInit.QuestActive
                    {
                        QuestId    = q.Id,
                        State      = q.State,
                        Flags      = q.Flags,
                        QuestTimeElapsed      = q.Timer ?? 0u,
                        Objectives = q.Select(o => new ServerQuestInit.QuestActive.Objective
                        {
                            Progress = o.Progress,
                            TimeElapsed    = o.Timer ?? 0u
                        }).ToList()
                    }).ToList()
            });
        }

        /// <summary>
        /// Get an active <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public IQuest GetActiveQuest<T>(T questId) where T : Enum
        {
            return GetActiveQuest(questId.As<T, ushort>());
        }

        /// <summary>
        /// Get an active <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public IQuest GetActiveQuest(ushort questId)
        {
            return GetQuest(questId, GetQuestFlags.Active);
        }

        /// <summary>
        /// Returns a collection of all active quests.
        /// </summary>
        public IEnumerable<IQuest> GetActiveQuests()
        {
            return activeQuests.Values;
        }

        /// <summary>
        /// Return <see cref="QuestState"/> for supplied quest.
        /// </summary>
        public QuestState? GetQuestState<T>(T questId) where T : Enum
        {
            return GetQuestState(questId.As<T, ushort>());
        }

        /// <summary>
        /// Return <see cref="QuestState"/> for supplied quest.
        /// </summary>
        public QuestState? GetQuestState(ushort questId)
        {
            return GetQuest(questId)?.State;
        }

        private IQuest GetQuest(ushort questId, GetQuestFlags flags = GetQuestFlags.All)
        {
            if ((flags & GetQuestFlags.Active) != 0
                && activeQuests.TryGetValue(questId, out IQuest quest))
                return quest;

            if ((flags & GetQuestFlags.Inactive) != 0
                && inactiveQuests.TryGetValue(questId, out quest))
                return quest;

            if ((flags & GetQuestFlags.Completed) != 0
                && completedQuests.TryGetValue(questId, out quest))
                return quest;

            return null;
        }

        /// <summary>
        /// Mention a quest from supplied quest id, skipping any prerequisites checks.
        /// </summary>
        public void QuestMention(ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            if (DisableManager.Instance.IsDisabled(DisableType.Quest, questId))
            {
                player.SendSystemMessage($"Unable to add quest {questId} because it is disabled.");
                return;
            }

            if (GetQuest(questId) != null)
                return;

            QuestMention(info);
        }

        /// <summary>
        /// Mention a quest from supplied <see cref="IQuestInfo"/>, skipping any prerequisites checks.
        /// </summary>
        public void QuestMention(IQuestInfo info)
        {
            IQuest quest = GetQuest((ushort)info.Entry.Id);
            if (quest == null)
            {
                quest = questFactory.Resolve();
                quest.Initialise(player, info);
            }
            else
                QuestReset(quest);

            quest.State = QuestState.Mentioned;
            inactiveQuests.Add((ushort)info.Entry.Id, quest);

            log.LogTrace($"Mentioned new quest {info.Entry.Id}.");
        }

        /// <summary>
        /// Add a quest from supplied id, optionally supplying <see cref="IItem"/> which was used to start the quest.
        /// </summary>
        public void QuestAdd(ushort questId, IItem item)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            if (DisableManager.Instance.IsDisabled(DisableType.Quest, questId))
            {
                player.SendSystemMessage($"Unable to add quest {questId} because it is disabled.");
                return;
            }

            IQuest quest = GetQuest(questId);
            QuestAdd(info, quest, item);
        }

        private void QuestAdd(IQuestInfo info, IQuest quest, IItem item)
        {
            if (quest?.State is QuestState.Accepted or QuestState.Achieved)
                throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which is already in progress!");

            // if quest has already been completed make sure it's repeatable and the reset period has elapsed
            if (quest?.State == QuestState.Completed)
            {
                if (info.Entry.QuestRepeatPeriodEnum == 0u)
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which they have already completed!");

                DateTime? resetTime = GetQuest((ushort)info.Entry.Id, GetQuestFlags.Completed).Reset;
                if (DateTime.UtcNow < resetTime)
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} which hasn't reset yet!");
            }

            if (item != null)
            {
                if (info.Entry.Id != item.Info.Entry.Quest2IdActivation)
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} from invalid item {item.Info.Entry.Id}!");

                // TODO: consume charge
            }
            else
            {
                // make sure the player is in range of a quest giver or they are eligible for a communicator message that starts the quest
                if (!GlobalQuestManager.Instance.GetQuestGivers((ushort)info.Entry.Id)
                        .Any(c => player.GetVisibleCreature<WorldEntity>(c).Any())
                    && !GlobalQuestManager.Instance.GetQuestCommunicatorMessages((ushort)info.Entry.Id)
                        .Any(m => m.Meets(player)))
                    throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} without quest giver!");
            }

            // server doesn't send an error message for prerequisites since the client does the exact same checks
            // it's assumed that a player could never get here without cheating in some way
            if (!MeetsPrerequisites(info))
                throw new QuestException($"Player {player.CharacterId} tried to start quest {info.Entry.Id} without meeting the prerequisites!");

            QuestAdd(info);
        }

        private bool MeetsPrerequisites(IQuestInfo info)
        {
            if (info.Entry.QuestPlayerFactionEnum == 0u && player.Faction1 != Faction.Exile)
                return false;
            if (info.Entry.QuestPlayerFactionEnum == 1u && player.Faction1 != Faction.Dominion)
                return false;
            if (info.Entry.PrerequisiteRace != 0u && player.Race != (Race)info.Entry.PrerequisiteRace)
                return false;
            if (info.Entry.PrerequisiteClass != 0u && player.Class != (Class)info.Entry.PrerequisiteClass)
                return false;
            if (player.Level < info.Entry.PrerequisiteLevel)
                return false;

            if (!info.PrerequisiteQuests.IsEmpty)
            {
                bool preReqQuestsCompleted;
                if ((info.Entry.PrerequisiteFlags & 1) != 0u)
                    preReqQuestsCompleted = info.PrerequisiteQuests.Any(q => GetQuestState((ushort)q.Id) == QuestState.Completed);
                else
                    preReqQuestsCompleted = info.PrerequisiteQuests.All(q => GetQuestState((ushort)q.Id) == QuestState.Completed);

                if (!preReqQuestsCompleted)
                    return false;
            }

            if (info.Entry.PrerequisiteId != 0u && !PrerequisiteManager.Instance.Meets(player, info.Entry.PrerequisiteId))
                return false;

            if (!info.IsContract())
            {
                GameFormulaEntry entry = GameTableManager.Instance.GameFormula.GetEntry(655);
                // client also hard codes 40 if entry doesn't exist
                if (activeQuests.Count > (entry?.Dataint0 ?? 40u))
                    return false;
            }
            else
            {
                // aucune constante de repli authentique trouvée pour les slots de contrat (contrairement au cas
                // non-contrat ci-dessus, qui reflète le fallback client confirmé à 40) - 20u est un placeholder
                // non confirmé, à vérifier/ajuster si une vraie donnée apparaît.
                uint maxContractSlots = (uint)(player.Account.RewardPropertyManager.GetRewardProperty(RewardPropertyType.ActiveContractSlots)?.GetValue(0u) ?? 20u);
                if (activeQuests.Values.Count(q => q.Info.IsContract()) >= maxContractSlots)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// Add a quest from supplied quest id.
        /// </summary>
        public void QuestAdd<T>(T questId) where T : Enum
        {
            QuestAdd(questId.As<T, ushort>());
        }

        /// <summary>
        /// Add a quest from supplied quest id.
        /// </summary>
        public void QuestAdd(ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            QuestAdd(info);
        }

        /// <summary>
        /// Add a quest from supplied <see cref="IQuestInfo"/>, skipping any prerequisites checks.
        /// </summary>
        public void QuestAdd(IQuestInfo info)
        {
            // make sure player has room for all pushed items
            if (player.Inventory.GetInventorySlotsRemaining(InventoryLocation.Inventory)
                < info.Entry.PushedItemIds.Count(i => i != 0u))
            {
                player.SendGenericError(GenericError.ItemInventoryFull);
                return;
            }

            IQuest quest = GetQuest((ushort)info.Entry.Id);
            if (quest == null)
                quest = questFactory.Resolve();
            else
                QuestReset(quest);

            quest.Initialise(player, info);
            activeQuests.Add((ushort)info.Entry.Id, quest);

            // ServerQuestStateChange only tells the client the quest is now active, it doesn't describe any
            // objectives - unlike SendInitialPackets (sent at login), which explicitly lists every objective
            // for every active quest. Without this, the client never learns an objective exists until its
            // progress first changes, so quests with more than one objective only ever show the first one
            // that happens to update quickly (eg. a kill objective) in the tracker.
            foreach (IQuestObjective objective in quest)
            {
                player.Session.EnqueueMessageEncrypted(new ServerQuestObjectiveUpdate
                {
                    QuestId             = quest.Id,
                    QuestObjectiveIndex = objective.Index,
                    Completed           = objective.Progress
                });
            }

            // TODO: assumes a "complete quest X" objective is already done when X was completed before this quest was
            // accepted, this is not verified against retail behaviour but without it the quest could never be finished
            foreach (IQuestObjective objective in quest.Where(o => o.ObjectiveInfo.Type == QuestObjectiveType.CompleteQuest).ToList())
                if (completedQuests.ContainsKey((ushort)objective.ObjectiveInfo.Entry.Data))
                    quest.ObjectiveUpdate(QuestObjectiveType.CompleteQuest, objective.ObjectiveInfo.Entry.Data, 1u);

            log.LogTrace($"Accepted new quest {info.Entry.Id}.");
        }

        private void QuestReset(IQuest quest)
        {
            // remove existing quest from its current home before
            switch (quest.State)
            {
                case QuestState.Abandoned:
                    activeQuests.Remove(quest.Id);
                    break;
                case QuestState.Completed:
                    completedQuests.Remove(quest.Id);
                    break;
                case QuestState.Botched:
                case QuestState.Ignored:
                case QuestState.Mentioned:
                    inactiveQuests.Remove(quest.Id);
                    break;
            }

            if (quest.PendingDelete)
                quest.EnqueueDelete(false);

            // reset previous objective progress
            foreach (IQuestObjective objective in quest)
                objective.Progress = 0u;
        }

        /// <summary>
        /// Retry an inactive quest id that was previously failed.
        /// </summary>
        public void QuestRetry(ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId, GetQuestFlags.Inactive);
            if (quest == null)
                throw new QuestException($"Player {player.CharacterId} tried to restart quest {questId} which they don't have!");

            if (quest.State != QuestState.Botched)
                throw new QuestException($"Player {player.CharacterId} tried to restart quest {questId} which hasn't been failed!");

            QuestAdd(info, quest, null);
        }

        /// <summary>
        /// Abandon an active quest.
        /// </summary>
        public void QuestAbandon(ushort questId)
        {
            if (GlobalQuestManager.Instance.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId, GetQuestFlags.Active | GetQuestFlags.Inactive);
            if (quest == null || quest.PendingDelete)
                throw new QuestException($"Player {player.CharacterId} tried to abandon quest {questId} which they don't have!");

            if (!quest.CanAbandon())
                throw new QuestException($"Player {player.CharacterId} tried to abandon quest {questId} which can't be abandoned!");

            // EnqueueDelete only flags the quest's database row for deletion on the next save pass - it doesn't
            // touch these in-memory dictionaries, so it must never be the only thing that happens here. Without
            // this removal running unconditionally, an already-saved, deletable quest (the common case) would
            // stay keyed in activeQuests/inactiveQuests - looking still "active" server-side - until whatever
            // later triggers QuestManager.Save() happens to run.
            switch (quest.State)
            {
                case QuestState.Accepted:
                case QuestState.Achieved:
                    activeQuests.Remove(questId);
                    break;
                case QuestState.Botched:
                    inactiveQuests.Remove(quest.Id);
                    break;
            }

            // don't delete quests that have been mentioned, they may not be able to be re-collected.
            if (!quest.PendingCreate && quest.CanDelete())
                quest.EnqueueDelete(true);

            foreach (IQuestObjective objective in quest)
                objective.Progress = 0u;

            if (quest.Info.IsQuestMentioned)
            {
                quest.State = QuestState.Mentioned;
                inactiveQuests.Add(quest.Id, quest);
            }
            else
                quest.State = QuestState.Abandoned;

            log.LogTrace($"Abandoned quest {questId}.");
        }

        /// <summary>
        /// Complete all <see cref="IQuestObjective"/>'s for supplied active quest id.
        /// </summary>
        public void QuestAchieve(ushort questId)
        {
            if (GlobalQuestManager.Instance.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null || quest.PendingDelete)
                throw new QuestException($"Player {player.CharacterId} tried to achieve quest {questId} which they don't have!");

            if (quest.State != QuestState.Accepted)
                throw new QuestException($"Player {player.CharacterId} tried to achieve quest {questId} with invalid state!");

            foreach (IQuestObjectiveInfo info in quest.Info.Objectives)
                quest.ObjectiveUpdate(info.Type, info.Entry.Data, info.Entry.Count);
        }

        /// <summary>
        /// Complete single <see cref="IQuestObjective"/> for supplied active quest id.
        /// </summary>
        public void QuestAchieveObjective(ushort questId, byte index)
        {
            if (GlobalQuestManager.Instance.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null || quest.PendingDelete)
                throw new QuestException();

            if (quest.State != QuestState.Accepted)
                throw new QuestException();

            IQuestObjective objective = quest.SingleOrDefault(o => o.Index == index);
            if (objective == null)
                throw new QuestException();

            quest.ObjectiveUpdate(objective.ObjectiveInfo.Type, objective.ObjectiveInfo.Entry.Data, objective.ObjectiveInfo.Entry.Count);
        }

        /// <summary>
        /// Reset a single <see cref="IQuestObjective"/>'s progress back to zero for supplied active quest id.
        /// </summary>
        public void QuestResetObjective(ushort questId, byte index)
        {
            if (GlobalQuestManager.Instance.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null || quest.PendingDelete)
                throw new QuestException();

            IQuestObjective objective = quest.SingleOrDefault(o => o.Index == index);
            if (objective == null)
                throw new QuestException();

            quest.ResetObjective(index);
        }

        /// <summary>
        /// Complete an achieved quest supplying an optional reward and whether the quest was completed from the communicator.
        /// </summary>
        public void QuestComplete(ushort questId, ushort reward, bool communicator)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            if (DisableManager.Instance.IsDisabled(DisableType.Quest, questId))
            {
                player.SendSystemMessage($"Unable to complete quest {questId} because it is disabled.");
                return;
            }

            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null)
            {
                if (!info.IsAutoComplete())
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} which they don't have!");

                QuestAdd(questId, null);
                quest = GetQuest(questId);
                quest.State = QuestState.Achieved;
            }

            if (quest.State != QuestState.Achieved)
                throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} which wasn't complete!");

            if (communicator)
            {
                // TODO: check if this is complete, client seems to also refer to contact info
                // for more see QuestTracker:HelperShowQuestCallbackBtn in LUA which contains the logic to show the complete button in the quest tracker
                // a quest that was received from the communicator, or that can be called back from the quest tracker (flag 0x04: "Report to X via your Datachron", the callback button
                // of QuestTracker.lua): the user's quest 3673 "Contact with Thayd" (flags 0x18004) could not be completed, the click on the callback button was refused here
                if (!quest.Info.IsCommunicatorReceived() && !quest.Info.CanBeCalledBack())
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} without communicator message!");
            }
            else
            {
                if (!GlobalQuestManager.Instance.GetQuestReceivers(questId).Any(c => player.GetVisibleCreature<WorldEntity>(c).Any()))
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {questId} without any quest receiver!");
            }

            // the rewards that are items need room in the inventory: the quest stays achieved (the items were lost when the inventory was full)
            // (the quest items that are handed in leave the inventory when the quest is completed)
            if (!player.Inventory.HasRoomFor(quest.GetRewardItems(reward), (uint)quest.Info.Entry.PushedItemIds.Count(i => i != 0u)))
            {
                player.SendGenericError(GenericError.ItemInventoryFull);
                return;
            }

            quest.RewardQuest(reward);

            activeQuests.Remove(questId);
            completedQuests.Add(questId, quest);

            OnQuestCompleted(questId);
        }

        /// <summary>
        /// Complete an achieved <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public void QuestComplete<T>(T questId) where T : Enum
        {
            QuestComplete(questId.As<T, ushort>());
        }

        /// <summary>
        /// Complete an achieved <see cref="IQuest"/> from supplied quest id.
        /// </summary>
        public void QuestComplete(ushort questId)
        {
            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null)
                return;

            quest.CompleteQuest();

            activeQuests.Remove(questId);
            completedQuests.Add(questId, quest);

            OnQuestCompleted(questId);
        }

        /// <summary>
        /// Complete an achieved quest without requiring a nearby quest receiver or communicator message, for
        /// content that is authored to finish on its own once achieved (eg. scripted tutorials with no
        /// in-world receiver creature). Unlike <see cref="QuestComplete(ushort)"/> this also hands out the
        /// quest's default rewards.
        /// </summary>
        public void QuestCompleteAuto(ushort questId, ushort reward = 0)
        {
            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null || quest.State != QuestState.Achieved)
                return;

            quest.RewardQuest(reward);

            activeQuests.Remove(questId);
            completedQuests.Add(questId, quest);

            OnQuestCompleted(questId);
        }

        /// <summary>
        /// Invoked after the quest with the supplied id has been moved to the completed quests.
        /// </summary>
        private void OnQuestCompleted(ushort questId)
        {
            // quests with a "complete quest X" objective (eg. 7540 "Elderoot's Request" needs 6305 and 6306 completed)
            // have no other way of progressing, nothing else in the game raises this objective type
            ObjectiveUpdate(QuestObjectiveType.CompleteQuest, questId, 1u);

            // creatures that are only visible in a certain quest state (Creature2.PrerequisiteIdVisibility) need re-evaluating
            player.VisibilityUpdate();

            // the quest of a Path recruiter unlocks the missions of their zone
            player.PathManager.OnQuestCompleted(questId);
        }

        /// <summary>
        /// Ignore or acknowledge an inactive quest.
        /// </summary>
        public void QuestIgnore(ushort questId, bool ignored)
        {
            IQuestInfo questInfo = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (questInfo == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest((ushort)questInfo.Entry.Id);
            if (quest == null)
            {
                quest = questFactory.Resolve(); // Add quest so we can set it to ignored.
                quest.Initialise(player, questInfo);
            }
            else
                QuestReset(quest); // Removes from quest log. Might not be the cleanest way to do this?

            quest.State = ignored ? QuestState.Ignored : QuestState.Mentioned;

            inactiveQuests.Add(questId, quest);
        }

        /// <summary>
        /// Track or hide an active quest.
        /// </summary>
        public void QuestTrack(ushort questId, bool tracked)
        {
            if (GlobalQuestManager.Instance.GetQuestInfo(questId) == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId, GetQuestFlags.Active);
            if (quest == null)
                throw new QuestException($"Player {player.CharacterId} tried to track quest {questId} which they don't have!");

            if (quest.State != QuestState.Accepted && quest.State != QuestState.Achieved)
                throw new QuestException($"Player {player.CharacterId} tried to track quest {questId} with invalid state!");

            if (tracked)
                quest.Flags |= QuestStateFlags.Tracked;
            else
                quest.Flags &= ~QuestStateFlags.Tracked;

            // the client rebuilds its tracker widget for this quest from scratch on a track/untrack toggle,
            // same as it does on initial accept (see the matching comment/loop in QuestAdd) - without
            // re-sending every objective's current progress here, the freshly rebuilt widget has nothing to
            // show until an objective's progress happens to change again, so re-tracking a quest makes its
            // objectives appear to vanish instead of reappearing with their current values.
            if (tracked)
            {
                foreach (IQuestObjective objective in quest)
                {
                    player.Session.EnqueueMessageEncrypted(new ServerQuestObjectiveUpdate
                    {
                        QuestId             = quest.Id,
                        QuestObjectiveIndex = objective.Index,
                        Completed           = objective.Progress
                    });
                }
            }

            log.LogTrace($"Updated tracked state of quest {questId} to {tracked}.");
        }

        /// <summary>
        /// Share supplied quest with another <see cref="IPlayer"/>.
        /// </summary>
        public void QuestShare(ushort questId)
        {
            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null)
                throw new ArgumentException($"Invalid quest {questId}!");

            IQuest quest = GetQuest(questId);
            if (quest == null)
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} which they don't have!");

            if (!quest.CanShare())
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} which can't be shared!");

            if (player.TargetGuid == null)
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} without a target!");

            IPlayer recipient = player.GetVisible<IPlayer>(player.TargetGuid.Value);
            if (recipient == null)
                throw new QuestException($"Player {player.CharacterId} tried to share quest {questId} to an invalid player!");

            recipient.QuestManager.QuestShareReceive(questId, player.Guid);

            recipient.Session.EnqueueMessageEncrypted(new ServerQuestShared
            {
                SharerUnitId = player.Guid,
                QuestId      = questId
            });

            log.LogTrace($"Shared quest {questId} with player {recipient.Name}.");
        }

        /// <summary>
        /// Accept or deny a shared quest from another <see cref="IPlayer"/>.
        /// </summary>
        public void QuestShareResult(ushort questId, bool result)
        {
            if (!pendingSharedQuests.Remove(questId, out uint sharerGuid))
                return; // pas de partage en attente correspondant - réponse client obsolète/dupliquée

            if (!result)
                return;

            // re-résout l'expéditeur de la même façon que QuestShare() (visibilité, pas groupe) - limite
            // délibérée déjà présente dans QuestShare, cohérente avec l'absence de roster de groupe côté WorldServer
            IPlayer sharer = player.GetVisible<IPlayer>(sharerGuid);
            if (sharer == null || !sharer.QuestManager.CanShareQuest(questId))
                return;

            IQuestInfo info = GlobalQuestManager.Instance.GetQuestInfo(questId);
            if (info == null || !MeetsPrerequisites(info))
                return;

            QuestAdd(info);
        }

        /// <summary>
        /// Record that supplied quest id was shared with this <see cref="IPlayer"/> by the <see cref="IPlayer"/> with supplied Guid, pending an accept/decline response.
        /// </summary>
        public void QuestShareReceive(ushort questId, uint sharerGuid)
        {
            pendingSharedQuests[questId] = sharerGuid;
        }

        /// <summary>
        /// Returns if the supplied active/achieved/completed quest can still be shared by this <see cref="IPlayer"/>.
        /// </summary>
        public bool CanShareQuest(ushort questId)
        {
            IQuest quest = GetQuest(questId);
            return quest != null && quest.CanShare();
        }

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        public void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress)
        {
            // it is possible for an objective update to achieve a quest which has auto complete
            // this may start a new quest right away
            foreach (IQuest quest in activeQuests.Values.ToList())
                quest.ObjectiveUpdate(type, data, progress);
        }

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s of the supplied <see cref="QuestObjectiveType"/> that are about the supplied target group with progress.
        /// </summary>
        public void ObjectiveUpdateTargetGroup(QuestObjectiveType type, uint targetGroupId, uint progress)
        {
            foreach (IQuest quest in activeQuests.Values.ToList())
                quest.ObjectiveUpdateTargetGroup(type, targetGroupId, progress);
        }

        /// <summary>
        /// Tick the entry of the supplied index of any checklist <see cref="IQuestObjective"/> of the supplied target group of the active quests.
        /// </summary>
        public void ObjectiveUpdateChecklist(uint targetGroupId, uint index)
        {
            foreach (IQuest quest in activeQuests.Values.ToList())
                quest.ObjectiveUpdateChecklist(targetGroupId, index);
        }

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s of the supplied <see cref="QuestObjectiveType"/> whose reward pane target group is the supplied one with progress.
        /// Returns whether the progress of an objective changed.
        /// </summary>
        public bool ObjectiveUpdateRewardPane(QuestObjectiveType type, uint targetGroupId, uint progress)
        {
            bool changed = false;
            foreach (IQuest quest in activeQuests.Values.ToList())
                changed |= quest.ObjectiveUpdateRewardPane(type, targetGroupId, progress);

            return changed;
        }

        /// <summary>
        /// Update any active quest <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        public void ObjectiveUpdate(uint id, uint progress)
        {
            foreach (IQuest quest in activeQuests.Values.ToList())
                quest.ObjectiveUpdate(id, progress);
        }
    }
}
