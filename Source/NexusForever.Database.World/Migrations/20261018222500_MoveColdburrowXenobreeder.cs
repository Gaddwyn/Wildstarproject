using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class MoveColdburrowXenobreeder : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// The Coldburrow Xenobreeder (36884) and the five eggs of its clutch were placed beside the deepest sniffed egg of the Coldburrow Cavern, which is a guess. The video of the quests of the
        /// zone puts the quest "Off with Her Head!" (3783, "Loot Trophy from the Coldburrow Xenobreeder") at (5054.32, -713.39, -5770.76), 80 units further in. NorthernWilds.sql has the new places;
        /// a database that was imported before keeps the old ones until this runs. The eggs keep their pattern around the Xenobreeder.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE `entity` SET `X` = 5054.32, `Y` = -713.39, `Z` = -5770.76 WHERE `creature` = 36884;");

            migrationBuilder.Sql("UPDATE `entity` SET `X` = 5049.52, `Y` = -713.39, `Z` = -5767.56 WHERE `creature` = 12836 AND ABS(`X` - 4989.4) < 0.05 AND ABS(`Z` + 5714.3) < 0.05;");
            migrationBuilder.Sql("UPDATE `entity` SET `X` = 5051.72, `Y` = -713.39, `Z` = -5774.16 WHERE `creature` = 12836 AND ABS(`X` - 4991.6) < 0.05 AND ABS(`Z` + 5720.9) < 0.05;");
            migrationBuilder.Sql("UPDATE `entity` SET `X` = 5057.02, `Y` = -713.39, `Z` = -5766.86 WHERE `creature` = 12836 AND ABS(`X` - 4996.9) < 0.05 AND ABS(`Z` + 5713.6) < 0.05;");
            migrationBuilder.Sql("UPDATE `entity` SET `X` = 5058.52, `Y` = -713.39, `Z` = -5774.46 WHERE `creature` = 12836 AND ABS(`X` - 4998.4) < 0.05 AND ABS(`Z` + 5721.2) < 0.05;");
            migrationBuilder.Sql("UPDATE `entity` SET `X` = 5054.12, `Y` = -713.39, `Z` = -5777.56 WHERE `creature` = 12836 AND ABS(`X` - 4994) < 0.05 AND ABS(`Z` + 5724.3) < 0.05;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
