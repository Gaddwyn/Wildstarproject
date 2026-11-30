using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class FixEverstarGroveQuestChecklistIdx : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // these Everstar Grove creatures are all VirtualCollect kill/activate sources (respawning,
            // killed/activated repeatedly to reach a raw Count target) - their questChecklistIdx values are
            // stray import data, not a real per-placement checklist (that concept only applies to genuine
            // ActivateTargetGroupChecklist content like the Dead Alchemist corpses, which keep their real
            // indices). Harmless while NonPlayerEntity hardcoded this field to 0 on the wire, but once fixed
            // to forward the real DB value, the client treated the nonzero index as meaningful and marked the
            // quest complete after a single kill. Zeroing them out here restores the previously-correct
            // behaviour without reverting the NonPlayerEntity fix that Dead Alchemist needs.
            migrationBuilder.Sql(
                "UPDATE `entity` SET `questChecklistIdx` = 0 " +
                "WHERE `creature` IN (36173, 28073, 27449, 27451, 27452, 27453, 28002) AND `questChecklistIdx` <> 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // original stray values are not meaningful data and are not worth preserving/restoring
        }
    }
}
