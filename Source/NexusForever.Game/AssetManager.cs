using System.Collections.Immutable;
using System.Reflection;
using NexusForever.Database;
using NexusForever.Database.Character;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract;
using NexusForever.Game.Static;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Quest;
using NexusForever.Game.Static.Reward;
using NexusForever.GameTable;
using NexusForever.GameTable.Model;
using NexusForever.Shared;

namespace NexusForever.Game
{
    public sealed class AssetManager : Singleton<AssetManager>, IAssetManager
    {
        public static ImmutableDictionary<InventoryLocation, uint> InventoryLocationCapacities { get; private set; }

        /// <summary>
        /// Id to be assigned to the next created mail.
        /// </summary>
        public ulong NextMailId => nextMailId++;

        /// <summary>
        /// Id to be assigned to the next created auction.
        /// </summary>
        public ulong NextAuctionId => nextAuctionId++;

        private ulong nextMailId;
        private ulong nextAuctionId;

        private ImmutableDictionary<uint, ImmutableList<ItemDisplaySourceEntryEntry>> itemDisplaySourcesEntry;

        private ImmutableDictionary</*zoneId*/uint, /*tutorialId*/uint> zoneTutorials;
        private ImmutableDictionary</*creatureId*/uint, /*targetGroupIds*/ImmutableList<uint>> creatureAssociatedTargetGroups;

        private ImmutableDictionary<AccountTier, ImmutableList<RewardPropertyPremiumModifierEntry>> rewardPropertiesByTier;

        private ImmutableDictionary</*creatureId*/uint, ImmutableList<CreatureInfoPropertyModel>> creatureInfoProperties;
        private ImmutableDictionary</*creatureId*/uint, ImmutableList<CreatureInfoStatModel>> creatureInfoStats;
        private ImmutableDictionary</*creatureId*/uint, ImmutableList<uint>> creatureSpells;

        public void Initialise()
        {
            nextMailId = DatabaseManager.Instance.GetDatabase<CharacterDatabase>().GetNextMailId() + 1ul;
            nextAuctionId = DatabaseManager.Instance.GetDatabase<CharacterDatabase>().GetNextAuctionId() + 1ul;

            CacheInventoryBagCapacities();
            CacheItemDisplaySourceEntries();
            CacheTutorials();
            CacheCreatureTargetGroups();
            CacheRewardPropertiesByTier();
            CacheCreatureInfoProperties();
            CacheCreatureInfoStats();
            CacheCreatureSpells();
        }

        private void CacheInventoryBagCapacities()
        {
            var entries = new Dictionary<InventoryLocation, uint>();
            foreach (FieldInfo field in typeof(InventoryLocation).GetFields())
            {
                foreach (InventoryLocationAttribute attribute in field.GetCustomAttributes<InventoryLocationAttribute>())
                {
                    InventoryLocation location = (InventoryLocation)field.GetValue(null);
                    entries.Add(location, attribute.DefaultCapacity);
                }
            }

            InventoryLocationCapacities = entries.ToImmutableDictionary();
        }

        private void CacheItemDisplaySourceEntries()
        {
            var entries = new Dictionary<uint, List<ItemDisplaySourceEntryEntry>>();
            foreach (ItemDisplaySourceEntryEntry entry in GameTableManager.Instance.ItemDisplaySourceEntry.Entries)
            {
                if (!entries.ContainsKey(entry.ItemSourceId))
                    entries.Add(entry.ItemSourceId, new List<ItemDisplaySourceEntryEntry>());

                entries[entry.ItemSourceId].Add(entry);
            }

            itemDisplaySourcesEntry = entries.ToImmutableDictionary(e => e.Key, e => e.Value.ToImmutableList());
        }

        private void CacheTutorials()
        {
            var zoneEntries =  ImmutableDictionary.CreateBuilder<uint, uint>();
            foreach (TutorialModel tutorial in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetTutorialTriggers())
            {
                if (tutorial.TriggerId == 0) // Don't add Tutorials with no trigger ID
                    continue;

                if (tutorial.Type == 29 && !zoneEntries.ContainsKey(tutorial.TriggerId))
                    zoneEntries.Add(tutorial.TriggerId, tutorial.Id);
            }

            zoneTutorials = zoneEntries.ToImmutable();
        }

