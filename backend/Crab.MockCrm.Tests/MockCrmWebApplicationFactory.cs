using Crab.MockCrm.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.MockCrm.Tests;

public sealed class MockCrmWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");

    public MockCrmWebApplicationFactory()
    {
        connection.Open();
    }

    public DateTimeOffset FixedUtcNow { get; } = new(2026, 8, 6, 0, 0, 0, TimeSpan.Zero);

    public async Task InitializeDatabaseAsync()
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MockCrmDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var seeder = scope.ServiceProvider.GetRequiredService<MockCrmSeeder>();
        await seeder.SeedAsync(
            dbContext,
            scope.ServiceProvider.GetRequiredService<TimeProvider>());
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<MockCrmDbContext>>();
            services.RemoveAll<SqliteConnection>();
            services.RemoveAll<TimeProvider>();

            services.AddSingleton(connection);
            services.AddDbContext<MockCrmDbContext>((serviceProvider, options) =>
                options.UseSqlite(serviceProvider.GetRequiredService<SqliteConnection>()));
            services.AddSingleton<TimeProvider>(new FixedTimeProvider(FixedUtcNow));
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            connection.Dispose();
        }

        base.Dispose(disposing);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
