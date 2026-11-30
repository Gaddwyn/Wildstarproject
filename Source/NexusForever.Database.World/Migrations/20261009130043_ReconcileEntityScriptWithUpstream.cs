using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NexusForever.Database.World.Migrations
{
    /// <inheritdoc />
    public partial class ReconcileEntityScriptWithUpstream : Migration
    {
        /// <inheritdoc />
        /// <remarks>
        /// entity_script originally had a single-column primary key (one script per entity); upstream's model allows
        /// several scripts per entity with a composite (id, scriptName) key and a wider scriptName column. The
        /// foreign key on `id` needs an index at all times in MySQL, so the key swap has to be one atomic ALTER
        /// rather than the DropPrimaryKey/AddPrimaryKey pair EF scaffolds.
        /// </remarks>
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE `entity_script` " +
                "DROP PRIMARY KEY, " +
                "MODIFY `scriptName` varchar(150) CHARACTER SET utf8mb4 NOT NULL DEFAULT '', " +
                "ADD PRIMARY KEY (`id`, `scriptName`);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "ALTER TABLE `entity_script` " +
                "DROP PRIMARY KEY, " +
                "MODIFY `scriptName` varchar(100) CHARACTER SET utf8mb4 NOT NULL DEFAULT '', " +
                "ADD PRIMARY KEY (`id`);");
        }
    }
}
