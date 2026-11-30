using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class MoveCucarachaWreck : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// The wreck of the rescue ship (AddCucarachaWreck) was put around (4360, -5575), where the first version of the cinematic of quest 3673 landed the ship. The ship lands at (4367, -746, -5605)
        /// now (ContactWithThayd.ShipPosition, 32 units south of the signal flares, where the settlers of the cinematic can see it), so the pieces and the fires are put around that point: the rows of
        /// these creatures are removed and added again, positions approximate.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
DELETE s FROM `entity_stats` s JOIN `entity` e ON e.`Id` = s.`Id`
WHERE e.`Creature` IN (13659, 13660, 13661, 13662) AND e.`World` = 426;
""");

            migrationBuilder.Sql("""
DELETE FROM `entity` WHERE `Creature` IN (13659, 13660, 13661, 13662) AND `World` = 426;
""");

            migrationBuilder.Sql("""
INSERT INTO `entity` (`Id`, `Type`, `Creature`, `World`, `Area`, `X`, `Y`, `Z`, `RX`, `RY`, `RZ`, `DisplayInfo`, `OutfitInfo`, `Faction1`, `Faction2`)
SELECT m.`maxid` + v.`n`, 10, v.`creature`, 426, 595, v.`x`, v.`y`, v.`z`, v.`yaw`, 0, 0, v.`display`, 0, 219, 219
FROM (SELECT MAX(`Id`) AS `maxid` FROM `entity`) m
JOIN (
    SELECT 1 AS `n`, 13659 AS `creature`, 23154 AS `display`, 4355.0 AS `x`, -748.0 AS `y`, -5597.0 AS `z`, 0.6 AS `yaw`
    UNION ALL SELECT 2 AS `n`, 13660 AS `creature`, 23155 AS `display`, 4376.0 AS `x`, -748.0 AS `y`, -5599.0 AS `z`, 2.3 AS `yaw`
    UNION ALL SELECT 3 AS `n`, 13661 AS `creature`, 23156 AS `display`, 4364.0 AS `x`, -748.0 AS `y`, -5613.0 AS `z`, -1.2 AS `yaw`
    UNION ALL SELECT 4 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4349.0 AS `x`, -748.0 AS `y`, -5607.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 5 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4359.0 AS `x`, -748.0 AS `y`, -5593.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 6 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4370.0 AS `x`, -748.0 AS `y`, -5619.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 7 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4379.0 AS `x`, -748.0 AS `y`, -5601.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 8 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4347.0 AS `x`, -748.0 AS `y`, -5595.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 9 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4383.0 AS `x`, -748.0 AS `y`, -5613.0 AS `z`, 0.0 AS `yaw`
    UNION ALL SELECT 10 AS `n`, 13662 AS `creature`, 23000 AS `display`, 4365.0 AS `x`, -748.0 AS `y`, -5602.0 AS `z`, 0.0 AS `yaw`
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
