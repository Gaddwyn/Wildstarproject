using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class PutSadieOnStretcherInFreeMode : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Sadie Brightland (36752) stayed at ground level, under the stretcher "Sadie Table" (50714), after MoveSadieOnStretcher raised her by 0.6 units: the client puts a unit of the Walk
        /// mode (the default) on the ground whatever the height of its position, which is also why the sniffed height of -751.097 (0.7 over the ground, about the surface of the bed, where she
        /// lies in the video of the quests of the zone) did nothing. A unit that is placed where it is told is in the Free mode, which the server sends 1.5708 units higher than its position
        /// (the "float" height of PositionCommandGroup): her mode is Free (3) and her height the sniffed one minus that, -752.668, so that the position that the client gets is the one of the sniff.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE `entity` SET `mode` = 3, `Y` = -752.668 WHERE `creature` = 36752;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
