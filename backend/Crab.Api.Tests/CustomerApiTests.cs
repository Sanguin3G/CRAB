using System.Net;
using System.Net.Http.Json;
using Crab.Api.AI;
using Crab.Api.Integrations.Crm;
using Crab.Contracts.Crm;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Customers;
using Crab.Contracts.Sources;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.Api.Tests;

public sealed class CustomerApiTests
{
    [Fact]
    public async Task Search_returns_normalized_customer_contracts()
    {
        var stub = new StubCrmClient
        {
            SearchResults =
            [
                new CustomerSummary(
                    "CUS-001",
                    "Nguyễn Văn An",
                    "Priority",
                    "a***@example.test",
                    "09******12",
                    new DateOnly(2026, 8, 13))
            ]
        };

        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers?query=CUS-001");
        var customers = await response.Content.ReadFromJsonAsync<List<CustomerSummary>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("CUS-001", Assert.Single(customers!).Id);
        Assert.Equal("CUS-001", stub.LastQuery);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    [InlineData(0, 0)]
    [InlineData(101, 0)]
    public async Task Invalid_customer_filters_return_bad_request(int value, int parameterSelector = 1)
    {
        var stub = new StubCrmClient();
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();
        var path = parameterSelector == 0
            ? $"/api/customers?limit={value}"
            : $"/api/customers?maturingWithinDays={value}";

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(stub.SearchCalled);
    }

    [Fact]
    public async Task Known_customer_returns_details()
    {
        var stub = new StubCrmClient
        {
            Customer = new CustomerDetails(
                "CUS-001",
                "Nguyễn Văn An",
                "Priority",
                "a***@example.test",
                "09******12",
                "rm-demo-01",
                [],
                [new SourceReference("Local Mock CRM", "/api/customers/CUS-001", "CUS-001", new DateTimeOffset(2026, 8, 6, 12, 0, 0, TimeSpan.Zero))])
        };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers/CUS-001");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<CustomerDetails>();
        var source = Assert.Single(customer!.Sources);

        Assert.Equal("CUS-001", customer.Id);
        Assert.Equal("Local Mock CRM", source.System);
        Assert.Equal("/api/customers/CUS-001", source.Endpoint);
    }

    [Fact]
    public async Task Unknown_customer_returns_not_found()
    {
        var stub = new StubCrmClient { Customer = null };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers/UNKNOWN");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Known_customer_interactions_return_normalized_contracts()
    {
        var stub = new StubCrmClient
        {
            Interactions =
            [
                new CustomerInteraction(
                    "INT-001",
                    new DateTimeOffset(2026, 8, 5, 10, 0, 0, TimeSpan.Zero),
                    "Phone",
                    "Maturity review",
                    "Reviewed renewal options.",
                    "Follow-up scheduled")
            ]
        };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers/CUS-001/interactions");
        var interactions = await response.Content.ReadFromJsonAsync<List<CustomerInteraction>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("INT-001", Assert.Single(interactions!).Id);
    }

    [Fact]
    public async Task Known_customer_opportunities_return_normalized_contracts()
    {
        var stub = new StubCrmClient
        {
            Opportunities =
            [
                new CustomerOpportunity(
                    "OPP-001",
                    "Term deposit renewal",
                    "TermDeposit",
                    "Qualified",
                    350_000_000m,
                    "VND",
                    new DateOnly(2026, 8, 20),
                    "Compare renewal terms")
            ]
        };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers/CUS-001/opportunities");
        var opportunities = await response.Content.ReadFromJsonAsync<List<CustomerOpportunity>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("OPP-001", Assert.Single(opportunities!).Id);
    }

    [Fact]
    public async Task Crm_unavailable_maps_to_bad_gateway()
    {
        var stub = new StubCrmClient
        {
            Failure = new CrmApiUnavailableException("test")
        };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Crm_timeout_maps_to_gateway_timeout()
    {
        var stub = new StubCrmClient
        {
            Failure = new CrmApiTimeoutException("test")
        };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/customers");

        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
    }

    [Fact]
    public async Task Crm_status_reports_local_synthetic_provider()
    {
        var stub = new StubCrmClient { Available = true };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/crm/status");
        var status = await response.Content.ReadFromJsonAsync<CrmProviderStatus>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(status);
        Assert.Equal("LocalMock", status.Provider);
        Assert.Equal("Local CRM Simulation", status.DisplayName);
        Assert.True(status.UsesSyntheticData);
        Assert.True(status.Available);
    }

    [Fact]
    public async Task Crm_status_reports_unavailable_without_failing()
    {
        var stub = new StubCrmClient { Available = false };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/crm/status");
        var status = await response.Content.ReadFromJsonAsync<CrmProviderStatus>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(status);
        Assert.False(status.Available);
        Assert.True(status.UsesSyntheticData);
    }

    [Fact]
    public async Task Mcp_status_reports_a_complete_live_crm_tool_surface()
    {
        var stub = new StubCrmClient();
        var mcp = new StubMcpCrmClient
        {
            ToolNames = new HashSet<string>(
            [
                "search_customer",
                "get_customer",
                "get_customer_interactions",
                "get_customer_opportunities",
                "get_customer_campaigns"
            ], StringComparer.Ordinal)
        };
        using var factory = CreateFactory(stub, mcp);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/mcp/status");
        var status = await response.Content.ReadFromJsonAsync<CrmMcpStatus>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(status);
        Assert.Equal("CRM MCP Server", status.DisplayName);
        Assert.True(status.Configured);
        Assert.True(status.Available);
        Assert.Equal(5, status.DiscoveredToolCount);
        Assert.Equal(5, status.RequiredToolCount);
        Assert.True(mcp.ProbeCalled);
    }

    [Fact]
    public async Task Mcp_status_reports_unavailable_when_the_live_probe_fails()
    {
        var stub = new StubCrmClient();
        var mcp = new StubMcpCrmClient { ProbeFailure = new McpCrmException("test") };
        using var factory = CreateFactory(stub, mcp);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/mcp/status");
        var status = await response.Content.ReadFromJsonAsync<CrmMcpStatus>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(status);
        Assert.True(status.Configured);
        Assert.False(status.Available);
        Assert.Equal(0, status.DiscoveredToolCount);
        Assert.True(mcp.ProbeCalled);
    }

    [Fact]
    public async Task Campaign_routes_return_normalized_campaign_contracts()
    {
        var campaign = new CampaignSummary(
            "CMP-INS-001",
            "Gia đình vững vàng",
            "Family protection outreach",
            "Active",
            new DateOnly(2026, 7, 7),
            new DateOnly(2026, 10, 5),
            "INS-001");
        var stub = new StubCrmClient { Campaigns = [campaign], CustomerCampaigns = [campaign] };
        using var factory = CreateFactory(stub);
        using var client = factory.CreateClient();

        using var allResponse = await client.GetAsync("/api/campaigns");
        using var customerResponse = await client.GetAsync("/api/customers/CUS-001/campaigns");
        var campaigns = await allResponse.Content.ReadFromJsonAsync<List<CampaignSummary>>();
        var customerCampaigns = await customerResponse.Content.ReadFromJsonAsync<List<CampaignSummary>>();

        Assert.Equal(HttpStatusCode.OK, allResponse.StatusCode);
        Assert.Equal("CMP-INS-001", Assert.Single(campaigns!).Id);
        Assert.Equal(HttpStatusCode.OK, customerResponse.StatusCode);
        Assert.Equal("CUS-001", stub.LastCampaignCustomerId);
        Assert.Equal("CMP-INS-001", Assert.Single(customerCampaigns!).Id);
    }

    private static WebApplicationFactory<Program> CreateFactory(
        StubCrmClient stub,
        StubMcpCrmClient? mcpClient = null)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            if (mcpClient is not null)
            {
                builder.ConfigureAppConfiguration(configuration =>
                {
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["McpCrm:Enabled"] = "true",
                            ["McpCrm:Endpoint"] = "http://localhost:7401/mcp"
                        });
                });
            }

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<ICrmClient>();
                services.AddSingleton<ICrmClient>(stub);

                if (mcpClient is not null)
                {
                    services.RemoveAll<ICrmMcpClient>();
                    services.AddSingleton<ICrmMcpClient>(mcpClient);
                }
            });
        });
    }

    private sealed class StubMcpCrmClient : ICrmMcpClient
    {
        public IReadOnlySet<string> ToolNames { get; init; } = new HashSet<string>(StringComparer.Ordinal);

        public Exception? ProbeFailure { get; init; }

        public bool ProbeCalled { get; private set; }

        public Task<IReadOnlySet<string>> GetToolNamesAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(ToolNames);

        public Task<IReadOnlySet<string>> ProbeToolNamesAsync(CancellationToken cancellationToken = default)
        {
            ProbeCalled = true;
            return ProbeFailure is null
                ? Task.FromResult(ToolNames)
                : Task.FromException<IReadOnlySet<string>>(ProbeFailure);
        }

        public Task<string> CallToolAsync(
            string toolName,
            IReadOnlyDictionary<string, object?> arguments,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class StubCrmClient : ICrmClient
    {
        public IReadOnlyList<CustomerSummary> SearchResults { get; init; } = [];

        public CustomerDetails? Customer { get; init; } =
            new(
                "CUS-001",
                "Nguyễn Văn An",
                "Priority",
                "a***@example.test",
                "09******12",
                "rm-demo-01",
                [],
                []);

        public IReadOnlyList<CustomerInteraction> Interactions { get; init; } = [];

        public IReadOnlyList<CustomerOpportunity> Opportunities { get; init; } = [];

        public IReadOnlyList<CampaignSummary> Campaigns { get; init; } = [];

        public IReadOnlyList<CampaignSummary>? CustomerCampaigns { get; init; }

        public Exception? Failure { get; init; }

        public bool Available { get; init; } = true;

        public bool SearchCalled { get; private set; }

        public string? LastQuery { get; private set; }

        public string? LastCampaignCustomerId { get; private set; }

        public Task<bool> CheckAvailabilityAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Available);

        public Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
            string? query,
            int? maturingWithinDays,
            int limit,
            CancellationToken cancellationToken = default)
        {
            SearchCalled = true;
            LastQuery = query;
            return Failure is null
                ? Task.FromResult(SearchResults)
                : Task.FromException<IReadOnlyList<CustomerSummary>>(Failure);
        }

        public Task<CustomerDetails?> GetCustomerAsync(
            string customerId,
            CancellationToken cancellationToken = default) =>
            Failure is null
                ? Task.FromResult(Customer)
                : Task.FromException<CustomerDetails?>(Failure);

        public Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(
            string customerId,
            CancellationToken cancellationToken = default) =>
            Failure is null
                ? Task.FromResult<IReadOnlyList<CustomerInteraction>?>(Interactions)
                : Task.FromException<IReadOnlyList<CustomerInteraction>?>(Failure);

        public Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(
            string customerId,
            CancellationToken cancellationToken = default) =>
            Failure is null
                ? Task.FromResult<IReadOnlyList<CustomerOpportunity>?>(Opportunities)
                : Task.FromException<IReadOnlyList<CustomerOpportunity>?>(Failure);

        public Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(
            CancellationToken cancellationToken = default) =>
            Failure is null
                ? Task.FromResult(Campaigns)
                : Task.FromException<IReadOnlyList<CampaignSummary>>(Failure);

        public Task<CampaignSummary?> GetCampaignAsync(
            string campaignId,
            CancellationToken cancellationToken = default) =>
            Failure is null
                ? Task.FromResult(Campaigns.SingleOrDefault(campaign => campaign.Id == campaignId))
                : Task.FromException<CampaignSummary?>(Failure);

        public Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(
            string customerId,
            CancellationToken cancellationToken = default) =>
            GetCustomerCampaignsAndRecordAsync(customerId);

        private Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAndRecordAsync(string customerId)
        {
            LastCampaignCustomerId = customerId;
            return Failure is null
                ? Task.FromResult<IReadOnlyList<CampaignSummary>?>(CustomerCampaigns ?? Campaigns)
                : Task.FromException<IReadOnlyList<CampaignSummary>?>(Failure);
        }
    }
}
