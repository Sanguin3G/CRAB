using System.Net;
using System.Net.Http.Json;
using Crab.MockCrm.Contracts;
using Crab.MockCrm.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Crab.MockCrm.Tests;

public sealed class MockCrmApiTests : IClassFixture<MockCrmWebApplicationFactory>, IAsyncLifetime
{
    private readonly MockCrmWebApplicationFactory factory;
    private readonly HttpClient client;

    public MockCrmApiTests(MockCrmWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await factory.InitializeDatabaseAsync();
    }

    public Task DisposeAsync()
    {
        client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Health_can_reach_sqlite()
    {
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_returns_seeded_customers_and_honors_limit()
    {
        using var response = await client.GetAsync("/api/customers?limit=2");
        var customers = await response.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(customers);
        Assert.Equal(2, customers.Count);
    }

    [Fact]
    public async Task Search_by_id_and_partial_vietnamese_name_returns_expected_customer()
    {
        using var idResponse = await client.GetAsync("/api/customers?query=CUS-001");
        var idResults = await idResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        using var nameResponse = await client.GetAsync("/api/customers?query=Nguyễn");
        var nameResults = await nameResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        using var sentenceResponse = await client.GetAsync("/api/customers?query=Nguyễn Văn An.");
        var sentenceResults = await sentenceResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        using var conversationalResponse = await client.GetAsync("/api/customers?query=Cho tôi xem Nguyễn Văn An.");
        var conversationalResults = await conversationalResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        using var accentlessResponse = await client.GetAsync("/api/customers?query=Nguyen%20Van%20An");
        var accentlessResults = await accentlessResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        Assert.Equal(HttpStatusCode.OK, idResponse.StatusCode);
        Assert.Single(idResults!);
        Assert.Equal("CUS-001", idResults![0].CustomerId);
        Assert.Equal(HttpStatusCode.OK, nameResponse.StatusCode);
        Assert.Contains(nameResults!, result => result.DisplayName == "Nguyễn Văn An");
        Assert.Equal(HttpStatusCode.OK, sentenceResponse.StatusCode);
        Assert.Contains(sentenceResults!, result => result.CustomerId == "CUS-001");
        Assert.Equal(HttpStatusCode.OK, conversationalResponse.StatusCode);
        Assert.Contains(conversationalResults!, result => result.CustomerId == "CUS-001");
        Assert.Equal(HttpStatusCode.OK, accentlessResponse.StatusCode);
        Assert.Contains(accentlessResults!, result => result.CustomerId == "CUS-001");
    }

    [Fact]
    public async Task Unknown_search_returns_empty_array()
    {
        using var response = await client.GetAsync("/api/customers?query=does-not-exist");
        var customers = await response.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(customers!);
    }

    [Fact]
    public async Task Maturity_filter_includes_today_and_excludes_inactive_or_matured_products()
    {
        using var todayResponse = await client.GetAsync("/api/customers?maturingWithinDays=0");
        var todayResults = await todayResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        using var withinThirtyResponse = await client.GetAsync("/api/customers?maturingWithinDays=30");
        var withinThirtyResults = await withinThirtyResponse.Content.ReadFromJsonAsync<List<CustomerListItemResponse>>();

        Assert.Equal(HttpStatusCode.OK, todayResponse.StatusCode);
        Assert.Single(todayResults!);
        Assert.Equal("CUS-012", todayResults![0].CustomerId);
        Assert.Equal(HttpStatusCode.OK, withinThirtyResponse.StatusCode);
        Assert.DoesNotContain(withinThirtyResults!, result => result.CustomerId is "CUS-005" or "CUS-008" or "CUS-010");
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(366)]
    public async Task Invalid_maturity_filter_returns_bad_request(int days)
    {
        using var response = await client.GetAsync($"/api/customers?maturingWithinDays={days}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Invalid_limit_returns_bad_request(int limit)
    {
        using var response = await client.GetAsync($"/api/customers?limit={limit}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Known_customer_returns_details_and_product_holdings()
    {
        using var response = await client.GetAsync("/api/customers/CUS-001");
        var customer = await response.Content.ReadFromJsonAsync<CustomerDetailsResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(customer);
        Assert.Equal("Nguyễn Văn An", customer.DisplayName);
        Assert.Equal("Priority", customer.SegmentCode);
        Assert.Equal("rm-demo-01", customer.AssignedRmId);
        Assert.NotEmpty(customer.ProductHoldings);
        Assert.Equal("Active", customer.ProductHoldings[0].Status);
        Assert.Equal(new DateOnly(2026, 8, 13), customer.ProductHoldings[0].MaturityDate);
    }

    [Fact]
    public async Task Unknown_customer_returns_not_found()
    {
        using var response = await client.GetAsync("/api/customers/UNKNOWN");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Known_customer_interactions_are_sorted_newest_first()
    {
        using var response = await client.GetAsync("/api/customers/CUS-001/interactions");
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var interactions = await response.Content.ReadFromJsonAsync<List<InteractionResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(interactions);
        Assert.Equal("INT-001", interactions[0].InteractionId);
        Assert.Equal(2, interactions.Count);
    }

    [Fact]
    public async Task Known_customer_opportunities_return_seeded_pipeline()
    {
        using var response = await client.GetAsync("/api/customers/CUS-001/opportunities");
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        var opportunities = await response.Content.ReadFromJsonAsync<List<OpportunityResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(opportunities);
        Assert.Equal(2, opportunities.Count);
        Assert.Equal("Qualified", opportunities[0].Stage);
    }

    [Fact]
    public async Task Campaigns_return_seeded_campaigns_and_customer_relationship()
    {
        using var allResponse = await client.GetAsync("/api/campaigns");
        var allCampaigns = await allResponse.Content.ReadFromJsonAsync<List<CampaignResponse>>();

        using var customerResponse = await client.GetAsync("/api/customers/CUS-001/campaigns");
        var customerCampaigns = await customerResponse.Content.ReadFromJsonAsync<List<CampaignResponse>>();

        Assert.Equal(HttpStatusCode.OK, allResponse.StatusCode);
        Assert.Contains(allCampaigns!, campaign => campaign.CampaignId == "CMP-INS-001");
        Assert.Equal(HttpStatusCode.OK, customerResponse.StatusCode);
        Assert.Contains(customerCampaigns!, campaign => campaign.CampaignId == "CMP-INS-001");
    }

    [Fact]
    public async Task Customer_without_campaigns_returns_empty_array()
    {
        using var response = await client.GetAsync("/api/customers/CUS-002/campaigns");
        var campaigns = await response.Content.ReadFromJsonAsync<List<CampaignResponse>>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Empty(campaigns!);
    }

    [Fact]
    public async Task Unknown_campaign_and_customer_return_not_found()
    {
        using var campaignResponse = await client.GetAsync("/api/campaigns/UNKNOWN");
        using var customerResponse = await client.GetAsync("/api/customers/UNKNOWN/campaigns");

        Assert.Equal(HttpStatusCode.NotFound, campaignResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, customerResponse.StatusCode);
    }

    [Fact]
    public async Task Unknown_customer_related_routes_return_not_found()
    {
        using var interactionsResponse = await client.GetAsync("/api/customers/UNKNOWN/interactions");
        using var opportunitiesResponse = await client.GetAsync("/api/customers/UNKNOWN/opportunities");

        Assert.Equal(HttpStatusCode.NotFound, interactionsResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, opportunitiesResponse.StatusCode);
    }

    [Fact]
    public async Task Seeder_is_idempotent()
    {
        await factory.InitializeDatabaseAsync();

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<MockCrmDbContext>();

        Assert.Equal(15, await dbContext.Customers.CountAsync());
        Assert.Equal(23, await dbContext.ProductHoldings.CountAsync());
        Assert.Equal(6, await dbContext.Interactions.CountAsync());
        Assert.Equal(5, await dbContext.Opportunities.CountAsync());
        Assert.Equal(2, await dbContext.Campaigns.CountAsync());
        Assert.Equal(3, await dbContext.CampaignCustomers.CountAsync());
    }
}
