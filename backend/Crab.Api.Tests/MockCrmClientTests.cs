using System.Net;
using System.Net.Http.Json;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Integration.Crm;
using Crab.Contracts.Customers;
using Crab.Contracts.Campaigns;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crab.Api.Tests;

public sealed class MockCrmClientTests
{
    [Fact]
    public async Task Search_encodes_vietnamese_query_and_maps_response()
    {
        var handler = new RecordingHandler(request =>
        {
            var query = QueryHelpers.ParseQuery(request.RequestUri!.Query);

            Assert.Equal("Nguyễn", query["query"].ToString());
            Assert.Equal("30", query["maturingWithinDays"].ToString());
            Assert.Equal("25", query["limit"].ToString());

            return JsonResponse(new[]
            {
                new
                {
                    customerId = "CUS-001",
                    displayName = "Nguyễn Văn An",
                    segmentCode = "Priority",
                    maskedEmail = "a***@example.test",
                    maskedPhone = "09******12",
                    nearestMaturityDate = "2026-08-13"
                }
            });
        });
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        var results = await crmClient.SearchCustomersAsync(" Nguyễn ", 30, 25);

        var result = Assert.Single(results);
        Assert.Equal("CUS-001", result.Id);
        Assert.Equal("Nguyễn Văn An", result.FullName);
        Assert.Equal(new DateOnly(2026, 8, 13), result.NearestMaturityDate);
    }

    [Fact]
    public async Task Details_are_mapped_to_normalized_contracts()
    {
        var handler = new RecordingHandler(_ => JsonResponse(new
        {
            customerId = "CUS-001",
            displayName = "Nguyễn Văn An",
            segmentCode = "Priority",
            maskedEmail = "a***@example.test",
            maskedPhone = "09******12",
            assignedRmId = "rm-demo-01",
            productHoldings = new[]
            {
                new
                {
                    holdingId = "HOLD-001",
                    productCode = "TD-001",
                    productName = "Term deposit",
                    productType = "TermDeposit",
                    startDate = "2026-02-06",
                    maturityDate = "2026-08-13",
                    status = "Active"
                }
            }
        }));
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        var customer = await crmClient.GetCustomerAsync("CUS-001");

        Assert.NotNull(customer);
        Assert.Equal("CUS-001", customer.Id);
        Assert.Equal("rm-demo-01", customer.AssignedRmId);
        Assert.Equal("HOLD-001", Assert.Single(customer.ProductHoldings).Id);

        var source = Assert.Single(customer.Sources);
        Assert.Equal("Local Mock CRM", source.System);
        Assert.Equal("/api/customers/CUS-001", source.Endpoint);
        Assert.Equal("CUS-001", source.RecordId);
        Assert.Equal(
            new DateTimeOffset(2026, 8, 6, 12, 0, 0, TimeSpan.Zero),
            source.RetrievedAt);
    }

