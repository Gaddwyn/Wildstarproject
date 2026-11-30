using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.Character.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterDiscoveryExpiry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "expiresAt",
                table: "character_discovery",
                type: "datetime",
                nullable: true);

            // everything that was taken before this column existed is a discovery: they come back
            migrationBuilder.Sql("UPDATE `character_discovery` SET `expiresAt` = UTC_TIMESTAMP();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "expiresAt",
                table: "character_discovery");
        }
    }
}
