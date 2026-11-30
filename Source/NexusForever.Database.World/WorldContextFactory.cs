using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NexusForever.Database.World
{
    /// <summary>
    /// Used by EF Core design-time tooling (`dotnet ef migrations add`) to construct a <see cref="WorldContext"/>
    /// without needing a live connection string, since <see cref="WorldContext"/> has more than one public constructor.
    /// </summary>
    public class WorldContextFactory : IDesignTimeDbContextFactory<WorldContext>
    {
        public WorldContext CreateDbContext(string[] args)
        {
            DbContextOptions<WorldContext> options = new DbContextOptionsBuilder<WorldContext>()
                .UseMySql("server=127.0.0.1;port=3306;user=nexusforever;password=nexusforever;database=nexus_forever_world",
                    new MySqlServerVersion(new Version(8, 0, 0)))
                .Options;

            return new WorldContext(options);
        }
    }
}
