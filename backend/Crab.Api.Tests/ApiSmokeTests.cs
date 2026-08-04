using System.Net;
using System.Net.Http.Json;
using Crab.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Crab.Api.Tests;

public sealed class ApiSmokeTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public ApiSmokeTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
    }

    [Fact]
    public async Task Health_returns_ok()
    {
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task System_info_returns_shared_contract()
    {
        using var response = await client.GetAsync("/api/system/info");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var systemInfo = await response.Content.ReadFromJsonAsync<SystemInfoResponse>();

        Assert.NotNull(systemInfo);
        Assert.Equal("CRAB API", systemInfo.ApplicationName);
        Assert.False(string.IsNullOrWhiteSpace(systemInfo.Version));
        Assert.Equal(TimeSpan.Zero, systemInfo.ServerTimeUtc.Offset);
        Assert.NotEqual(default, systemInfo.ServerTimeUtc);
    }
}
