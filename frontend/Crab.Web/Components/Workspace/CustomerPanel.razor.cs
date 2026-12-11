using Crab.Contracts.Customers;
using Crab.Contracts.Campaigns;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace Crab.Web.Components.Workspace;

public partial class CustomerPanel : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Parameter]
    public EventCallback<CustomerDetails?> OnCustomerChanged { get; set; }

    [Parameter]
    public string? InitialCustomerId { get; set; }

    /// <summary>Runs the "maturing within 30 days" search on first load (Home's "View all").</summary>
    [Parameter]
    public bool ShowMaturingOnLoad { get; set; }

    private readonly CancellationTokenSource lifetimeCts = new();
    private readonly CustomerSearchModel searchModel = new();
    private static readonly IReadOnlyList<(string Key, string Label)> tabs =
    [
        ("overview", "Overview"),
        ("interactions", "Interactions"),
        ("opportunities", "Opportunities"),
        ("campaigns", "Campaigns")
    ];

    private CancellationTokenSource? customerRequestCts;
    private CancellationTokenSource? interactionsRequestCts;
    private CancellationTokenSource? opportunitiesRequestCts;
    private CancellationTokenSource? campaignsRequestCts;
    private IReadOnlyList<CustomerSummary> results = [];
    private IReadOnlyList<CustomerInteraction> interactions = [];
    private IReadOnlyList<CustomerOpportunity> opportunities = [];
    private IReadOnlyList<CampaignSummary> campaigns = [];
    private CustomerDetails? selectedCustomer;
    private string? selectedCustomerId;
    private string? interactionsCustomerId;
    private string? opportunitiesCustomerId;
    private string? campaignsCustomerId;
    private string? errorMessage;
    private string? interactionsError;
    private string? opportunitiesError;
    private string? campaignsError;
    private string selectedTab = "overview";
    private bool hasSearched;
    private bool isSearching;
    private bool isLoadingCustomer;
    private bool isLoadingInteractions;
    private bool isLoadingOpportunities;
    private bool isLoadingCampaigns;
    private string? loadedInitialCustomerId;
    private bool maturingSearchStarted;

    protected override async Task OnParametersSetAsync()
    {
        if (ShowMaturingOnLoad && !maturingSearchStarted && string.IsNullOrWhiteSpace(InitialCustomerId))
        {
            maturingSearchStarted = true;
            searchModel.MaturingWithinThirtyDays = true;
            await ExecuteSearchAsync();
            return;
        }

        var customerId = InitialCustomerId?.Trim();
        if (string.IsNullOrWhiteSpace(customerId) ||
            string.Equals(customerId, loadedInitialCustomerId, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        loadedInitialCustomerId = customerId;
        await LoadCustomerAsync(customerId);
    }

    private Task SearchAsync(EditContext _) => ExecuteSearchAsync();

    private Task RetrySearchAsync() => ExecuteSearchAsync();

    private async Task ExecuteSearchAsync()
    {
        if (isSearching)
        {
            return;
        }

        CancelCustomerRequest();
        CancelRelatedRequests();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        customerRequestCts = request;
        var cancellationToken = request.Token;

        isSearching = true;
        hasSearched = true;
        errorMessage = null;
        await ResetSelectedCustomerAsync();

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
            if (ReferenceEquals(customerRequestCts, request))
            {
                isSearching = false;
                customerRequestCts = null;
            }

            request.Dispose();
        }
    }

    private async Task SelectCustomerAsync(CustomerSummary summary)
    {
        await LoadCustomerAsync(summary.Id);
    }

    private async Task LoadCustomerAsync(string customerId)
    {
        CancelCustomerRequest();
        CancelRelatedRequests();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        customerRequestCts = request;
        var cancellationToken = request.Token;

        selectedCustomerId = customerId;
        selectedCustomer = null;
        selectedTab = "overview";
        interactions = [];
        opportunities = [];
        campaigns = [];
        interactionsCustomerId = null;
        opportunitiesCustomerId = null;
        campaignsCustomerId = null;
        interactionsError = null;
        opportunitiesError = null;
        campaignsError = null;
        isLoadingCustomer = true;
        errorMessage = null;

        try
        {
            selectedCustomer = await CrabApiClient.GetCustomerAsync(customerId, cancellationToken);

            await OnCustomerChanged.InvokeAsync(selectedCustomer);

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
            if (ReferenceEquals(customerRequestCts, request))
            {
                isLoadingCustomer = false;
                customerRequestCts = null;
            }

            request.Dispose();
        }
    }

    private async Task SelectTabAsync(string tabKey)
    {
        if (tabs.All(tab => tab.Key != tabKey))
        {
            return;
        }

        selectedTab = tabKey;
        CancelRelatedRequests();

        if (selectedCustomerId is null)
        {
            return;
        }

        if (tabKey == "interactions" && interactionsCustomerId != selectedCustomerId)
        {
            await LoadInteractionsAsync(selectedCustomerId);
        }
        else if (tabKey == "opportunities" && opportunitiesCustomerId != selectedCustomerId)
        {
            await LoadOpportunitiesAsync(selectedCustomerId);
        }
        else if (tabKey == "campaigns" && campaignsCustomerId != selectedCustomerId)
        {
            await LoadCampaignsAsync(selectedCustomerId);
        }
    }

    private Task RetryInteractionsAsync() =>
        selectedCustomerId is null ? Task.CompletedTask : LoadInteractionsAsync(selectedCustomerId);

    private Task RetryOpportunitiesAsync() =>
        selectedCustomerId is null ? Task.CompletedTask : LoadOpportunitiesAsync(selectedCustomerId);

    private Task RetryCampaignsAsync() =>
        selectedCustomerId is null ? Task.CompletedTask : LoadCampaignsAsync(selectedCustomerId);

    private async Task LoadInteractionsAsync(string customerId)
    {
        CancelInteractionsRequest();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        interactionsRequestCts = request;
        var cancellationToken = request.Token;

        isLoadingInteractions = true;
        interactionsError = null;

        try
        {
            var loadedInteractions = await CrabApiClient.GetInteractionsAsync(customerId, cancellationToken);

            if (loadedInteractions is null)
            {
                interactionsError = "Interaction history could not be found for this customer.";
                interactions = [];
            }
            else
            {
                interactions = loadedInteractions;
                interactionsCustomerId = customerId;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            if (!lifetimeCts.IsCancellationRequested)
            {
                interactionsError = "Interaction history could not be loaded. Check the CRM service and retry.";
                interactions = [];
            }
        }
        finally
        {
            if (ReferenceEquals(interactionsRequestCts, request))
            {
                isLoadingInteractions = false;
                interactionsRequestCts = null;
            }

            request.Dispose();
        }
    }

    private async Task LoadOpportunitiesAsync(string customerId)
    {
        CancelOpportunitiesRequest();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        opportunitiesRequestCts = request;
        var cancellationToken = request.Token;

        isLoadingOpportunities = true;
        opportunitiesError = null;

        try
        {
            var loadedOpportunities = await CrabApiClient.GetOpportunitiesAsync(customerId, cancellationToken);

            if (loadedOpportunities is null)
            {
                opportunitiesError = "Opportunities could not be found for this customer.";
                opportunities = [];
            }
            else
            {
                opportunities = loadedOpportunities;
                opportunitiesCustomerId = customerId;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            if (!lifetimeCts.IsCancellationRequested)
            {
                opportunitiesError = "Opportunities could not be loaded. Check the CRM service and retry.";
                opportunities = [];
            }
        }
        finally
        {
            if (ReferenceEquals(opportunitiesRequestCts, request))
            {
                isLoadingOpportunities = false;
                opportunitiesRequestCts = null;
            }

            request.Dispose();
        }
    }

    private async Task LoadCampaignsAsync(string customerId)
    {
        CancelCampaignsRequest();
        var request = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
        campaignsRequestCts = request;
        var cancellationToken = request.Token;

        isLoadingCampaigns = true;
        campaignsError = null;

        try
        {
            var loadedCampaigns = await CrabApiClient.GetCustomerCampaignsAsync(customerId, cancellationToken);

            if (loadedCampaigns is null)
            {
                campaignsError = "Campaign information could not be found for this customer.";
                campaigns = [];
            }
            else
            {
                campaigns = loadedCampaigns;
                campaignsCustomerId = customerId;
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            if (!lifetimeCts.IsCancellationRequested)
            {
                campaignsError = "Campaign information could not be loaded. Check the CRM service and retry.";
                campaigns = [];
            }
        }
        finally
        {
            if (ReferenceEquals(campaignsRequestCts, request))
            {
                isLoadingCampaigns = false;
                campaignsRequestCts = null;
            }

            request.Dispose();
        }
    }

    private async Task ResetSelectedCustomerAsync()
    {
        selectedCustomer = null;
        selectedCustomerId = null;
        interactions = [];
        opportunities = [];
        campaigns = [];
        interactionsCustomerId = null;
        opportunitiesCustomerId = null;
        campaignsCustomerId = null;
        interactionsError = null;
        opportunitiesError = null;
        campaignsError = null;
        selectedTab = "overview";
        isLoadingCustomer = false;
        isLoadingInteractions = false;
        isLoadingOpportunities = false;
        isLoadingCampaigns = false;
        await OnCustomerChanged.InvokeAsync(null);
    }

    private void CancelCustomerRequest()
    {
        customerRequestCts?.Cancel();
        customerRequestCts?.Dispose();
        customerRequestCts = null;
        isSearching = false;
        isLoadingCustomer = false;
    }

    private void CancelRelatedRequests()
    {
        CancelInteractionsRequest();
        CancelOpportunitiesRequest();
        CancelCampaignsRequest();
        isLoadingInteractions = false;
        isLoadingOpportunities = false;
        isLoadingCampaigns = false;
    }

    private void CancelInteractionsRequest()
    {
        interactionsRequestCts?.Cancel();
        interactionsRequestCts?.Dispose();
        interactionsRequestCts = null;
    }

    private void CancelOpportunitiesRequest()
    {
        opportunitiesRequestCts?.Cancel();
        opportunitiesRequestCts?.Dispose();
        opportunitiesRequestCts = null;
    }

    private void CancelCampaignsRequest()
    {
        campaignsRequestCts?.Cancel();
        campaignsRequestCts?.Dispose();
        campaignsRequestCts = null;
    }

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        CancelCustomerRequest();
        CancelRelatedRequests();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }

    private sealed class CustomerSearchModel
    {
        public string Query { get; set; } = string.Empty;

        public bool MaturingWithinThirtyDays { get; set; }
    }
}