        private void CacheCreatureTargetGroups()
        {
            var entries = new Dictionary<uint, List<uint>>();

            void Add(uint creatureId, uint targetGroupId)
            {
                if (!entries.TryGetValue(creatureId, out List<uint> targetGroupIds))
                {
                    targetGroupIds = [];
                    entries.Add(creatureId, targetGroupIds);
                }

                if (!targetGroupIds.Contains(targetGroupId))
                    targetGroupIds.Add(targetGroupId);
            }

            foreach (TargetGroupEntry entry in GameTableManager.Instance.TargetGroup.Entries)
            {
                switch ((TargetGroupType)entry.Type)
                {
                    case TargetGroupType.CreatureIdGroup:
                    case TargetGroupType.OtherTargetGroup:
                    case TargetGroupType.OtherTargetGroup2:
                    {
                        // composite groups (eg. quest 6310 "Arwick's Revenge" kills TG 3115 = TG 3113 + 3114 + 12629)
                        // are credited for every creature of the groups they contain, otherwise objectives that point
                        // at them (186 KillTargetGroups objectives in the client data) can never progress
                        foreach (uint creatureId in GetTargetGroupCreatureIds(entry, new HashSet<uint>()))
                            Add(creatureId, entry.Id);
                        break;
                    }
                }
            }

            creatureAssociatedTargetGroups = entries.ToImmutableDictionary(e => e.Key, e => e.Value.ToImmutableList());
        }

        /// <summary>
        /// Return all creature ids referenced by the supplied <see cref="TargetGroupEntry"/>, following composite groups
        /// (types <see cref="TargetGroupType.OtherTargetGroup"/> and <see cref="TargetGroupType.OtherTargetGroup2"/>) down to the
        /// <see cref="TargetGroupType.CreatureIdGroup"/> groups they contain.
        /// </summary>
        /// <remarks>
        /// Other group types (faction, race, ...) are not resolved, and entries of a composite group that are not themselves
        /// target groups are ignored (6 of the 853 type 11 groups contain such stray ids).
        /// </remarks>
        private IEnumerable<uint> GetTargetGroupCreatureIds(TargetGroupEntry entry, HashSet<uint> visited)
        {
            // composite groups can reference each other, make sure a cycle can't recurse forever
            if (!visited.Add(entry.Id))
                yield break;

            switch ((TargetGroupType)entry.Type)
            {
                case TargetGroupType.CreatureIdGroup:
                {
                    foreach (uint creatureId in entry.DataEntries.Where(c => c != 0u))
                        yield return creatureId;
                    break;
                }
                case TargetGroupType.OtherTargetGroup:
                case TargetGroupType.OtherTargetGroup2:
                {
                    foreach (uint childId in entry.DataEntries.Where(c => c != 0u))
                    {
                        TargetGroupEntry child = GameTableManager.Instance.TargetGroup.GetEntry(childId);
                        if (child == null)
                            continue;

                        foreach (uint creatureId in GetTargetGroupCreatureIds(child, visited))
                            yield return creatureId;
                    }
                    break;
                }
            }
        }

        private void CacheRewardPropertiesByTier()
        {
            // VIP was intended to be used in China from what I can see, you can force the VIP premium system in the client with the China game mode parameter
            // not supported as the system was unfinished
            IEnumerable<RewardPropertyPremiumModifierEntry> hybridEntries = GameTableManager.Instance
                .RewardPropertyPremiumModifier.Entries
                .Where(e => (PremiumSystem)e.PremiumSystemEnum == PremiumSystem.Hybrid)
                .ToList();

            // base reward properties are determined by current account tier and lower if fall through flag is set
            rewardPropertiesByTier = hybridEntries
                .Select(e => e.Tier)
                .Distinct()
                .ToImmutableDictionary(k => (AccountTier)k, k => hybridEntries
                    .Where(r => r.Tier == k)
                    .Concat(hybridEntries
                        .Where(r => r.Tier < k && ((RewardPropertyPremiumModiferFlags)r.Flags & RewardPropertyPremiumModiferFlags.FallThrough) != 0))
                    .ToImmutableList());
        }

