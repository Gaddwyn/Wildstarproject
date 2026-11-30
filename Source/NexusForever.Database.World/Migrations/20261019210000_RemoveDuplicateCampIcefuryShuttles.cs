using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class RemoveDuplicateCampIcefuryShuttles : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// AddCampIcefuryShuttles put the creatures 20990 and 20991 in Camp Icefury as the two Dominion shuttles, but the sniff of the zone already has them as the platforms 13016 and 13082 at the same
        /// places (the player saw them twice). The rows of the creatures 20990 and 20991 are removed.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE s FROM `entity_stats` s JOIN `entity` e ON e.`Id` = s.`Id` WHERE e.`Creature` IN (20990, 20991) AND e.`World` = 426;
""");

            migrationBuilder.Sql("""
DELETE FROM `entity` WHERE `Creature` IN (20990, 20991) AND `World` = 426;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
