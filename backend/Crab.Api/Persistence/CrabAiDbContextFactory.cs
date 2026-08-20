using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Crab.Api.Persistence;

public sealed class CrabAiDbContextFactory : IDesignTimeDbContextFactory<CrabAiDbContext>
{
    public CrabAiDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("AI__Postgres__ConnectionString")
            ?? throw new InvalidOperationException(
                "Set AI__Postgres__ConnectionString to the Docker PostgreSQL connection before running EF commands.");

        var options = new DbContextOptionsBuilder<CrabAiDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new CrabAiDbContext(options);
    }
}
