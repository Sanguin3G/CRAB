using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Crab.Integration.Configuration;
using Crab.Integration.Crm.Contracts;
using Crab.Contracts.Customers;
using Crab.Contracts.Campaigns;
using Crab.Contracts.Sources;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;

namespace Crab.Integration.Crm;

public sealed class MockCrmClient(
    HttpClient httpClient,
    IOptions<CrmApiOptions> options,
    TimeProvider timeProvider,
    ILogger<MockCrmClient> logger) : ICrmClient
{
    private readonly CrmApiOptions options = options.Value;

    public async Task<bool> CheckAvailabilityAsync(
        CancellationToken cancellationToken = default)
    {
        if (!options.Enabled)
        {
            return false;
        }

        try
        {
            using var response = await httpClient.GetAsync("/health", cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning(
                    "CRM health check returned status code {StatusCode}",
                    (int)response.StatusCode);
            }

            return response.IsSuccessStatusCode;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning("CRM health check timed out");
            return false;
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "CRM health check could not reach the provider");
            return false;
        }
    }

    public async Task<IReadOnlyList<CustomerSummary>> SearchCustomersAsync(
        string? query,
        int? maturingWithinDays,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var queryParameters = new List<KeyValuePair<string, string?>>
        {
            new("limit", limit.ToString(System.Globalization.CultureInfo.InvariantCulture))
        };

        if (!string.IsNullOrWhiteSpace(query))
        {
            queryParameters.Add(new("query", query.Trim()));
        }

        if (maturingWithinDays.HasValue)
        {
            queryParameters.Add(new(
                "maturingWithinDays",
                maturingWithinDays.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        }

        var requestUri = QueryHelpers.AddQueryString("/api/customers", queryParameters);
        using var response = await SendAsync("search customers", requestUri, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "search customers");
        }

        var payload = await ReadJsonAsync<IReadOnlyList<MockCustomerListItemResponse>>(
            response,
            "search customers",
            cancellationToken);

        return payload.Select(Map).ToArray();
    }

    public async Task<CustomerDetails?> GetCustomerAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}";
        using var response = await SendAsync("get customer", requestUri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "get customer");
        }

        var payload = await ReadJsonAsync<MockCustomerDetailsResponse>(
            response,
            "get customer",
            cancellationToken);

        return Map(payload);
    }

    public async Task<IReadOnlyList<CustomerInteraction>?> GetInteractionsAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}/interactions";
        using var response = await SendAsync("get customer interactions", requestUri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "get customer interactions");
        }

        var payload = await ReadJsonAsync<IReadOnlyList<MockInteractionResponse>>(
            response,
            "get customer interactions",
            cancellationToken);

        return payload.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<CustomerOpportunity>?> GetOpportunitiesAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}/opportunities";
        using var response = await SendAsync("get customer opportunities", requestUri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "get customer opportunities");
        }

        var payload = await ReadJsonAsync<IReadOnlyList<MockOpportunityResponse>>(
            response,
            "get customer opportunities",
            cancellationToken);

        return payload.Select(Map).ToArray();
    }

    public async Task<IReadOnlyList<CampaignSummary>> GetCampaignsAsync(
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync("get campaigns", "/api/campaigns", cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "get campaigns");
        }

        var payload = await ReadJsonAsync<IReadOnlyList<MockCampaignResponse>>(
            response,
            "get campaigns",
            cancellationToken);

        return payload.Select(Map).ToArray();
    }

    public async Task<CampaignSummary?> GetCampaignAsync(
        string campaignId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/campaigns/{Uri.EscapeDataString(campaignId)}";
        using var response = await SendAsync("get campaign", requestUri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "get campaign");
        }

        var payload = await ReadJsonAsync<MockCampaignResponse>(
            response,
            "get campaign",
            cancellationToken);

        return Map(payload);
    }

    public async Task<IReadOnlyList<CampaignSummary>?> GetCustomerCampaignsAsync(
        string customerId,
        CancellationToken cancellationToken = default)
    {
        var requestUri = $"/api/customers/{Uri.EscapeDataString(customerId)}/campaigns";
        using var response = await SendAsync("get customer campaigns", requestUri, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            throw CreateResponseException(response, "get customer campaigns");
        }

        var payload = await ReadJsonAsync<IReadOnlyList<MockCampaignResponse>>(
            response,
            "get customer campaigns",
            cancellationToken);

        return payload.Select(Map).ToArray();
    }

    private async Task<HttpResponseMessage> SendAsync(
        string operation,
        string requestUri,
        CancellationToken cancellationToken)
    {
        if (!options.Enabled)
        {
            throw new CrmApiDisabledException();
        }

        try
        {
            return await httpClient.GetAsync(requestUri, cancellationToken);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new CrmApiTimeoutException($"The mock CRM request timed out during {operation}.");
        }
        catch (HttpRequestException exception)
        {
            logger.LogWarning(exception, "CRM request failed during {Operation}", operation);
            throw new CrmApiUnavailableException(
                $"The mock CRM was unavailable during {operation}.",
                exception);
        }
    }

    private async Task<T> ReadJsonAsync<T>(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
                ?? throw new CrmApiBadResponseException(
                    (int)response.StatusCode,
                    $"The mock CRM returned an empty response during {operation}.");
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "CRM response was invalid JSON during {Operation}", operation);
            throw new CrmApiBadResponseException(
                (int)response.StatusCode,
                $"The mock CRM returned invalid data during {operation}.",
                exception);
        }
    }

    private CrmApiException CreateResponseException(HttpResponseMessage response, string operation)
    {
        logger.LogWarning(
            "CRM request returned status code {StatusCode} during {Operation}",
            (int)response.StatusCode,
            operation);

        if ((int)response.StatusCode >= 500)
        {
            return new CrmApiUnavailableException(
                $"The mock CRM returned an unexpected error during {operation}.");
        }

        return new CrmApiBadResponseException(
            (int)response.StatusCode,
            $"The mock CRM rejected the {operation} request.");
    }

    private static CustomerSummary Map(MockCustomerListItemResponse response) =>
        new(
            response.CustomerId,
            response.DisplayName,
            response.SegmentCode,
            response.MaskedEmail,
            response.MaskedPhone,
            response.NearestMaturityDate);

    private CustomerDetails Map(MockCustomerDetailsResponse response) =>
        new(
            response.CustomerId,
            response.DisplayName,
            response.SegmentCode,
            response.MaskedEmail,
            response.MaskedPhone,
            response.AssignedRmId,
            response.ProductHoldings.Select(holding => new ProductHoldingDetails(
                holding.HoldingId,
                holding.ProductCode,
                holding.ProductName,
                holding.ProductType,
                holding.StartDate,
                holding.MaturityDate,
                holding.Status)).ToArray(),
            [
                new SourceReference(
                    "Local Mock CRM",
                    $"/api/customers/{response.CustomerId}",
                    response.CustomerId,
                    timeProvider.GetUtcNow())
            ]);

    private static CustomerInteraction Map(MockInteractionResponse response) =>
        new(
            response.InteractionId,
            response.OccurredAt,
            response.Channel,
            response.Subject,
            response.Summary,
            response.Outcome);

    private static CustomerOpportunity Map(MockOpportunityResponse response) =>
        new(
            response.OpportunityId,
            response.Title,
            response.ProductType,
            response.Stage,
            response.EstimatedValue,
            response.CurrencyCode,
            response.ExpectedCloseDate,
            response.NextStep);

    private static CampaignSummary Map(MockCampaignResponse response) =>
        new(
            response.CampaignId,
            response.Name,
            response.Objective,
            response.Status,
            response.StartDate,
            response.EndDate,
            response.ProductCode);
}
