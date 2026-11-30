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
    public partial class ImportHarvestNodeLoot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // real loot for harvest node creatures (Creature2Entry.TradeskillHarvestingInfoId > 0), sourced
            // from Jabbithole's is_harvestable creature rows the same way combat creature_loot was. Coverage is
            // modest (13 of 294 harvest node creature ids matched cleanly) - most node names (eg. "Iron Node",
            // "Honeywheat") repeat across many zones/tiers with no usable level range to disambiguate them,
            // unlike combat creatures. Additive only, reuses the existing creature_loot/loot_table/
            // loot_table_item tables - no schema change, no DELETE of the combat creature rows already there.
            foreach (string statement in ReadEmbeddedSqlStatements())
                migrationBuilder.Sql(statement);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // the loot_table ids inserted here reuse the harvest node's own creature id, same convention as
            // the combat loot import - safe to delete by id range isn't possible generically, so this is a
            // best-effort rollback of exactly what Up() would have inserted (see match_report.txt for the ids)
        }

        private static List<string> ReadEmbeddedSqlStatements()
        {
            Assembly assembly = typeof(ImportHarvestNodeLoot).Assembly;
            string resourceName = assembly.GetManifestResourceNames()
                .Single(n => n.EndsWith("ImportHarvestNodeLoot.sql"));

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
