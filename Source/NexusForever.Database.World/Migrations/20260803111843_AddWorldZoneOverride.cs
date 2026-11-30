using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddWorldZoneOverride : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "world_zone_override",
                columns: table => new
                {
                    id = table.Column<uint>(type: "int unsigned", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    worldId = table.Column<ushort>(type: "smallint unsigned", nullable: false),
                    minX = table.Column<float>(type: "float", nullable: false),
                    maxX = table.Column<float>(type: "float", nullable: false),
                    minY = table.Column<float>(type: "float", nullable: false),
                    maxY = table.Column<float>(type: "float", nullable: false),
                    minZ = table.Column<float>(type: "float", nullable: false),
                    maxZ = table.Column<float>(type: "float", nullable: false),
                    worldZoneId = table.Column<uint>(type: "int unsigned", nullable: false),
                    note = table.Column<string>(type: "varchar(255)", maxLength: 255, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => x.id);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "world_zone_override");
        }
    }
}
