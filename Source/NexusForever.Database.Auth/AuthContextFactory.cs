using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NexusForever.Database.Auth
{
    /// <summary>
    /// Used by EF Core design-time tooling (`dotnet ef migrations add`) to construct a <see cref="AuthContext"/>
    /// without needing a live connection string, since <see cref="AuthContext"/> has more than one public constructor.
    /// </summary>
    public class AuthContextFactory : IDesignTimeDbContextFactory<AuthContext>
    {
        public AuthContext CreateDbContext(string[] args)
        {
            DbContextOptions<AuthContext> options = new DbContextOptionsBuilder<AuthContext>()
                .UseMySql("server=127.0.0.1;port=3306;user=nexusforever;password=nexusforever;database=nexus_forever_auth",
                    new MySqlServerVersion(new Version(8, 0, 0)))
                .Options;

            return new AuthContext(options);
        }
    }
}
