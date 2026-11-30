using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Quest;
using NexusForever.Game.Static.Quest;
using NexusForever.GameTable.Model;
using NexusForever.Shared.Game;

namespace NexusForever.Game.Quest
{
    public class QuestObjective : IQuestObjective
    {
        [Flags]
        public enum QuestObjectiveSaveMask
        {
            None     = 0x00,
            Create   = 0x01,
            Progress = 0x02,
            Timer    = 0x04
        }

        public IQuestInfo QuestInfo { get; }
        public IQuestObjectiveInfo ObjectiveInfo { get; }

        public byte Index { get; }

        public uint Progress
        {
            get => progress;
            set
            {
                saveMask |= QuestObjectiveSaveMask.Progress;
                progress = value;
            }
        }

        private uint progress;

        public uint? Timer
        {
            get => timer;
            set
            {
                saveMask |= QuestObjectiveSaveMask.Timer;
                timer = value;
            }
        }

        private uint? timer;

        /// <summary>
        /// Return if this <see cref="IQuestObjective"/>'s timer has expired.
        /// </summary>
        public bool IsExpired => objectiveTimer?.HasElapsed ?? false;

        private UpdateTimer objectiveTimer;

        private QuestObjectiveSaveMask saveMask;

        private readonly IPlayer player;

        /// <summary>
        /// Create a new <see cref="IQuestObjective"/> from an existing database model.
        /// </summary>
        public QuestObjective(IPlayer owner, IQuestInfo questInfo, IQuestObjectiveInfo objectiveInfo, CharacterQuestObjectiveModel model)
        {
            player        = owner;

            QuestInfo     = questInfo;
            ObjectiveInfo = objectiveInfo;
            Index         = model.Index;
            progress      = model.Progress;
            timer         = model.Timer;

            if (timer != null)
                objectiveTimer = new UpdateTimer(timer.Value / 1000d);
        }

        /// <summary>
        /// Create a new <see cref="IQuestObjective"/> from supplied <see cref="QuestObjectiveEntry"/>.
        /// </summary>
        public QuestObjective(IPlayer owner, IQuestInfo questInfo, IQuestObjectiveInfo objectiveInfo, byte index)
        {
            player        = owner;

            QuestInfo     = questInfo;
            ObjectiveInfo = objectiveInfo;
            Index         = index;

            if (objectiveInfo.Entry.MaxTimeAllowedMS != 0u)
            {
                objectiveTimer = new UpdateTimer(objectiveInfo.Entry.MaxTimeAllowedMS / 1000d);
                Timer = (uint)(objectiveTimer.Time * 1000d);
            }

            saveMask = QuestObjectiveSaveMask.Create;
        }

        public void Save(CharacterContext context)
        {
            if (saveMask == QuestObjectiveSaveMask.None)
                return;

            if ((saveMask & QuestObjectiveSaveMask.Create) != 0)
            {
                context.Add(new CharacterQuestObjectiveModel
                {
                    Id       = player.CharacterId,
                    QuestId  = (ushort)QuestInfo.Entry.Id,
                    Index    = Index,
                    Progress = Progress,
                    Timer    = Timer
                });
            }
            else
            {
                var model = new CharacterQuestObjectiveModel
                {
                    Id      = player.CharacterId,
                    QuestId = (ushort)QuestInfo.Entry.Id,
                    Index   = Index
                };

                EntityEntry<CharacterQuestObjectiveModel> entity = context.Entry(model);
                if ((saveMask & QuestObjectiveSaveMask.Progress) != 0)
                {
                    model.Progress = Progress;
                    entity.Property(p => p.Progress).IsModified = true;
                }

                if ((saveMask & QuestObjectiveSaveMask.Timer) != 0)
                {
                    model.Timer = Timer;
                    entity.Property(p => p.Timer).IsModified = true;
                }
            }

            saveMask = QuestObjectiveSaveMask.None;
        }

        public void Update(double lastTick)
        {
            if (objectiveTimer != null)
            {
                objectiveTimer.Update(lastTick);
                Timer = (uint)(objectiveTimer.Time * 1000d);
            }
        }

