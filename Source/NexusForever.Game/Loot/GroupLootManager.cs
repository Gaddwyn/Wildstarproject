using System.Collections.Generic;
using System.Linq;
using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Static.Group;
using NexusForever.Shared;

namespace NexusForever.Game.Loot
{
    /// <summary>
    /// Tracks group loot settings (rule, threshold, master looter, round robin rotation) on behalf of
    /// <see cref="NexusForever.WorldServer"/>, which has no synchronous access to the GroupServer state that
    /// owns these values authoritatively. Populated as a side effect of the existing
    /// GroupLootRulesUpdatedHandler relay path, and otherwise entirely local/in-memory - master looter and
    /// round robin state are not persisted or synced back to GroupServer.
    /// </summary>
    public sealed class GroupLootManager : Singleton<GroupLootManager>, IGroupLootManager
    {
        private class GroupLootState
        {
            // matches Group.Initialise()'s own defaults on GroupServer, used until a group explicitly changes
            // its loot rules at least once (in which case SetLootRules overwrites these)
            public LootRule NormalRule = LootRule.NeedBeforeGreed;
            public LootRule ThresholdRule = LootRule.NeedBeforeGreed;
            public LootThreshold Threshold = LootThreshold.Good;
            public HarvestLootRule HarvestRule = HarvestLootRule.FirstTagger;

            public ulong? MasterLooterCharacterId;
            public int RoundRobinIndex;
        }

        private readonly Dictionary<ulong, GroupLootState> groupState = new();
        private readonly object sync = new();

        public void SetLootRules(ulong groupId, LootRule normalRule, LootRule thresholdRule, LootThreshold threshold, HarvestLootRule harvestRule)
        {
            lock (sync)
            {
                GroupLootState state = GetOrCreate(groupId);
                state.NormalRule    = normalRule;
                state.ThresholdRule = thresholdRule;
                state.Threshold     = threshold;
                state.HarvestRule   = harvestRule;
            }
        }

        public LootRule GetEffectiveLootRule(ulong groupId, uint itemQualityId)
        {
            lock (sync)
            {
                GroupLootState state = GetOrCreate(groupId);
                return itemQualityId >= (uint)state.Threshold ? state.ThresholdRule : state.NormalRule;
            }
        }

        public void SetMasterLooter(ulong groupId, ulong characterId)
        {
            lock (sync)
                GetOrCreate(groupId).MasterLooterCharacterId = characterId;
        }

        public ulong? GetMasterLooter(ulong groupId)
        {
            lock (sync)
                return GetOrCreate(groupId).MasterLooterCharacterId;
        }

        public bool IsRoundRobinTurn(ulong groupId, ulong characterId, IReadOnlyList<ulong> eligibleCharacterIds)
        {
            if (eligibleCharacterIds.Count == 0)
                return false;

            lock (sync)
            {
                GroupLootState state = GetOrCreate(groupId);
                List<ulong> ordered = eligibleCharacterIds.OrderBy(id => id).ToList();
                ulong turnCharacterId = ordered[state.RoundRobinIndex % ordered.Count];
                return turnCharacterId == characterId;
            }
        }

        public void AdvanceRoundRobin(ulong groupId)
        {
            lock (sync)
                GetOrCreate(groupId).RoundRobinIndex++;
        }

        private GroupLootState GetOrCreate(ulong groupId)
        {
            if (!groupState.TryGetValue(groupId, out GroupLootState state))
                groupState[groupId] = state = new GroupLootState();

            return state;
        }
    }
}
