using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class RemoveStratospireSecurityPanels : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Three "Security Panel" (creature 50726, "Raw Scan Puzzle - Northern Wilds - Stratospire Tower") were placed in the Ancient Tower of the Northern Wilds
        /// from a guess, and the user said that they were not the panels meant (the three "Tower Control Panel" consoles, 11181, 11188 and 11189, are the ones a
        /// Scientist scans). They are out of NorthernWilds.sql, but a database that had the first version keeps them until the file is imported again, so they
        /// are taken out here (the stats of an entity go with it, the key cascades).
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE FROM `entity` WHERE `creature` = 50726;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
