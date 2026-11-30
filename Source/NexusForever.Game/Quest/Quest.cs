using System.Collections;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.Logging;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Achievement;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable.Model;
using NexusForever.Network.World.Message.Model;
using NexusForever.Network.World.Message.Static;
using NexusForever.Script;
using NexusForever.Script.Template;
using NexusForever.Script.Template.Collection;
using NexusForever.Shared;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Quest
{
    public class Quest : IQuest
    {
        [Flags]
        private enum QuestSaveMask
        {
            None   = 0x00,
            Create = 0x01,
            State  = 0x02,
            Flags  = 0x04,
            Reset  = 0x08,
            Delete = 0x10,
            Timer  = 0x20
        }

        public ushort Id => (ushort)Info.Entry.Id;
        public IQuestInfo Info { get; private set; }

        public QuestState State
        {
            get => state;
            set
            {
                QuestState oldState = state;

                state = value;
                saveMask |= QuestSaveMask.State;

                OnStateChange(oldState);
            }
        }

        private QuestState state;

        public QuestStateFlags Flags
        {
            get => flags;
            set
            {
                flags = value;
                saveMask |= QuestSaveMask.Flags;
            }
        }

        private QuestStateFlags flags;

        public uint? Timer
        {
            get => timer;
            set
            {
                timer = value;
                saveMask |= QuestSaveMask.Timer;
            }
        }

        private uint? timer;

        public DateTime? Reset
        {
            get => reset;
            set
            {
                reset = value;
                saveMask |= QuestSaveMask.Reset;
            }
        }

        private DateTime? reset;

        /// <summary>
        /// Returns if <see cref="IQuest"/> is enqueued to be saved to the database.
        /// </summary>
        public bool PendingCreate => (saveMask & QuestSaveMask.Create) != 0;

        /// <summary>
        /// Returns if <see cref="IQuest"/> is enqueued to be deleted from the database.
        /// </summary>
        public bool PendingDelete => (saveMask & QuestSaveMask.Delete) != 0;

        private QuestSaveMask saveMask;

        private IPlayer player;
        public IPlayer Player => player;
        private readonly List<IQuestObjective> objectives = [];

        private UpdateTimer questTimer;

        private IScriptCollection scriptCollection;


        #region Dependency Injection

        private readonly ILogger<Quest> log;
        private readonly IScriptManager scriptManager;

        public Quest(
            ILogger<Quest> log,
            IScriptManager scriptManager)
        {
            this.log           = log;
            this.scriptManager = scriptManager;
        }

        #endregion

        /// <summary>
        /// Create a new <see cref="IQuest"/> from an existing database model.
        /// </summary>
        public void Initialise(IPlayer owner, IQuestInfo info, CharacterQuestModel model)
        {
            player = owner;
            Info   = info;
            State  = (QuestState)model.State;
            flags  = (QuestStateFlags)model.Flags;
            timer  = model.Timer;
            reset  = model.Reset;

            if (timer != null)
                questTimer = new UpdateTimer(timer.Value);

            foreach (CharacterQuestObjectiveModel objectiveModel in model.QuestObjective)
                objectives.Add(new QuestObjective(player, info, info.Objectives[objectiveModel.Index], objectiveModel));

            // an active quest saved without some of its objectives (their rows were lost by character saves that failed, see Initialise)
            // would stay broken for good, the tracker only lists the objectives it knows. Re-create the missing ones, completed when the
            // quest itself already is, so the player doesn't have to abandon and retake it.
            if (State is QuestState.Accepted or QuestState.Achieved)
            {
                for (byte i = 0; i < info.Objectives.Count; i++)
                {
                    if (objectives.Any(o => o.Index == i))
                        continue;

                    var objective = new QuestObjective(player, info, info.Objectives[i], i);
                    if (State == QuestState.Achieved)
                        objective.Complete();

                    objectives.Add(objective);
                    log.LogWarning($"Quest {info.Entry.Id} of character {player.CharacterId} had no saved objective {i}, created it.");
                }

                objectives.Sort((a, b) => a.Index.CompareTo(b.Index));
            }

            scriptCollection = scriptManager.InitialiseOwnedCollection<IQuest>(this);
            scriptManager.InitialiseOwnedScripts<IQuest>(scriptCollection, info.Entry.Id);
        }

        /// <summary>
        /// Create a new <see cref="IQuest"/> from supplied <see cref="IQuestInfo"/>.
        /// </summary>
        public void Initialise(IPlayer owner, IQuestInfo info)
        {
            // QuestManager.QuestAdd initialises a quest the player already knows (mentioned by a communicator message, abandoned, botched...)
            // again when it is accepted. Such a quest already has its objectives, and either a database row or a pending create for it.
            bool known         = player != null;
            bool pendingCreate = PendingCreate;

            player = owner;
            Info   = info;
            flags |= QuestStateFlags.Tracked;
            State  = QuestState.Accepted;

            // newly accepted quests are tracked by default (matches authentic client behaviour - the player
            // can untrack manually afterwards). QuestTracker.lua's DrawQuest() bails out entirely for a quest
            // that isn't tracked, so without this the sidebar tracker never shows or refreshes it at all, even
            // though objective progress is otherwise updating correctly server-side.
            flags = QuestStateFlags.Tracked;

            // keep the objectives the quest already has (QuestManager.QuestReset has cleared their progress): adding a second set made two
            // instances for every (character, quest, index) key, which made the next character save throw "cannot be tracked" or insert
            // duplicate rows and, since the save masks are cleared before the database write, left every later quest save failing
            for (byte i = 0; i < info.Objectives.Count; i++)
                if (!objectives.Any(o => o.Index == i))
                    objectives.Add(new QuestObjective(player, info, info.Objectives[i], i));

            if (objectives.Count == 0)
                State = QuestState.Achieved;

            InitialiseItems();
            InitialiseTimers();

            player.VisibilityUpdate();

            // a known quest whose row already exists in the database is updated, creating it again would insert a duplicate key
            saveMask = known && !pendingCreate
                ? QuestSaveMask.State | QuestSaveMask.Flags | QuestSaveMask.Reset | QuestSaveMask.Timer
                : QuestSaveMask.Create;

            scriptCollection = scriptManager.InitialiseOwnedCollection<IQuest>(this);
            scriptManager.InitialiseOwnedScripts<IQuest>(scriptCollection, info.Entry.Id);
        }

        private void InitialiseItems()
        {
            for (int i = 0; i < Info.Entry.PushedItemIds.Length; i++)
            {
                uint itemId = Info.Entry.PushedItemIds[i];
                if (itemId != 0u)
                    player.Inventory.ItemCreate(InventoryLocation.Inventory, itemId, Info.Entry.PushedItemCounts[i]);
            }

            // TODO: virtual items
        }

        private void InitialiseTimers()
        {
            if (Info.Entry.MaxTimeAllowedMS != 0u)
            {
                questTimer = new UpdateTimer(Info.Entry.MaxTimeAllowedMS / 1000d);
                Timer = (uint)(questTimer.Time * 1000d);
            }

            // les timers d'objectif s'initialisent eux-mêmes dans le constructeur de QuestObjective,
            // appelé avant InitialiseTimer() - rien à faire ici.
        }

        public void Dispose()
        {
            if (scriptCollection != null)
                scriptManager.Unload(scriptCollection);

            scriptCollection = null;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask != QuestSaveMask.None)
            {
                if ((saveMask & QuestSaveMask.Create) != 0)
                {
                    context.Add(new CharacterQuestModel
                    {
                        Id      = player.CharacterId,
                        QuestId = Id,
                        State   = (byte)State,
                        Flags   = (byte)Flags,
                        Timer   = Timer,
                        Reset   = Reset
                    });
                }
                else if ((saveMask & QuestSaveMask.Delete) != 0)
                {
                    var model = new CharacterQuestModel
                    {
                        Id      = player.CharacterId,
                        QuestId = Id
                    };

                    context.Entry(model).State = EntityState.Deleted;
                }
                else
                {
                    var model = new CharacterQuestModel
                    {
                        Id      = player.CharacterId,
                        QuestId = Id
                    };

                    EntityEntry<CharacterQuestModel> entity = context.Attach(model);
                    if ((saveMask & QuestSaveMask.State) != 0)
                    {
                        model.State = (byte)State;
                        entity.Property(p => p.State).IsModified = true;
                    }

                    if ((saveMask & QuestSaveMask.Flags) != 0)
                    {
                        model.Flags = (byte)Flags;
                        entity.Property(p => p.Flags).IsModified = true;
                    }

                    if ((saveMask & QuestSaveMask.Reset) != 0)
                    {
                        model.Reset = Reset;
                        entity.Property(p => p.Reset).IsModified = true;
                    }

                    if ((saveMask & QuestSaveMask.Timer) != 0)
                    {
                        model.Timer = Timer;
                        entity.Property(p => p.Timer).IsModified = true;
                    }
                }

                saveMask = QuestSaveMask.None;
            }

            foreach (IQuestObjective objective in objectives)
                objective.Save(context);
        }

        public void Update(double lastTick)
        {
            scriptCollection?.Invoke<IUpdate>(s => s.Update(lastTick));

            if (questTimer != null)
            {
                questTimer.Update(lastTick);
                Timer = (uint)(questTimer.Time * 1000d);

                if (questTimer.HasElapsed)
                {
                    // ran out of time to complete quest
                    State = QuestState.Botched;
                    questTimer = null;
                }
            }

            foreach (IQuestObjective objective in objectives)
            {
                objective.Update(lastTick);
                if (objective.IsExpired)
                {
                    // pas d'état d'échec par objectif dans QuestState - décision de premier jet, à vérifier en jeu -
                    // fait échouer toute la quête via le même chemin Botched qu'un timer de quête entière expiré.
                    State = QuestState.Botched;
                    break;
                }
            }
        }

        /// <summary>
        /// Enqueue <see cref="IQuest"/> to be deleted from the database.
        /// </summary>
        public void EnqueueDelete(bool set)
        {
            if (set)
                saveMask |= QuestSaveMask.Delete;
            else
                saveMask &= ~QuestSaveMask.Delete;
        }

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be deleted.
        /// </summary>
        public bool CanDelete()
        {
            return Info.IsQuestMentioned != true;
        }

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be abandoned.
        /// </summary>
        public bool CanAbandon()
        {
            if (State != QuestState.Botched && Info.CannotAbandon())
                return false;

            if (State == QuestState.Achieved && Info.CannotAbandonWhenAchieved())
                return false;

            return true;
        }

        /// <summary>
        /// Returns if <see cref="IQuest"/> can be shared with another <see cref="IPlayer"/>.
        /// </summary>
        public bool CanShare()
        {
            if (Info.Entry.QuestShareEnum == 0u)
                return false;

            return State is QuestState.Accepted or QuestState.Achieved or QuestState.Completed;
        }

        /// <summary>
        /// Returns the owner <see cref="IPlayer"/> of the <see cref="IQuest"/>.
        /// </summary>
        public IPlayer GetOwner()
        {
            return player;
        }

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied id.
        /// </summary>
        public IQuestObjective GetQuestObjective(uint id)
        {
            return objectives.SingleOrDefault(o => o.ObjectiveInfo.Id == id);
        }

        /// <summary>
        /// Return the <see cref="IQuestObjective"/> with the supplied index.
        /// </summary>
        public IQuestObjective GetQuestObjectiveByIndex(byte index)
        {
            return objectives.SingleOrDefault(o => o.Index == index);
        }

        /// <summary>
        /// Complete the <see cref="IQuest"/> without rewards.
        /// </summary>
        public void CompleteQuest()
        {
            if (State != QuestState.Achieved)
                return;

            // reclaim any quest specific items
            for (int i = 0; i < Info.Entry.PushedItemIds.Length; i++)
            {
                uint itemId = Info.Entry.PushedItemIds[i];
                if (itemId != 0u)
                    player.Inventory.ItemDelete(itemId, Info.Entry.PushedItemCounts[i]);
            }

            State = QuestState.Completed;

            // mark repeatable quests for reset
            switch ((QuestRepeatPeriod)Info.Entry.QuestRepeatPeriodEnum)
            {
                case QuestRepeatPeriod.Daily:
                    Reset = GlobalQuestManager.Instance.NextDailyReset;
                    break;
                case QuestRepeatPeriod.Weekly:
                    Reset = GlobalQuestManager.Instance.NextWeeklyReset;
                    break;
            }

            player.AchievementManager.CheckAchievements(player, AchievementType.QuestComplete, Info.Entry.Id);
            player.AchievementManager.CheckAchievements(player, AchievementType.QuestChecklist, Info.Entry.Id);
        }

        /// <summary>
        /// Complete the <see cref="IQuest"/> with the specified reward.
        /// </summary>
        public void RewardQuest(ushort reward)
        {
            if (State != QuestState.Achieved)
                return;

            // Handle all Rewards that are not chosen
            foreach (Quest2RewardEntry rewardEntry in Info.Rewards.Values.Where(x => x.Flags == 0))
                RewardQuest(rewardEntry);

            // Handle any chosen rewards
            if (reward != 0)
            {
                if (!Info.Rewards.TryGetValue(reward, out Quest2RewardEntry entry))
                    throw new QuestException($"Player {player.CharacterId} tried to complete quest {Info.Entry.Id} with invalid reward!");

                // TODO: make sure reward is valid for player, some rewards are conditional

                RewardQuest(entry);
            }

            // TODO: fixed rewards

            uint experience = Info.GetRewardExperience();
            if (experience != 0u)
                player.XpManager.GrantXp(experience, ExpReason.Quest);

            uint money = Info.GetRewardMoney();
            if (money != 0u)
                player.CurrencyManager.CurrencyAddAmount(CurrencyType.Credits, money);

            CompleteQuest();
        }

        private void RewardQuest(Quest2RewardEntry entry)
        {
            switch ((QuestRewardType)entry.Quest2RewardTypeId)
            {
                case QuestRewardType.Item:
                    player.Inventory.ItemCreate(InventoryLocation.Inventory, entry.ObjectId, entry.ObjectAmount);
                    break;
                case QuestRewardType.Money:
                    player.CurrencyManager.CurrencyAddAmount((CurrencyType)entry.ObjectId, entry.ObjectAmount);
                    break;
                default:
                {
                    log.LogWarning($"Unhandled quest reward type {entry.Quest2RewardTypeId}!");
                    break;
                }
            }

            log.LogTrace($"Recieved quest reward, type: {(QuestRewardType)entry.Quest2RewardTypeId}, objectId: {entry.ObjectId}, amount: {entry.ObjectAmount}.");
        }

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied <see cref="QuestObjectiveType"/> and data with progress.
        /// </summary>
        public void ObjectiveUpdate(QuestObjectiveType type, uint data, uint progress)
        {
            UpdateObjectives(o => o.ObjectiveInfo.Entry.Type == (uint)type && o.ObjectiveInfo.Entry.Data == data, progress);
        }

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s of the supplied <see cref="QuestObjectiveType"/> that are about the supplied target group with progress, for an activation of one of its creatures.
        /// </summary>
        /// <remarks>
        /// An objective is about a target group when its data is the target group (eg. "Rescue the captive Exile soldiers" of quest 3781, "Overload the Dominion cannons" of quest 3487) or when
        /// it has no data and the target group is its reward pane one (eg. "Rescue the Exile prisoners" of quest 3668, "Activate the ship controls" of quest 3963): a creature id never
        /// matches those, the dispatch by creature id of an activation does not reach them.
        /// </remarks>
        public void ObjectiveUpdateTargetGroup(QuestObjectiveType type, uint targetGroupId, uint progress)
        {
            UpdateObjectives(o =>
            {
                QuestObjectiveEntry entry = o.ObjectiveInfo.Entry;
                if (entry.Type != (uint)type)
                    return false;

                return entry.Data == 0u
                    ? entry.TargetGroupIdRewardPane == targetGroupId
                    : entry.Data == targetGroupId && (entry.TargetGroupIdRewardPane == 0u || entry.TargetGroupIdRewardPane == targetGroupId);
            }, progress);
        }

        /// <summary>
        /// Return the item rewards (item id and amount) that completing the quest with the supplied chosen reward gives: the ones that are not chosen and the chosen one.
        /// </summary>
        public IEnumerable<(uint ItemId, uint Count)> GetRewardItems(ushort reward)
        {
            var rewards = Info.Rewards.Values.Where(x => x.Flags == 0).ToList();
            if (reward != 0 && Info.Rewards.TryGetValue(reward, out Quest2RewardEntry chosen))
                rewards.Add(chosen);

            return rewards
                .Where(r => (QuestRewardType)r.Quest2RewardTypeId == QuestRewardType.Item)
                .Select(r => (r.ObjectId, r.ObjectAmount))
                .ToList();
        }

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s of the supplied <see cref="QuestObjectiveType"/> whose reward pane target group is the supplied one with progress.
        /// Returns whether the progress of an objective changed.
        /// </summary>
        /// <remarks>
        /// For the objectives that collect a virtual item from the objects of the world ("Gather Exile Supplies from the Exile Supply Crates scattered outside of Settler's Reach", quest 3741):
        /// the data of the objective is the virtual item, and the objects that give it are the creatures of its reward pane target group (236 of the 709 collect objectives of the client data).
        /// </remarks>
        public bool ObjectiveUpdateRewardPane(QuestObjectiveType type, uint targetGroupId, uint progress)
        {
            if (targetGroupId == 0u)
                return false;

            return UpdateObjectives(o => o.ObjectiveInfo.Entry.Type == (uint)type && o.ObjectiveInfo.Entry.TargetGroupIdRewardPane == targetGroupId, progress);
        }

        /// <summary>
        /// Tick the entry of the supplied index of any checklist <see cref="IQuestObjective"/> of the supplied target group: the activation of an entity of that group with that checklist index.
        /// </summary>
        public void ObjectiveUpdateChecklist(uint targetGroupId, uint index)
        {
            UpdateObjectives(o => (o.ObjectiveInfo.Entry.Type == (uint)QuestObjectiveType.ActivateTargetGroupChecklist || o.ObjectiveInfo.Entry.Type == (uint)QuestObjectiveType.Unknown10)
                && o.ObjectiveInfo.Entry.Data == targetGroupId, index, true);
        }

        private bool UpdateObjectives(Func<IQuestObjective, bool> match, uint progress, bool checklistEntry = false)
        {
            if (PendingDelete)
                return false;

            if (State == QuestState.Achieved)
                return false;

            bool anyProgressChanged = false;

            // Order in reverse Index so that sequential steps don't completed by the same action
            foreach (IQuestObjective objective in objectives
                .Where(match)
                .OrderByDescending(o => o.Index))
            {
                if (objective.IsComplete())
                    continue;

                if (!CanUpdateObjective(objective))
                    continue;

                uint oldProgress = objective.Progress;
                if (checklistEntry)
                    objective.ObjectiveUpdateChecklist(progress);
                else
                    objective.ObjectiveUpdate(progress);

                if (objective.Progress != oldProgress)
                    anyProgressChanged = true;

                scriptCollection?.Invoke<IQuestScript>(s => s.OnObjectiveUpdate(objective));
            }

            player.VisibilityUpdate();
            // resend every objective's current progress, not just the one(s) that changed above - the
            // same full resync QuestAdd/QuestTrack already do. A lone update for just the changed index
            // left the client's tracker sidebar and monster "!" markers stuck on stale data until an
            // unrelated track/untrack toggle forced a full resend - confirmed live against quest 8804.
            if (anyProgressChanged)
                foreach (IQuestObjective objective in objectives)
                    SendQuestObjectiveUpdate(objective);

            // TODO: Should you be able to complete optional objectives after required are completed?
            if (RequiredObjectivesComplete())
                CompleteOptionalObjectives();

            // an objective script can complete the last objective from inside the update above (nested), which already achieved the quest
            if (State != QuestState.Achieved && objectives.All(o => o.IsComplete()))
                State = QuestState.Achieved;

            return anyProgressChanged;
        }

        /// <summary>
        /// Update any <see cref="IQuestObjective"/>'s with supplied ID with progress.
        /// </summary>
        public void ObjectiveUpdate(uint id, uint progress)
        {
            if (PendingDelete)
                return;

            if (State == QuestState.Achieved)
                return;

            IQuestObjective objective = GetQuestObjective(id);
            if (objective == null)
                return;

            if (objective.IsComplete())
                return;

            if (!CanUpdateObjective(objective))
                return;

            uint oldProgress = objective.Progress;
            objective.ObjectiveUpdate(progress);

            scriptCollection?.Invoke<IQuestScript>(s => s.OnObjectiveUpdate(objective));

            player.VisibilityUpdate();
            // see the comment in the type/data overload above for why every objective is resent here
            if (objective.Progress != oldProgress)
                foreach (IQuestObjective o in objectives)
                    SendQuestObjectiveUpdate(o);

            // TODO: Should you be able to complete optional objectives after required are completed?
            if (RequiredObjectivesComplete())
                CompleteOptionalObjectives();

            // an objective script can complete the last objective from inside the update above (nested), which already achieved the quest
            if (State != QuestState.Achieved && objectives.All(o => o.IsComplete()))
                State = QuestState.Achieved;
        }

        /// <summary>
        /// Reset progress on the <see cref="IQuestObjective"/> at the supplied index back to zero, reverting
        /// this quest's own <see cref="QuestState"/> back to Accepted if it had already reached Achieved -
        /// otherwise <see cref="ObjectiveUpdate(uint, uint)"/>'s early-return on Achieved would silently
        /// ignore every future update even after the objective's own progress is back at zero.
        /// </summary>
        public void ResetObjective(byte index)
        {
            if (PendingDelete)
                return;

            IQuestObjective objective = objectives.SingleOrDefault(o => o.Index == index);
            if (objective == null)
                return;

            objective.Progress = 0;

            if (State == QuestState.Achieved)
                State = QuestState.Accepted;

            SendQuestObjectiveUpdate(objective);
        }

        private bool CanUpdateObjective(IQuestObjective objective)
        {
            if (objective.ObjectiveInfo.IsSequential())
            {
                for (int i = 0; i < objective.Index; i++)
                    if (!objectives[i].IsComplete())
                        return false;
            }

            // TODO: client also checks objective flags 1 and 8 in the same function
            return true;
        }

        private bool RequiredObjectivesComplete()
        {
            return objectives
                .Where(o => !o.ObjectiveInfo.IsOptional())
                .All(o => o.IsComplete());
        }

        private void CompleteOptionalObjectives()
        {
            foreach (IQuestObjective objective in objectives
                .Where(o => o.ObjectiveInfo.IsOptional() && !o.IsComplete()))
            {
                objective.Complete();
                SendQuestObjectiveUpdate(objective);
            }
        }

        private void SendQuestObjectiveUpdate(IQuestObjective objective)
        {
            // Only update objectives if the state isn't complete. Some scripts will complete quest without objective update.
            if (State == QuestState.Completed)
                return;

            player.Session.EnqueueMessageEncrypted(new ServerQuestObjectiveUpdate
            {
                QuestId   = Id,
                QuestObjectiveIndex     = objective.Index,
                Completed = objective.Progress
            });
        }

        /// <summary>
        /// Invoked when <see cref="QuestState"/> for <see cref="IQuest"/> is updated.
        /// </summary>
        private void OnStateChange(QuestState oldState)
        {
            player.Session.EnqueueMessageEncrypted(new ServerQuestStateChange
            {
                QuestId    = Id,
                QuestState = State
            });

            // check if this quest and state is a trigger for a new communicator message
            foreach (ICommunicatorMessage message in GlobalQuestManager.Instance.GetQuestCommunicatorQuestStateTriggers(Id, state))
                if (message.Meets(player))
                    player.QuestManager.QuestMention(message.QuestId);

            scriptCollection?.Invoke<IQuestScript>(s => s.OnQuestStateChange(State, oldState));
        }

        public IEnumerator<IQuestObjective> GetEnumerator()
        {
            return objectives.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
