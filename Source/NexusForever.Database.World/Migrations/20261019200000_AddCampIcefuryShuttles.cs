using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class AddCampIcefuryShuttles : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// This added the creatures 20990 and 20991 as the two Dominion shuttles of Camp Icefury, which the sniff already has (the platforms 13016 and 13082): they were there twice, the player
        /// reported it. It does nothing now, RemoveDuplicateCampIcefuryShuttles removes the rows that it added.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // nothing: the shuttles of the camp are in the sniff (the platforms 13016 and 13082), these rows were a duplicate: RemoveDuplicateCampIcefuryShuttles removes them
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
