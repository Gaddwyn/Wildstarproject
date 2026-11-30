using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddColdburrowCavernEastZoneOverride : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// The east part of Coldburrow Cavern (the zone 609 of the client tables: the Xenobite eggs, the Xenobreeder, the Skeech Frostlord) was never a zone of any player: the terrain-cell lookup of
        /// the map says Northern Wilds (597) over it, and the challenge "Xenobite Egg Smasher" (107) is restricted to 609, so it could not start (the user walked on the eggs and nothing
        /// happened). NorthernWilds.sql has the override at its end; a database that was imported before keeps without it (the world database never applies a script of Alizar twice), so it is
        /// added here, replacing a row of the same zone.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE FROM `world_zone_override` WHERE `worldId` = 426 AND `worldZoneId` = 609;
""");

            migrationBuilder.Sql("""
INSERT INTO `world_zone_override` (`worldId`, `minX`, `maxX`, `minY`, `maxY`, `minZ`, `maxZ`, `worldZoneId`, `note`) VALUES
    (426, 4875, 5125, -745, -690, -5835, -5640, 609, 'Coldburrow Cavern (second zone, 609): the eggs, the Xenobreeder and the Frostlord, east of the entrance');
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