        private void CacheCreatureInfoProperties()
        {
            var entries = ImmutableDictionary.CreateBuilder<uint, List<CreatureInfoPropertyModel>>();
            foreach (CreatureInfoPropertyModel model in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetAllCreatureInfoProperties())
            {
                if (!entries.ContainsKey(model.CreatureId))
                    entries.Add(model.CreatureId, new List<CreatureInfoPropertyModel>());

                entries[model.CreatureId].Add(model);
            }

            creatureInfoProperties = entries.ToImmutableDictionary(e => e.Key, e => e.Value.ToImmutableList());
        }

        private void CacheCreatureInfoStats()
        {
            var entries = ImmutableDictionary.CreateBuilder<uint, List<CreatureInfoStatModel>>();
            foreach (CreatureInfoStatModel model in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetAllCreatureInfoStats())
            {
                if (!entries.ContainsKey(model.CreatureId))
                    entries.Add(model.CreatureId, new List<CreatureInfoStatModel>());

                entries[model.CreatureId].Add(model);
            }

            creatureInfoStats = entries.ToImmutableDictionary(e => e.Key, e => e.Value.ToImmutableList());
        }

        private void CacheCreatureSpells()
        {
            var entries = ImmutableDictionary.CreateBuilder<uint, List<uint>>();
            foreach (CreatureSpellModel model in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetAllCreatureSpells())
            {
                if (!entries.ContainsKey(model.CreatureId))
                    entries.Add(model.CreatureId, new List<uint>());

                entries[model.CreatureId].Add(model.SpellId);
            }

            creatureSpells = entries.ToImmutableDictionary(e => e.Key, e => e.Value.ToImmutableList());
        }

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="ItemDisplaySourceEntryEntry"/>'s for the supplied itemSource.
        /// </summary>
        public ImmutableList<ItemDisplaySourceEntryEntry> GetItemDisplaySource(uint itemSource)
        {
            return itemDisplaySourcesEntry.TryGetValue(itemSource, out ImmutableList<ItemDisplaySourceEntryEntry> entries) ? entries : null;
        }

        /// <summary>
        /// Returns a Tutorial ID if it's found in the Zone Tutorials cache
        /// </summary>
        public uint GetTutorialIdForZone(uint zoneId)
        {
            return zoneTutorials.TryGetValue(zoneId, out uint tutorialId) ? tutorialId : 0;
        }

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all TargetGroup ID's associated with the creatureId.
        /// </summary>
        public ImmutableList<uint> GetTargetGroupsForCreatureId(uint creatureId)
        {
            return creatureAssociatedTargetGroups.TryGetValue(creatureId, out ImmutableList<uint> entries) ? entries : [];
        }

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="RewardPropertyPremiumModifierEntry"/> for the given <see cref="AccountTier"/>.
        /// </summary>
        public ImmutableList<RewardPropertyPremiumModifierEntry> GetRewardPropertiesForTier(AccountTier tier)
        {
            return rewardPropertiesByTier.TryGetValue(tier, out ImmutableList<RewardPropertyPremiumModifierEntry> entries) ? entries : ImmutableList<RewardPropertyPremiumModifierEntry>.Empty;
        }

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="CreatureInfoPropertyModel"/> overrides for the supplied creature id.
        /// </summary>
        public ImmutableList<CreatureInfoPropertyModel> GetCreatureInfoProperties(uint creatureId)
        {
            return creatureInfoProperties.TryGetValue(creatureId, out ImmutableList<CreatureInfoPropertyModel> entries) ? entries : ImmutableList<CreatureInfoPropertyModel>.Empty;
        }

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all <see cref="CreatureInfoStatModel"/> overrides for the supplied creature id.
        /// </summary>
        public ImmutableList<CreatureInfoStatModel> GetCreatureInfoStats(uint creatureId)
        {
            return creatureInfoStats.TryGetValue(creatureId, out ImmutableList<CreatureInfoStatModel> entries) ? entries : ImmutableList<CreatureInfoStatModel>.Empty;
        }

        /// <summary>
        /// Returns an <see cref="ImmutableList{T}"/> containing all Spell4 ids known for the supplied creature id.
        /// </summary>
        public ImmutableList<uint> GetCreatureSpells(uint creatureId)
        {
            return creatureSpells.TryGetValue(creatureId, out ImmutableList<uint> entries) ? entries : ImmutableList<uint>.Empty;
        }
    }
}
