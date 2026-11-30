using System.Collections.Generic;
using NexusForever.Game.Static.Group;

namespace NexusForever.Game.Abstract.Loot
{
    /// <summary>
    /// Tracks group loot settings (rule, threshold, master looter, round robin rotation) on behalf of
    /// <see cref="NexusForever.WorldServer"/>, which has no synchronous access to the GroupServer state that
    /// owns these values authoritatively.
    /// </summary>
    public interface IGroupLootManager
    {
        /// <summary>
        /// Cache the loot rules for a group, as relayed from GroupServer.
        /// </summary>
        void SetLootRules(ulong groupId, LootRule normalRule, LootRule thresholdRule, LootThreshold threshold, HarvestLootRule harvestRule);

        /// <summary>
        /// Returns the <see cref="LootRule"/> that applies to an item of the supplied quality for a group.
        /// </summary>
        LootRule GetEffectiveLootRule(ulong groupId, uint itemQualityId);

        /// <summary>
        /// Set the master looter for a group.
        /// </summary>
        void SetMasterLooter(ulong groupId, ulong characterId);

        /// <summary>
        /// Returns the character id of the group's master looter, if one has been assigned.
        /// </summary>
        ulong? GetMasterLooter(ulong groupId);

        /// <summary>
        /// Returns whether it's <paramref name="characterId"/>'s turn to loot under round robin rules, given the
        /// supplied ordered set of character ids eligible to loot the corpse.
        /// </summary>
        bool IsRoundRobinTurn(ulong groupId, ulong characterId, IReadOnlyList<ulong> eligibleCharacterIds);

        /// <summary>
        /// Advance the round robin rotation for a group after a successful grant.
        /// </summary>
        void AdvanceRoundRobin(ulong groupId);
    }
}
