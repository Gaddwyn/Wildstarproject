using NexusForever.Database.Character;
using NexusForever.Network.World.Message.Static;

namespace NexusForever.Game.Abstract.Entity
{
    public interface IXpManager : IDatabaseCharacter
    {
        uint TotalXp { get; }
        uint RestBonusXp { get; }

        /// <summary>
        /// Extra experience of the experience a spell gives (+0.1 is +10%), kept while the spell lasts (the Experience Station of the Settler improvements). Not persisted.
        /// </summary>
        float SpellXpModifier { get; set; }

        /// <summary>
        /// Grants <see cref="IPlayer"/> the supplied experience, handling level up if necessary.
        /// </summary>
        /// <param name="earnedXp">Experience to grant</param>
        /// <param name="reason"><see cref="ExpReason"/> for the experience grant</param>
        void GrantXp(uint earnedXp, ExpReason reason = ExpReason.Cheat);

        /// <summary>
        /// Sets <see cref="IPlayer"/> to the supplied level and adjusts XP accordingly. Mainly for use with GM commands.
        /// </summary>
        /// <param name="newLevel">New level to be set</param>
        /// <param name="reason"><see cref="ExpReason"/> for the level grant</param>
        void SetLevel(byte newLevel, ExpReason reason = ExpReason.Cheat);
    }
}