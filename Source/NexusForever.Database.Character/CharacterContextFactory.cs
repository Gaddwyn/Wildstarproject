using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NexusForever.Database.Character
{
    /// <summary>
    /// Used by EF Core design-time tooling (`dotnet ef migrations add`) to construct a <see cref="CharacterContext"/>
    /// without needing a live connection string, since <see cref="CharacterContext"/> has more than one public constructor.
    /// </summary>
    public class CharacterContextFactory : IDesignTimeDbContextFactory<CharacterContext>
    {
        public CharacterContext CreateDbContext(string[] args)
        {
            DbContextOptions<CharacterContext> options = new DbContextOptionsBuilder<CharacterContext>()
                .UseMySql("server=127.0.0.1;port=3306;user=nexusforever;password=nexusforever;database=nexus_forever_character",
                    new MySqlServerVersion(new Version(8, 0, 0)))
                .Options;

            return new CharacterContext(options);
        }
    }
}
