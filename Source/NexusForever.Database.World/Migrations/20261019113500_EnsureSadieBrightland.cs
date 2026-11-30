using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class EnsureSadieBrightland : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Sadie Brightland (36752, "Northern Wilds - 1 - Flavor NPC - Sadie Brightland", the pregnant woman that lies on the stretcher of Settler's Reach, next to Deadeye Brightland and Doctor
        /// Bennett in the video of the quests of the zone) is in the sniff of NorthernWilds.sql, but the user does not see her in the game and the world database never applies a script
        /// of Alizar a second time (it skips the files by name), so a database that was imported before she was in the file does not have her. This adds her once if there is no row of her
        /// creature, at the place of the sniff (0.7 units over the stretcher, "Sadie Table" 50714).
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO `entity` (`Id`, `Type`, `Creature`, `World`, `Area`, `X`, `Y`, `Z`, `RX`, `RY`, `RZ`, `DisplayInfo`, `OutfitInfo`, `Faction1`, `Faction2`)
SELECT m.`maxid` + 1, 0, 36752, 426, 595, 4339.68, -751.097, -5684.694, 0.7728354, 0, 0, 27828, 9285, 171, 171
FROM (SELECT MAX(`Id`) AS `maxid` FROM `entity`) m
LEFT JOIN `entity` n ON n.`Creature` = 36752
WHERE n.`Id` IS NULL
LIMIT 1;
""");

            migrationBuilder.Sql("""
INSERT INTO `entity_stats` (`Id`, `Stat`, `Value`)
SELECT n.`Id`, v.`stat`, v.`val`
FROM `entity` n
JOIN (SELECT 0 AS `stat`, 169 AS `val` UNION ALL SELECT 10, 1 UNION ALL SELECT 12, 0 UNION ALL SELECT 13, 0 UNION ALL SELECT 14, 148704
      UNION ALL SELECT 15, 0 UNION ALL SELECT 20, 0 UNION ALL SELECT 21, 0 UNION ALL SELECT 22, 0) v
LEFT JOIN `entity_stats` x ON x.`Id` = n.`Id` AND x.`Stat` = v.`stat`
WHERE n.`Creature` = 36752 AND x.`Id` IS NULL;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
