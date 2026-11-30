using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class ApplyRealLootDropChances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // replaces the earlier asymptotic drop-chance approximation (dropTimes / (dropTimes + K), tuned
            // twice this session from K=50 to K=500) with the REAL percentage Jabbithole itself computes:
            // dropTimes / creatures.item_drops_sum. Verified exactly against jabbithole.com's own displayed
            // values (eg. Mystwing Shredder's "Damaged Ravenok Talons" page shows 2204/3994 = 55.18%, which
            // matches this formula precisely).
            //
            // Structural consequence: since item_drops_sum IS the sum of every item's dropTimes for that
            // creature, each creature's real percentages always sum to exactly 100%. This means a kill isn't
            // a set of independent per-item rolls (the previous model) - it's a single weighted pick across
            // the whole table, always landing on exactly one item. GlobalLootManager.GenerateLoot was updated
            // to match (weighted single pick instead of independent Bernoulli trials per row).
            //
            // Covers both the combat creature_loot import and the harvest node loot import. Upserts in place
            // (ON DUPLICATE KEY UPDATE) - the (lootTableId, index) rows already exist from the earlier imports.
            foreach (string statement in ReadEmbeddedSqlStatements())
                migrationBuilder.Sql(statement);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // not reversible - the previous approximated dropChance values aren't preserved anywhere
        }

        private static List<string> ReadEmbeddedSqlStatements()
        {
            Assembly assembly = typeof(ApplyRealLootDropChances).Assembly;
            string resourceName = assembly.GetManifestResourceNames()
                .Single(n => n.EndsWith("ApplyRealLootDropChances.sql"));

            using Stream stream = assembly.GetManifestResourceStream(resourceName);
            using var reader = new StreamReader(stream);

            var statements = new List<string>();
            var current = new List<string>();
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.StartsWith("--"))
                    continue;

                current.Add(line);
                if (line.TrimEnd().EndsWith(";"))
                {
                    statements.Add(string.Join("\n", current));
                    current.Clear();
                }
            }

            return statements;
        }
    }
}
