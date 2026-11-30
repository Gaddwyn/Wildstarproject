using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class SetSadieSwimMode : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Sadie Brightland (36752) was invisible in the Free mode that PutSadieOnStretcherInFreeMode gave her. The user tried the modes with `!entity mode 36752 N`: the Swim mode (1) shows
        /// her lying on the bed of the stretcher at the height of the sniff (the Swim and the Free modes both get the 1.5708 "float" height of PositionCommandGroup, so the height of the row
        /// stays -752.668).
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE `entity` SET `mode` = 1 WHERE `creature` = 36752;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
