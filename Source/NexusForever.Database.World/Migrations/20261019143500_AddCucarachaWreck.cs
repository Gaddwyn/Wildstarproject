using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddCucarachaWreck : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// The wreck of the rescue ship of quest 3673 "Contact with Thayd" (Cucaracha Wreckage 1 to 3, 13659 to 13661, and the fires, Cucaracha Fire 1, 13662) was not placed in the world: the sniff does
        /// not have it, and the video of the quests of the zone shows it on the landing zone after the ship's fall. NorthernWilds.sql has the rows at its end; a database that was imported before keeps
        /// without them (the world database never applies a script of Alizar twice), so they are added here, once, if there is no row of these creatures. The positions are approximate.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO `entity` (`Id`, `Type`, `Creature`, `World`, `Area`, `X`, `Y`, `Z`, `RX`, `RY`, `RZ`, `DisplayInfo`, `OutfitInfo`, `Faction1`, `Faction2`)
SELECT m.`maxid` + v.`n`, 10, v.`creature`, 426, 595, v.`x`, v.`y`, v.`z`, v.`yaw`, 0, 0, v.`display`, 0, 219, 219
FROM (SELECT MAX(`Id`) AS `maxid` FROM `entity`) m
JOIN (
    SELECT 1 AS `n`, 13659 AS `creature`, 23154 AS `display`, 4352.0 AS `x`, -747.5 AS `y`, -5588.0 AS `z`, 0.6 AS `yaw`
    UNION ALL SELECT 2 AS `n`, 13660 AS `creature`, 23155 AS `display`, 4372.0 AS `x`, -746.0 AS `y`, -5580.0 AS `z`, 2.3 AS `yaw`
    UNION ALL SELECT 3 AS `n`, 13661 AS `creature`, 23156 AS `display`, 4362.0 AS `x`, -748.0 AS `y`, -5603.0 AS `z`, -1.2 AS `yaw`
    UNION ALL SELECT 4 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4348.0 AS `x`, -747.0 AS `y`, -5585.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 5 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4357.0 AS `x`, -748.0 AS `y`, -5598.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 6 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4368.0 AS `x`, -746.5 AS `y`, -5572.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 7 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4378.0 AS `x`, -745.5 AS `y`, -5588.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 8 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4340.0 AS `x`, -749.0 AS `y`, -5600.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 9 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4385.0 AS `x`, -745.0 AS `y`, -5575.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 10 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4362.0 AS `x`, -746.5 AS `y`, -5583.0 AS `z`, 0.0 AS `yaw`
) v
WHERE NOT EXISTS (SELECT 1 FROM `entity` e WHERE e.`Creature` IN (13659, 13660, 13661, 13662) AND e.`World` = 426);
""");

            migrationBuilder.Sql("""
INSERT INTO `entity_stats` (`Id`, `Stat`, `Value`)
SELECT n.`Id`, 10, 1
FROM `entity` n
LEFT JOIN `entity_stats` x ON x.`Id` = n.`Id` AND x.`Stat` = 10
WHERE n.`Creature` IN (13659, 13660, 13661, 13662) AND n.`World` = 426 AND x.`Id` IS NULL;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
