using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class FixJabbitholeCreatureAssaultPower : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// ImportJabbitholeCreatureStats stored the `assault_power` of the Jabbithole creatures as the AssaultRating (35) and SupportRating (36)
        /// of the creature. It is the power that the client shows, not the rating: the power is the rating times 0.25 (GameFormula 1266, the
        /// factor of DamageCalculator for the AssaultPower and SupportPower parameters).
        /// Checked on the 8000 creatures of the import against the values that the client tables give (CreatureLevel x archetype x difficulty x
        /// tier): the Jabbithole value is 0.25 x the default AssaultRating for the creatures of every common rank (median 0.250 for the
        /// difficulties 1 to 6 and 23 and 24, the 25th and 75th percentiles 0.248 and 0.250) and 1.00 x the default Strength, which is the
        /// primary stat of a creature and is equal to its power. So the rating of the creatures was 4 times too low and the power 16 times
        /// too low, the reason the attacks of the creatures with an AssaultPower parameter did almost no damage.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
UPDATE `creature_info_property` SET `value` = `value` * 4 WHERE `property` IN (35, 36);
""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
UPDATE `creature_info_property` SET `value` = `value` / 4 WHERE `property` IN (35, 36);
""");
        }
    }
}
