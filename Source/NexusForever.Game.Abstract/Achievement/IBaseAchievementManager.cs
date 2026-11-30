using NexusForever.Database.Character;
using NexusForever.Database.Character.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Static.Achievement;

namespace NexusForever.Game.Abstract.Achievement
{
    public interface IBaseAchievementManager<T> : IDatabaseCharacter where T : class, IAchievementModel, new()
    {
        uint AchievementPoints { get; }

        /// <summary>
        /// Initialise a collection of existing achievement database models.
        /// </summary>
        void Initialise(IEnumerable<T> models, bool isPlayer);

        /// <summary>
        /// Returns if the supplied achievement id has been completed.
        /// </summary>
        bool HasCompletedAchievement(ushort id);

        /// <summary>
        /// Send initial <see cref="IAchievement{T}"/> information to owner on login.
        /// </summary>
        void SendInitialPackets(IPlayer target);

        /// <summary>
        /// Grant achievement by supplied achievement id.
        /// </summary>
        void GrantAchievement(ushort id);

        /// <summary>
        /// Add to the progress of the achievement with the supplied id for <see cref="IPlayer"/>, completing it when it is reached: for the achievements that a script gives
        /// (type 12), that none of the types of <see cref="CheckAchievements"/> would find without moving every other one with them.
        /// </summary>
        void UpdateAchievement(IPlayer target, ushort id, uint count = 1);

        /// <summary>
        /// Tick one entry (the bit) of the checklist of the achievement with the supplied id for <see cref="IPlayer"/>, completing it when all of its entries are: for the checklists that
        /// a script ticks (the entries have no object ids, so <see cref="CheckAchievements"/> never finds them), "Tower Control Panels" (3362) for instance.
        /// </summary>
        void UpdateChecklist(IPlayer target, ushort id, uint bit);

        /// <summary>
        /// Update or complete any achievements of <see cref="AchievementType"/> as <see cref="IPlayer"/> with supplied object ids.
        /// </summary>
        void CheckAchievements(IPlayer target, AchievementType type, uint objectId, uint objectIdAlt = 0, uint count = 1);
    }
}