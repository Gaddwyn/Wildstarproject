using Microsoft.EntityFrameworkCore.ChangeTracking;
using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.PlayerPath;

namespace NexusForever.Game.Entity
{
    public class PathMission : IPathMission
    {
        /// <summary>
        /// Determines which fields need saving for <see cref="IPathMission"/> when being saved to the database.
        /// </summary>
        [Flags]
        public enum PathMissionSaveMask
        {
            None            = 0x0000,
            Create          = 0x0001,
            StateChange     = 0x0002,
            FlagsChange     = 0x0004,
            CompletedChange = 0x0008
        }

        public ulong CharacterId { get; }
        public uint PathMissionId { get; }

        public PathMissionState State
        {
            get => state;
            set
            {
                if (value != state)
                {
                    state = value;
                    saveMask |= PathMissionSaveMask.StateChange;
                }
            }
        }
        private PathMissionState state;

        public uint ObjectiveCompletionFlags
        {
            get => objectiveCompletionFlags;
            set
            {
                if (value != objectiveCompletionFlags)
                {
                    objectiveCompletionFlags = value;
                    saveMask |= PathMissionSaveMask.FlagsChange;
                }
            }
        }
        private uint objectiveCompletionFlags;

        public bool Completed
        {
            get => completed;
            set
            {
                if (value != completed)
                {
                    completed = value;
                    saveMask |= PathMissionSaveMask.CompletedChange;
                }
            }
        }
        private bool completed;

        private PathMissionSaveMask saveMask;

        /// <summary>
        /// Create a new <see cref="IPathMission"/> for a <see cref="IPlayer"/> from <see cref="CharacterPathMissionModel"/>
        /// </summary>
        public PathMission(CharacterPathMissionModel model)
        {
            CharacterId              = model.Id;
            PathMissionId            = model.PathMissionId;
            state                    = (PathMissionState)model.State;
            objectiveCompletionFlags = model.ObjectiveCompletionFlags;
            completed                = Convert.ToBoolean(model.Completed);

            saveMask = PathMissionSaveMask.None;
        }

        /// <summary>
        /// Create a new <see cref="IPathMission"/>
        /// </summary>
        public PathMission(ulong owner, uint pathMissionId, PathMissionState state)
        {
            CharacterId    = owner;
            PathMissionId  = pathMissionId;
            this.state     = state;

            saveMask = PathMissionSaveMask.Create;
        }

        /// <summary>
        /// Save the <see cref="CharacterPathMissionModel"/> with it's current state
        /// </summary>
        /// <param name="context">The character context to save against</param>
        public void Save(CharacterContext context)
        {
            if (saveMask == PathMissionSaveMask.None)
                return;

            if ((saveMask & PathMissionSaveMask.Create) != 0)
            {
                // PathMission doesn't exist in database, all information must be saved
                context.Add(new CharacterPathMissionModel
                {
                    Id                       = CharacterId,
                    PathMissionId            = PathMissionId,
                    State                    = (byte)State,
                    ObjectiveCompletionFlags = ObjectiveCompletionFlags,
                    Completed                = Convert.ToByte(Completed)
                });
            }
            else
            {
                // PathMission already exists in database, save only data that has been modified
                var model = new CharacterPathMissionModel
                {
                    Id            = CharacterId,
                    PathMissionId = PathMissionId
                };

                EntityEntry<CharacterPathMissionModel> entity = context.Attach(model);
                if ((saveMask & PathMissionSaveMask.StateChange) != 0)
                {
                    model.State = (byte)State;
                    entity.Property(p => p.State).IsModified = true;
                }

                if ((saveMask & PathMissionSaveMask.FlagsChange) != 0)
                {
                    model.ObjectiveCompletionFlags = ObjectiveCompletionFlags;
                    entity.Property(p => p.ObjectiveCompletionFlags).IsModified = true;
                }

                if ((saveMask & PathMissionSaveMask.CompletedChange) != 0)
                {
                    model.Completed = Convert.ToByte(Completed);
                    entity.Property(p => p.Completed).IsModified = true;
                }
            }

            saveMask = PathMissionSaveMask.None;
        }
    }
}
