using Crab.Integration.Crm;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Crab.McpServer;
using Crab.Api.Auth;
using Crab.Integration.Auth;
using System.Net.Http.Headers;

namespace Crab.Api.Tests;

public sealed class CrmMcpServerTests
{
    [Fact]
    public async Task Mcp_server_discovers_crm_tools_and_invokes_search_through_the_crm_boundary()
    {
        await using var factory = new McpServerWebApplicationFactory();
        using var httpClient = factory.CreateClient();
        var token = CreateToken("rm-demo-01", "Relationship Manager");
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var loggerFactory = LoggerFactory.Create(_ => { });
        await using var transport = new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = new Uri(httpClient.BaseAddress!, "mcp") },
            httpClient,
            loggerFactory,
            false);
        await using var client = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory);

        var tools = await client.ListToolsAsync();
        var names = tools.Select(tool => tool.Name).ToHashSet(StringComparer.Ordinal);

        Assert.Equal(
            [
                "get_customer",
                "get_customer_campaigns",
                "get_customer_interactions",
                "get_customer_opportunities",
                "search_customer"
            ],
            names.Order(StringComparer.Ordinal));

        var result = await client.CallToolAsync(
            "search_customer",
            new Dictionary<string, object?> { ["query"] = "Nguyễn Văn An" });

        Assert.NotEqual(true, result.IsError);
        Assert.Contains(
            result.Content.OfType<TextContentBlock>().Select(content => content.Text),
            content => content.Contains("CUS-001", StringComparison.Ordinal));
        Assert.Equal("Nguyễn Văn An", factory.CrmClient.LastSearchQuery);
    }

    [Fact]
    public async Task Anonymous_mcp_invocation_is_denied()
    {
        await using var factory = new McpServerWebApplicationFactory();
        using var httpClient = factory.CreateClient();
        using var loggerFactory = LoggerFactory.Create(_ => { });
        await using var transport = new HttpClientTransport(
            new HttpClientTransportOptions { Endpoint = new Uri(httpClient.BaseAddress!, "mcp") },
            httpClient,
            loggerFactory,
            false);
        await using var client = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory);
        var result = await client.CallToolAsync("search_customer", new Dictionary<string, object?> { ["query"] = "CUS-001" });
        Assert.True(result.IsError);
    }

    [Fact]
    public async Task Forged_role_header_does_not_authorize_mcp_invocation()
    {
        await using var factory = new McpServerWebApplicationFactory();
        using var httpClient = factory.CreateClient();
        httpClient.DefaultRequestHeaders.Add("X-Role", "Relationship Manager");
        using var loggerFactory = LoggerFactory.Create(_ => { });
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(httpClient.BaseAddress!, "mcp") }, httpClient, loggerFactory, false);
        await using var client = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory);

        var result = await client.CallToolAsync("get_customer_opportunities", new Dictionary<string, object?> { ["customerId"] = "CUS-001" });

        Assert.True(result.IsError);
    }

    [Fact]
    public async Task Intern_mcp_invocation_of_opportunities_is_denied()
    {
        await using var factory = new McpServerWebApplicationFactory();
        using var httpClient = factory.CreateClient();
        httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", CreateToken("intern-demo-01", "Intern"));
        using var loggerFactory = LoggerFactory.Create(_ => { });
        await using var transport = new HttpClientTransport(new HttpClientTransportOptions { Endpoint = new Uri(httpClient.BaseAddress!, "mcp") }, httpClient, loggerFactory, false);
        await using var client = await McpClient.CreateAsync(transport, loggerFactory: loggerFactory);
        var result = await client.CallToolAsync("get_customer_opportunities", new Dictionary<string, object?> { ["customerId"] = "CUS-001" });
        Assert.True(result.IsError);
    }

    private static string CreateToken(string userId, string role)
    {
        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes("testing-only-crab-demo-signing-key-please-do-not-use"));
        var credentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);
        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken("CRAB.Demo", "CRAB.Demo.Client", [new System.Security.Claims.Claim(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub, userId), new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Role, role)], expires: DateTime.UtcNow.AddMinutes(10), signingCredentials: credentials);
        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
    }

    private sealed class McpServerWebApplicationFactory : WebApplicationFactory<McpServerProgram>
    {
        public FakeCrmClient CrmClient { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICrmClient>();
                services.AddSingleton<ICrmClient>(CrmClient);
            });
        }
    }

    private sealed class FakeCrmClient : ICrmClient
    {
        public string? LastSearchQuery { get; private set; }

        public Task<bool> CheckAvailabilityAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
            string? query,
            int? maturingWithinDays,
            int limit,
            CancellationToken cancellationToken = default)
        {
            LastSearchQuery = query;
            return Task.FromResult<IReadOnlyList<CustomerSummary>>(
            [new CustomerSummary("CUS-001", "Nguyễn Văn An", "Priority", "a***@example.test", "09******12", null)]);
        }

        public Task<CustomerDetails?> GetCustomerAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CustomerDetails?>(new CustomerDetails(
                customerId,
                "Nguyễn Văn An",
                "Priority",
                "a***@example.test",
                "09******12",
                "rm-demo-01",
                [],
                []));

        public Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerInteraction>?>([]);

        public Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerOpportunity>?>([]);

        public Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CampaignSummary>>([]);

        public Task<CampaignSummary?> GetCampaignAsync(string campaignId, CancellationToken cancellationToken = default) =>
            Task.FromResult<CampaignSummary?>(null);

        public Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(string customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CampaignSummary>?>([]);
    }
}
