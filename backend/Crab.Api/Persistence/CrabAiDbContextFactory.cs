using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Crab.Api.Persistence;

public sealed class CrabAiDbContextFactory : IDesignTimeDbContextFactory<CrabAiDbContext>
{
    public CrabAiDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("AI__Postgres__ConnectionString")
            ?? "Host=127.0.0.1;Port=5432;Database=crab_ai;Username=root";

        var options = new DbContextOptionsBuilder<CrabAiDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new CrabAiDbContext(options);
    }
}
