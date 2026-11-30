using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using NexusForever.Database;
using NexusForever.Database.World;
using NexusForever.Database.World.Model;
using NexusForever.Game.Abstract.Entity;
using NexusForever.Game.Abstract.Loot;
using NexusForever.Game.Static.Entity;
using NexusForever.Game.Static.Loot;
using NexusForever.Shared;
using NLog;

namespace NexusForever.Game.Loot
{
    /// <summary>
    /// Provides global caching of <see cref="LootTableModel"/>'s and the creatures that drop them, and rolls
    /// concrete <see cref="ILootDrop"/>'s for a creature death.
    /// </summary>
    public sealed class GlobalLootManager : Singleton<GlobalLootManager>, IGlobalLootManager
    {
        private static readonly ILogger log = LogManager.GetCurrentClassLogger();

        // TODO: replace with authentic per-creature loot values once sourced, this is a placeholder formula
        private const uint CreditsPerLevel = 2u;

        private ImmutableDictionary<uint, LootTableModel> lootTables;
        private ImmutableDictionary</*creatureId*/uint, /*lootTableId*/uint> creatureLootTables;

        public void Initialise()
        {
            var lootTableBuilder = ImmutableDictionary.CreateBuilder<uint, LootTableModel>();
            foreach (LootTableModel lootTable in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetLootTables())
                lootTableBuilder.Add(lootTable.Id, lootTable);
            lootTables = lootTableBuilder.ToImmutable();

            var creatureLootBuilder = ImmutableDictionary.CreateBuilder<uint, uint>();
            foreach (CreatureLootModel creatureLoot in DatabaseManager.Instance.GetDatabase<WorldDatabase>().GetCreatureLoot())
                creatureLootBuilder.Add(creatureLoot.CreatureId, creatureLoot.LootTableId);
            creatureLootTables = creatureLootBuilder.ToImmutable();

            log.Info($"Initialised {lootTables.Count} loot table(s) for {creatureLootTables.Count} creature(s).");
        }

        /// <summary>
        /// Roll and return the <see cref="ILootDrop"/>'s dropped by the supplied <see cref="ICreatureEntity"/> on death.
        /// </summary>
        public List<ILootDrop> GenerateLoot(ICreatureEntity creature)
        {
            List<ILootDrop> drops = GenerateLoot(creature.CreatureId);

            uint credits = creature.Level * CreditsPerLevel;
            if (credits > 0u)
                drops.Add(new LootDrop(LootItemType.Cash, (uint)CurrencyType.Credits, credits));

            return drops;
        }

        /// <summary>
        /// Roll and return the <see cref="ILootDrop"/>'s configured against the supplied creature id, with no
        /// automatic per-level currency (unlike the <see cref="ICreatureEntity"/> overload, a harvest node has
        /// no level - anything it should drop needs an explicit loot table row).
        /// </summary>
        /// <remarks>
        /// The imported dropChance values are each item's share of a single weighted pick, not an independent
        /// chance per item - real Jabbithole drop percentages (dropTimes / creatures.item_drops_sum) always
        /// sum to ~1.0 for a given creature by construction, since item_drops_sum IS the sum of every one of
        /// its items' dropTimes. A kill therefore always yields exactly one item, chosen proportionally to
        /// that weight - not "roll each row independently and grant every row that passes".
        /// </remarks>
        public List<ILootDrop> GenerateLoot(uint creatureId)
        {
            var drops = new List<ILootDrop>();

            if (!creatureLootTables.TryGetValue(creatureId, out uint lootTableId)
                || !lootTables.TryGetValue(lootTableId, out LootTableModel lootTable)
                || lootTable.LootTableItem.Count == 0)
                return drops;

            double totalWeight = lootTable.LootTableItem.Sum(entry => (double)entry.DropChance);
            if (totalWeight <= 0d)
                return drops;

            double roll = Random.Shared.NextDouble() * totalWeight;
            double cumulative = 0d;

            LootTableItemModel selected = null;
            foreach (LootTableItemModel entry in lootTable.LootTableItem)
            {
                cumulative += entry.DropChance;
                if (roll <= cumulative)
                {
                    selected = entry;
                    break;
                }
            }

            // floating point rounding can leave roll fractionally above the accumulated total - fall back to
            // the last entry rather than granting nothing
            selected ??= lootTable.LootTableItem.Last();

            uint amount = selected.MinAmount >= selected.MaxAmount
                ? selected.MinAmount
                : (uint)Random.Shared.Next((int)selected.MinAmount, (int)selected.MaxAmount + 1);

            drops.Add(new LootDrop((LootItemType)selected.Type, selected.ItemId, amount));

            return drops;
        }
    }
}
