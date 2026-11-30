using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplyOfficerWindwardShop : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Supply Officer Windward (11705), the vendor of the Settler's Reach hub, sold nothing: the sniff of NorthernWilds.sql has the NPC but no shop. The Jabbithole data has him (matched
        /// by name, same place) with 21 articles, which are the ones of the two suppliers of the Everstar Grove less one. NorthernWilds.sql has the rows at its end; a database that was imported
        /// before keeps without them (the world database never applies a script of Alizar twice), so they are added here, each row only if it is not there.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
INSERT INTO `entity_vendor` (`id`, `buyPriceMultiplier`, `sellPriceMultiplier`)
SELECT e.`id`, 1, 1 FROM `entity` e LEFT JOIN `entity_vendor` v ON v.`id` = e.`id` WHERE e.`creature` = 11705 AND e.`world` = 426 AND v.`id` IS NULL;
""");

            migrationBuilder.Sql("""
INSERT INTO `entity_vendor_category` (`id`, `index`, `localisedTextId`)
SELECT e.`id`, c.`idx`, c.`txt` FROM `entity` e JOIN (
    SELECT 0 AS `idx`, 190339 AS `txt`
    UNION ALL SELECT 1 AS `idx`, 190340 AS `txt`
    UNION ALL SELECT 2 AS `idx`, 190351 AS `txt`
    UNION ALL SELECT 3 AS `idx`, 568551 AS `txt`
) c LEFT JOIN `entity_vendor_category` x ON x.`id` = e.`id` AND x.`index` = c.`idx` WHERE e.`creature` = 11705 AND e.`world` = 426 AND x.`id` IS NULL;
""");

            migrationBuilder.Sql("""
INSERT INTO `entity_vendor_item` (`id`, `index`, `categoryIndex`, `itemId`, `extraCost1Type`, `extraCost1Quantity`, `extraCost1ItemOrCurrencyId`, `extraCost2Type`, `extraCost2Quantity`, `extraCost2ItemOrCurrencyId`)
SELECT e.`id`, v.`idx`, v.`cat`, v.`item`, 0, 0, 0, 0, 0, 0 FROM `entity` e JOIN (
    SELECT 0 AS `idx`, 0 AS `cat`, 13148 AS `item`
    UNION ALL SELECT 1 AS `idx`, 0 AS `cat`, 13151 AS `item`
    UNION ALL SELECT 2 AS `idx`, 0 AS `cat`, 13154 AS `item`
    UNION ALL SELECT 3 AS `idx`, 0 AS `cat`, 13157 AS `item`
    UNION ALL SELECT 4 AS `idx`, 0 AS `cat`, 13160 AS `item`
    UNION ALL SELECT 5 AS `idx`, 0 AS `cat`, 13163 AS `item`
    UNION ALL SELECT 6 AS `idx`, 0 AS `cat`, 13166 AS `item`
    UNION ALL SELECT 7 AS `idx`, 0 AS `cat`, 13169 AS `item`
    UNION ALL SELECT 8 AS `idx`, 0 AS `cat`, 27873 AS `item`
    UNION ALL SELECT 9 AS `idx`, 0 AS `cat`, 27874 AS `item`
    UNION ALL SELECT 10 AS `idx`, 0 AS `cat`, 27875 AS `item`
    UNION ALL SELECT 11 AS `idx`, 0 AS `cat`, 27876 AS `item`
    UNION ALL SELECT 12 AS `idx`, 1 AS `cat`, 13176 AS `item`
    UNION ALL SELECT 13 AS `idx`, 1 AS `cat`, 13179 AS `item`
    UNION ALL SELECT 14 AS `idx`, 1 AS `cat`, 13185 AS `item`
    UNION ALL SELECT 15 AS `idx`, 1 AS `cat`, 13188 AS `item`
    UNION ALL SELECT 16 AS `idx`, 1 AS `cat`, 13191 AS `item`
    UNION ALL SELECT 17 AS `idx`, 1 AS `cat`, 13194 AS `item`
    UNION ALL SELECT 18 AS `idx`, 2 AS `cat`, 14838 AS `item`
    UNION ALL SELECT 19 AS `idx`, 2 AS `cat`, 20791 AS `item`
    UNION ALL SELECT 20 AS `idx`, 3 AS `cat`, 12044 AS `item`
) v LEFT JOIN `entity_vendor_item` x ON x.`id` = e.`id` AND x.`index` = v.`idx` WHERE e.`creature` = 11705 AND e.`world` = 426 AND x.`id` IS NULL;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
