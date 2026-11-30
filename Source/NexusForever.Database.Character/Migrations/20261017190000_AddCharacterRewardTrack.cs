using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.Character.Migrations
{
    /// <summary>
    /// The reward tracks of the characters. Written by hand: the migration has no model of its own (no designer file), only what the migrator needs to apply it.
    /// </summary>
    [DbContext(typeof(CharacterContext))]
    [Migration("20261017190000_AddCharacterRewardTrack")]
    public partial class AddCharacterRewardTrack : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "character_reward_track",
                columns: table => new
                {
                    id = table.Column<ulong>(type: "bigint(20) unsigned", nullable: false, defaultValue: 0ul),
                    rewardTrackId = table.Column<ushort>(type: "smallint(5) unsigned", nullable: false, defaultValue: (ushort)0),
                    rewardPointsEarned = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u),
                    claimedRewards = table.Column<uint>(type: "int(10) unsigned", nullable: false, defaultValue: 0u)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PRIMARY", x => new { x.id, x.rewardTrackId });
                    table.ForeignKey(
                        name: "FK__character_reward_track_id__character_id",
                        column: x => x.id,
                        principalTable: "character",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "character_reward_track");
        }
    }
}
