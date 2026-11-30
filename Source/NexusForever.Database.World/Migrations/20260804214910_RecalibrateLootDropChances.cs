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
    public partial class RecalibrateLootDropChances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // the original Jabbithole import approximated drop chance as dropTimes / (dropTimes + 50), which
            // turned out far too generous once loot was actually verified live - median creature was rolling
            // ~4.7 expected items per kill (some well over 10). Recalibrated using the same source dropTimes
            // (reverse-derived from the already-imported chances) with a wider +300 denominator, bringing the
            // median down to ~1.45 expected items per kill. Upserts in place via ON DUPLICATE KEY UPDATE rather
            // than delete+reinsert, since the (lootTableId, index) rows already exist from the initial import.
            //
            // loaded from an embedded resource at runtime rather than a C# string literal - same CS8103
            // combined string-literal limit issue as the original loot import.
            foreach (string statement in ReadEmbeddedSqlStatements())
                migrationBuilder.Sql(statement);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // not reversible - the original dropChance values aren't preserved anywhere once overwritten
        }

        private static List<string> ReadEmbeddedSqlStatements()
        {
            Assembly assembly = typeof(RecalibrateLootDropChances).Assembly;
            string resourceName = assembly.GetManifestResourceNames()
                .Single(n => n.EndsWith("RecalibrateLootDropChances.sql"));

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
