using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class MoveExoLab729PuzzlePanels : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// The three panels of the Scientist puzzle of the Exo-Lab 729 (18662 left, 18669 centre, 18670 right) were placed from the layout of the puzzle of the Everstar Grove, and the
        /// user said that they were on the wrong side. They are map props: the three crystal consoles (PRP_ControlPanel_EldanCrystal_000, active prop ids 929294, 929295 and 929296) of the
        /// area files, which the door 18671 and its controls (same ids as the files) confirm. NorthernWilds.sql has the new places; a database that was imported with the first version keeps
        /// the old ones until this runs. The rotation is the yaw of the prop minus pi, like the door.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
UPDATE `entity` SET `X` = 4093.14, `Y` = -687.999, `Z` = -5919.98, `RX` = -1.0472, `ActivePropId` = 929294 WHERE `creature` = 18662;
UPDATE `entity` SET `X` = 4094.32, `Y` = -688.117, `Z` = -5926.10, `RX` = -1.3694, `ActivePropId` = 929295 WHERE `creature` = 18669;
UPDATE `entity` SET `X` = 4090.98, `Y` = -687.999, `Z` = -5930.89, `RX` = -2.0944, `ActivePropId` = 929296 WHERE `creature` = 18670;
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