    [Fact]
    public async Task Health_check_reports_provider_availability()
    {
        var handler = new RecordingHandler(request =>
        {
            Assert.Equal("/health", request.RequestUri!.AbsolutePath);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        Assert.True(await crmClient.CheckAvailabilityAsync());
    }

    [Fact]
    public async Task Health_check_returns_false_when_provider_cannot_be_reached()
    {
        var handler = new RecordingHandler(_ => throw new HttpRequestException());
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        Assert.False(await crmClient.CheckAvailabilityAsync());
    }

    [Fact]
    public async Task Not_found_details_return_null()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        var customer = await crmClient.GetCustomerAsync("UNKNOWN");

        Assert.Null(customer);
    }

    [Fact]
    public async Task Interactions_are_mapped_from_the_mock_provider()
    {
        var handler = new RecordingHandler(request =>
        {
            Assert.Equal("/api/customers/CUS-001/interactions", request.RequestUri!.AbsolutePath);
            return JsonResponse(new[]
            {
                new
                {
                    interactionId = "INT-001",
                    occurredAt = "2026-08-05T10:00:00+00:00",
                    channel = "Phone",
                    subject = "Maturity review",
                    summary = "Reviewed renewal options.",
                    outcome = "Follow-up scheduled"
                }
            });
        });
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        var interactions = await crmClient.GetInteractionsAsync("CUS-001");

        var interaction = Assert.Single(interactions!);
        Assert.Equal("INT-001", interaction.Id);
        Assert.Equal("Phone", interaction.Channel);
    }

    [Fact]
    public async Task Opportunities_are_mapped_from_the_mock_provider()
    {
        var handler = new RecordingHandler(request =>
        {
            Assert.Equal("/api/customers/CUS-001/opportunities", request.RequestUri!.AbsolutePath);
            return JsonResponse(new[]
            {
                new
                {
                    opportunityId = "OPP-001",
                    title = "Term deposit renewal",
                    productType = "TermDeposit",
                    stage = "Qualified",
                    estimatedValue = 350000000m,
                    currencyCode = "VND",
                    expectedCloseDate = "2026-08-20",
                    nextStep = "Compare renewal terms"
                }
            });
        });
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        var opportunities = await crmClient.GetOpportunitiesAsync("CUS-001");

        var opportunity = Assert.Single(opportunities!);
        Assert.Equal("OPP-001", opportunity.Id);
        Assert.Equal(350000000m, opportunity.EstimatedValue);
        Assert.Equal(new DateOnly(2026, 8, 20), opportunity.ExpectedCloseDate);
    }

    [Fact]
    public async Task Campaigns_are_mapped_from_the_mock_provider()
    {
        var handler = new RecordingHandler(request =>
        {
            Assert.Equal("/api/customers/CUS-001/campaigns", request.RequestUri!.AbsolutePath);
            return JsonResponse(new[]
            {
                new
                {
                    campaignId = "CMP-INS-001",
                    name = "Gia đình vững vàng",
                    objective = "Family protection outreach",
                    status = "Active",
                    startDate = "2026-07-07",
                    endDate = "2026-10-05",
                    productCode = "INS-001"
                }
            });
        });
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        var campaigns = await crmClient.GetCustomerCampaignsAsync("CUS-001");

        var campaign = Assert.Single(campaigns!);
        Assert.Equal("CMP-INS-001", campaign.Id);
        Assert.Equal("Active", campaign.Status);
        Assert.Equal("INS-001", campaign.ProductCode);
    }

    [Fact]
    public async Task Server_failure_becomes_unavailable_exception()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError));
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        await Assert.ThrowsAsync<CrmApiUnavailableException>(() =>
            crmClient.SearchCustomersAsync(null, null, 25));
    }

    [Fact]
    public async Task Timeout_becomes_timeout_exception()
    {
        var handler = new RecordingHandler(_ => throw new TaskCanceledException());
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        await Assert.ThrowsAsync<CrmApiTimeoutException>(() =>
            crmClient.SearchCustomersAsync(null, null, 25));
    }

    [Fact]
    public async Task Malformed_json_becomes_bad_response_exception()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{not-json", System.Text.Encoding.UTF8, "application/json")
        });
        using var client = CreateClient(handler);
        var crmClient = CreateCrmClient(client);

        await Assert.ThrowsAsync<CrmApiBadResponseException>(() =>
            crmClient.SearchCustomersAsync(null, null, 25));
    }

    [Fact]
    public async Task Caller_cancellation_is_preserved()
    {
        using var client = CreateClient(new RecordingHandler(_ => throw new OperationCanceledException()));
        var crmClient = CreateCrmClient(client);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            crmClient.SearchCustomersAsync(null, null, 25, cancellation.Token));
    }

    private static MockCrmClient CreateCrmClient(HttpClient httpClient) =>
        new(
            httpClient,
            Options.Create(new CrmApiOptions
            {
                Enabled = true,
                BaseUrl = "https://localhost:7301",
                TimeoutSeconds = 10
            }),
            new FixedTimeProvider(new DateTimeOffset(2026, 8, 6, 12, 0, 0, TimeSpan.Zero)),
            LoggerFactory.Create(_ => { }).CreateLogger<MockCrmClient>());

    private static HttpClient CreateClient(RecordingHandler handler) =>
        new(handler)
        {
            BaseAddress = new Uri("https://localhost:7301")
        };

    private static HttpResponseMessage JsonResponse<T>(T value) =>
        new(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(value)
        };

    private sealed class RecordingHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory(request));
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
