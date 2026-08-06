using Crab.Contracts.Customers;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Crab.Web.Components.Workspace;

public partial class CustomerPanel : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    private readonly CancellationTokenSource lifetimeCts = new();
    private readonly CustomerSearchModel searchModel = new();
    private static readonly IReadOnlyList<(string Key, string Label)> tabs =
    [
        ("overview", "Overview"),
        ("interactions", "Interactions"),
        ("opportunities", "Opportunities")
    ];

    private CancellationTokenSource? requestCts;
    private IReadOnlyList<CustomerSummary> results = [];
    private CustomerDetails? selectedCustomer;
    private string? selectedCustomerId;
    private string? errorMessage;
    private string selectedTab = "overview";
    private bool hasSearched;
    private bool isSearching;
    private bool isLoadingCustomer;

    private Task SearchAsync(EditContext _) => ExecuteSearchAsync();

    private async Task RetrySearchAsync()
    {
        await ExecuteSearchAsync();
    }

    private async Task ExecuteSearchAsync()
    {
        if (isSearching)
        {
            return;
        }

        CancelCurrentRequest();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        requestCts = request;
        var cancellationToken = request.Token;

        isSearching = true;
        hasSearched = true;
        errorMessage = null;
        selectedCustomer = null;
        selectedCustomerId = null;

        try
        {
            results = await CrabApiClient.SearchCustomersAsync(
                searchModel.Query,
                searchModel.MaturingWithinThirtyDays,
                cancellationToken: cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            if (!lifetimeCts.IsCancellationRequested)
            {
                errorMessage = "The CRM service could not be reached. Check that Crab.Api and Crab.MockCrm are running, then retry.";
                results = [];
            }
        }
        finally
        {
            if (ReferenceEquals(requestCts, request))
            {
                isSearching = false;
                requestCts = null;
            }

            request.Dispose();
        }
    }

    private async Task SelectCustomerAsync(CustomerSummary summary)
    {
        CancelCurrentRequest();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        requestCts = request;
        var cancellationToken = request.Token;

        selectedCustomerId = summary.Id;
        selectedCustomer = null;
        isLoadingCustomer = true;
        errorMessage = null;

        try
        {
            selectedCustomer = await CrabApiClient.GetCustomerAsync(summary.Id, cancellationToken);

            if (selectedCustomer is null)
            {
                errorMessage = "That customer could not be found in the CRM service.";
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            if (!lifetimeCts.IsCancellationRequested)
            {
                errorMessage = "Customer details could not be loaded. Check the CRM service and retry.";
            }
        }
        finally
        {
            if (ReferenceEquals(requestCts, request))
            {
                isLoadingCustomer = false;
                requestCts = null;
            }

            request.Dispose();
        }
    }

    private void SelectTab(string tabKey)
    {
        selectedTab = tabKey;
    }

    private void CancelCurrentRequest()
    {
        requestCts?.Cancel();
        requestCts?.Dispose();
        requestCts = null;
    }

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        CancelCurrentRequest();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }

    private sealed class CustomerSearchModel
    {
        public string Query { get; set; } = string.Empty;

        public bool MaturingWithinThirtyDays { get; set; }
    }
}
