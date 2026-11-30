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
    public partial class RecalibrateLootDropChances2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // still too generous after the first recalibration (+300) - median creature was still handing out
            // noticeably more than one item per kill. Second pass widens the denominator to +500 (using the
            // same source dropTimes, reverse-derived from the original +50 import), bringing the median down
            // to ~0.97 expected items per kill.
            //
            // loaded from an embedded resource at runtime rather than a C# string literal - same CS8103
            // combined string-literal limit issue as the original loot import.
            foreach (string statement in ReadEmbeddedSqlStatements())
                migrationBuilder.Sql(statement);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // not reversible - the previous dropChance values aren't preserved anywhere once overwritten
        }

        private static List<string> ReadEmbeddedSqlStatements()
        {
            Assembly assembly = typeof(RecalibrateLootDropChances2).Assembly;
            string resourceName = assembly.GetManifestResourceNames()
                .Single(n => n.EndsWith("RecalibrateLootDropChances2.sql"));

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
