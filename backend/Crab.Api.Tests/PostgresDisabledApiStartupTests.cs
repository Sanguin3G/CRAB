using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Crab.Api.Tests;

public sealed class PostgresDisabledApiStartupTests
{
    [Fact]
    public async Task Api_starts_when_optional_postgres_is_disabled()
    {
        using var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(
                (_, configuration) => configuration.AddInMemoryCollection(
                [
                    new KeyValuePair<string, string?>("AI:Postgres:Enabled", "false"),
                    new KeyValuePair<string, string?>("AI:Postgres:ConnectionString", string.Empty)
                ])));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        Assert.True(response.IsSuccessStatusCode);
    }
}
