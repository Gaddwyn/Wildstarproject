using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddLootTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loot_table",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    name = table.Column<string>(type: "varchar(100)", nullable: false, defaultValue: "")
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loot_table", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "creature_loot",
                columns: table => new
                {
                    creatureId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    lootTableId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.creatureId);
                    table.ForeignKey(
                        name: "FK__creature_loot_lootTableId__loot_table_id",
                        column: x => x.lootTableId,
                        principalTable: "loot_table",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "loot_table_item",
                columns: table => new
                {
                    lootTableId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    index = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    type = table.Column<byte>(type: "tinyint(3) unsigned", nullable: false, defaultValue: (byte)0),
                    itemId = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    minAmount = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 1u),
                    maxAmount = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 1u),
                    dropChance = table.Column<float>(type: "float", nullable: false, defaultValue: 1f)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => new { x.lootTableId, x.index });
                    table.ForeignKey(
                        name: "FK__loot_table_item_lootTableId__loot_table_id",
                        column: x => x.lootTableId,
                        principalTable: "loot_table",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_creature_loot_lootTableId",
                table: "creature_loot",
                column: "lootTableId");

            // seed a couple of reference/example loot tables so the loot system is testable out of the box;
            // item ids 11538 and 14974 are confirmed to exist in the 16042 Item2 game table.
            // link a creature to one of these via `insert into creature_loot values (<creature2Id>, 2);` to try it out.
            migrationBuilder.InsertData(
                table: "loot_table",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1u, "Default (currency only)" },
                    { 2u, "Example - Trash Drop" }
                });

            migrationBuilder.InsertData(
                table: "loot_table_item",
                columns: new[] { "lootTableId", "index", "type", "itemId", "minAmount", "maxAmount", "dropChance" },
                values: new object[,]
                {
                    { 2u, 0u, (byte)0 /* StaticItem */, 11538u, 1u, 3u, 0.6f },
                    { 2u, 1u, (byte)0 /* StaticItem */, 14974u, 1u, 1u, 0.15f }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "creature_loot");

            migrationBuilder.DropTable(
                name: "loot_table_item");

            migrationBuilder.DropTable(
                name: "loot_table");
        }
    }
}
