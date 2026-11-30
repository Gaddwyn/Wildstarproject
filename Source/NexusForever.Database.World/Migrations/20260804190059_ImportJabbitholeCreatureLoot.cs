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
    public partial class ImportJabbitholeCreatureLoot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // per-creature loot tables sourced from the Jabbithole reference database (real WildStar client
            // data). Jabbithole only tracks a relative "seen N times" observation count per item, not a direct
            // drop percentage, so drop chance here is approximated as dropTimes / (dropTimes + 50) - an
            // asymptotic curve where frequently-observed items approach (but never reach) 100% and one-off
            // observations land around 2%. One loot_table per creature, id reused as the creature id itself;
            // the two seed/example rows from AddLootTables (ids 1-2) are left untouched. See
            // GlobalLootManager.GenerateLoot for where these are read.
            //
            // loaded from an embedded resource at runtime rather than a C# string literal - at ~15MB this
            // single statement set is well past the compiler's combined string-literal limit (CS8103).
            foreach (string statement in ReadEmbeddedSqlStatements())
                migrationBuilder.Sql(statement);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM `creature_loot`;");
            migrationBuilder.Sql("DELETE FROM `loot_table_item` WHERE `lootTableId` > 2;");
            migrationBuilder.Sql("DELETE FROM `loot_table` WHERE `id` > 2;");
        }

        private static List<string> ReadEmbeddedSqlStatements()
        {
            Assembly assembly = typeof(ImportJabbitholeCreatureLoot).Assembly;
            string resourceName = assembly.GetManifestResourceNames()
                .Single(n => n.EndsWith("ImportJabbitholeCreatureLoot.sql"));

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
