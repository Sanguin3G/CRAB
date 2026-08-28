using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Crab.Api.Integrations.Crm;
using Crab.Contracts.Auth;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Customers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.Api.Tests;

public sealed class AuthorizationApiTests
{
    [Fact]
    public async Task Anonymous_direct_crm_route_is_rejected()
    {
        await using var factory = new AuthorizationWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/customers?query=CUS-001");
        request.Headers.Add("X-Crab-Test-Anonymous", "true");

        using var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Intern_can_search_customers_but_cannot_read_opportunities()
    {
        await using var factory = new AuthorizationWebApplicationFactory();
        using var client = factory.CreateClient();
        await AuthenticateAsync(client, "intern-demo", "crab-intern-2026");

        using var search = await client.GetAsync("/api/customers?query=CUS-001");
        using var opportunities = await client.GetAsync("/api/customers/CUS-001/opportunities");

        Assert.Equal(HttpStatusCode.OK, search.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, opportunities.StatusCode);
        Assert.Equal(0, factory.CrmClient.OpportunityRequests);
    }

    [Theory]
    [InlineData("rm-demo", "crab-rm-2026")]
    [InlineData("branch-manager-demo", "crab-manager-2026")]
    public async Task Full_crm_read_role_can_read_opportunities(string username, string password)
    {
        await using var factory = new AuthorizationWebApplicationFactory();
        using var client = factory.CreateClient();
        await AuthenticateAsync(client, username, password);

        using var response = await client.GetAsync("/api/customers/CUS-001/opportunities");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, factory.CrmClient.OpportunityRequests);
    }

    private static async Task AuthenticateAsync(HttpClient client, string username, string password)
    {
        using var login = await client.PostAsJsonAsync("/api/auth/login", new DemoLoginRequest(username, password));
        var result = await login.Content.ReadFromJsonAsync<DemoLoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result!.Token);
    }

    private sealed class AuthorizationWebApplicationFactory : WebApplicationFactory<Program>
    {
        public AuthorizationCrmClient CrmClient { get; } = new();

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

    private sealed class AuthorizationCrmClient : ICrmClient
    {
        public int OpportunityRequests { get; private set; }

        public Task<bool> CheckAvailabilityAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(string? query, int? maturingWithinDays, int limit, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<CustomerSummary>>([new("CUS-001", "Nguyễn Văn An", "Priority", "a***@example.test", "09******12", null)]);

        public Task<CustomerDetails?> GetCustomerAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<CustomerDetails?>(null);

        public Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CustomerInteraction>?>([]);

        public Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(string customerId, CancellationToken cancellationToken = default)
        {
            OpportunityRequests++;
            return Task.FromResult<IReadOnlyList<CustomerOpportunity>?>([]);
        }

        public Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CampaignSummary>>([]);

        public Task<CampaignSummary?> GetCampaignAsync(string campaignId, CancellationToken cancellationToken = default) => Task.FromResult<CampaignSummary?>(null);

        public Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(string customerId, CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<CampaignSummary>?>([]);
    }
}
