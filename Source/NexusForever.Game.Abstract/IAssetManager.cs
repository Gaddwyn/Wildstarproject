using System.Collections.Immutable;
using NexusForever.Database.World.Model;
using NexusForever.Game.Static;
using NexusForever.GameTable.Model;

namespace NexusForever.Game.Abstract
{
    public interface IAssetManager
    {
        /// <summary>
        /// Id to be assigned to the next created mail.
        /// </summary>
        ulong NextMailId { get; }

        /// <summary>
        /// Id to be assigned to the next created auction.
        /// </summary>
        ulong NextAuctionId { get; }

        void Initialise();

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="ItemDisplaySourceEntryEntry"/>'s for the supplied itemSource.
        /// </summary>
        ImmutableList<ItemDisplaySourceEntryEntry> GetItemDisplaySource(uint itemSource);

        /// <summary>
        /// Returns a Tutorial ID if it's found in the Zone Tutorials cache
        /// </summary>
        uint GetTutorialIdForZone(uint zoneId);

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all TargetGroup ID's associated with the creatureId.
        /// </summary>
        ImmutableList<uint> GetTargetGroupsForCreatureId(uint creatureId);

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="RewardPropertyPremiumModifierEntry"/> for the given <see cref="AccountTier"/>.
        /// </summary>
        ImmutableList<RewardPropertyPremiumModifierEntry> GetRewardPropertiesForTier(AccountTier tier);

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="CreatureInfoPropertyModel"/> overrides for the supplied creature id.
        /// </summary>
        ImmutableList<CreatureInfoPropertyModel> GetCreatureInfoProperties(uint creatureId);

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="CreatureInfoStatModel"/> overrides for the supplied creature id.
        /// </summary>
        ImmutableList<CreatureInfoStatModel> GetCreatureInfoStats(uint creatureId);

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all Spell4 ids known for the supplied creature id.
        /// </summary>
        ImmutableList<uint> GetCreatureSpells(uint creatureId);
    }
}