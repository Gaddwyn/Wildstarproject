using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class MoveSadieOnStretcher : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// Sadie Brightland (36752) appeared once EnsureSadieBrightland had added her, but under the stretcher "Sadie Table" (50714) instead of on it (a screenshot of the user; in the video of
        /// the quests of the zone she lies on the bed): with the y of the sniff, -751.097, 0.7 units over the stretcher's origin, she is about half a unit under the surface of the bed. She is
        /// raised by 0.6 units (an estimate from the screenshot, the one value to tune if she is still too low or floats).
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE `entity` SET `Y` = -750.497 WHERE `creature` = 36752;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
