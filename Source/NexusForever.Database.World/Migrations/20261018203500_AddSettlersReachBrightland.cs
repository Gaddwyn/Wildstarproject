using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddSettlersReachBrightland : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Deadeye Brightland (11063, the Major Hub NPC) is only at the Ancient Tower in the sniff, but the quests of the Shipwrecked episode are handed in to him at Settler's Reach (the world
        /// location 9340, and the video of the quests of the zone). NorthernWilds.sql has the second spawn at the end; a database that was imported before keeps without it until this runs. It is
        /// a copy of the tower row (display, outfit, faction, stats) at the world location, and only added once.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO `entity` (`Id`, `Type`, `Creature`, `World`, `Area`, `X`, `Y`, `Z`, `RX`, `RY`, `RZ`, `DisplayInfo`, `OutfitInfo`, `Faction1`, `Faction2`)
SELECT m.`maxid` + 1, o.`Type`, o.`Creature`, o.`World`, 595, 4341.2656, -751.7649, -5682.9277, 2.0809, 0, 0, o.`DisplayInfo`, o.`OutfitInfo`, o.`Faction1`, o.`Faction2`
FROM (SELECT MAX(`Id`) AS `maxid` FROM `entity`) m
JOIN `entity` o ON o.`Creature` = 11063 AND o.`X` < 4300
LEFT JOIN `entity` n ON n.`Creature` = 11063 AND n.`X` > 4300
WHERE n.`Id` IS NULL
LIMIT 1;
""");

            migrationBuilder.Sql("""
INSERT INTO `entity_stats` (`Id`, `Stat`, `Value`)
SELECT n.`Id`, s.`Stat`, s.`Value`
FROM `entity` n
JOIN `entity` o ON o.`Creature` = 11063 AND o.`X` < 4300
JOIN `entity_stats` s ON s.`Id` = o.`Id`
LEFT JOIN `entity_stats` x ON x.`Id` = n.`Id` AND x.`Stat` = s.`Stat`
WHERE n.`Creature` = 11063 AND n.`X` > 4300 AND x.`Id` IS NULL;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