        private bool IsDynamic()
        {
            // dynamic objectives have their progress based on percentage rather than count. Reverse-engineered
            // against Kill-type objectives only. VirtualCollect was added here for one session (see git blame)
            // on the theory that the client expects the same 0-1000 scaled value for any multi-count objective -
            // that was wrong: QuestTracker.lua's own progress bar does `SetMax(nNeeded); SetProgress(nCompleted)`
            // and completion is `nCompleted >= nNeeded` using the *raw* Count from the client's own quest data,
            // not a percentage. Sending a 0-1000-scaled value for VirtualCollect made every objective with
            // Count < 1000 (i.e. all of them) look instantly over-complete after a single update - confirmed
            // live against quest 8804 "The Arboretum" (Count 8): first kill sent 125/1000, which is >= 8.
            return ObjectiveInfo.Type is QuestObjectiveType.KillCreature
                    or QuestObjectiveType.KillTargetGroups
                    or QuestObjectiveType.Unknown15
                    or QuestObjectiveType.KillTargetGroup
                    or QuestObjectiveType.KillCreature2
                && ObjectiveInfo.Entry.Count > 1u
                && !ObjectiveInfo.HasUnknown0200();
        }

        /// <summary>
        /// Whether the objective is a checklist of the entities of a target group (<see cref="QuestObjectiveType.ActivateTargetGroupChecklist"/>), whose progress is a bit for each entry.
        /// </summary>
        /// <remarks>
        /// Found with the user on the quests "Fiery Distraction" (3886, burn 3 Skeech huts of 9) and "Contact with Thayd" (3673, light the 3 signal flares): they ended at "66%" and could not be
        /// finished. The progress was a count (1, 2, 3) but the client reads a checklist as a bit for each entry (the entity of an entry has its <c>QuestChecklistIdx</c> for that, like the
        /// datacubes and the achievements do): a count of 3 is the bits 0 and 1, two entries of three, 66%. The progress is now the entries that were ticked and the objective is complete
        /// when as many as it needs (its Count) are.
        /// The objectives of the type 10 that have a target group are the same: "Overload the Dominion Cannon" of "Shellshock!" (3487, 4 cannons that have the checklist indexes 0 to 3 in the
        /// sniff) stayed at 25% (the user activated one cannon seven times and another one: the count was 4, which the client reads as the bit 2).
        /// </remarks>
        private bool IsChecklist => ObjectiveInfo.Type == QuestObjectiveType.ActivateTargetGroupChecklist
            || (ObjectiveInfo.Type == QuestObjectiveType.Unknown10 && ObjectiveInfo.Entry.Data != 0u);

        /// <summary>
        /// Return if the objective has been completed.
        /// </summary>
        public bool IsComplete()
        {
            if (IsChecklist)
                return System.Numerics.BitOperations.PopCount(progress) >= ObjectiveInfo.Entry.Count;

            return progress >= GetMaxValue();
        }

        private uint GetMaxValue()
        {
            return IsDynamic() ? 1000u : ObjectiveInfo.Entry.Count;
        }

        /// <summary>
        /// Update object progress with supplied update.
        /// </summary>
        public void ObjectiveUpdate(uint update)
        {
            // a checklist counts entries: what is not told which one is ticked ticks the next free ones (a script that gives one more, a completion that gives the Count)
            if (IsChecklist)
            {
                AddChecklistEntries(update);
                return;
            }

            if (IsDynamic())
                update = (uint)(((float)update / ObjectiveInfo.Entry.Count) * 1000f);

            Progress = Math.Min(progress + update, GetMaxValue());
        }

        /// <summary>
        /// Tick the entry of the supplied index of the checklist, the one of the entity that was activated (<c>QuestChecklistIdx</c>).
        /// </summary>
        /// <remarks>
        /// The index 0 is also what an entity has when the data does not give it one (the entities that no sniff placed), so an entry 0 that is already ticked takes the next free one: it
        /// counts as before for those entities, the activations of the entities that have their index count once each.
        /// </remarks>
        public void ObjectiveUpdateChecklist(uint index)
        {
            if (!IsChecklist)
            {
                ObjectiveUpdate(1u);
                return;
            }

            if (index < 32u && (progress & (1u << (int)index)) == 0u)
                Progress = progress | (1u << (int)index);
            else if (index == 0u)
                AddChecklistEntries(1u);
        }

        private void AddChecklistEntries(uint count)
        {
            uint ticked = progress;
            for (int entry = 0; entry < 32 && count > 0u; entry++)
            {
                if ((ticked & (1u << entry)) != 0u)
                    continue;

                ticked |= 1u << entry;
                count--;
            }

            Progress = ticked;
        }

       
        public void Complete()
        {
            if (IsChecklist)
            {
                int missing = (int)ObjectiveInfo.Entry.Count - System.Numerics.BitOperations.PopCount(progress);
                if (missing > 0)
                    AddChecklistEntries((uint)missing);

                return;
            }

            Progress = GetMaxValue();
        }
    }
}
