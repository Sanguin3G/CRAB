using Crab.Api.Integrations.Crm;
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

namespace Crab.Api.Tests;

public sealed class CrmMcpServerTests
{
    [Fact]
    public async Task Mcp_server_discovers_crm_tools_and_invokes_search_through_the_crm_boundary()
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
