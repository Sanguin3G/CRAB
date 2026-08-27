using Crab.Contracts.Insights;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class RelationshipInsights : IAsyncDisposable
{
    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    private readonly CancellationTokenSource lifetimeCts = new();
    private RelationshipInsightsSummary? summary;
    private bool isLoading;
    private string? errorMessage;
    private DateTimeOffset lastUpdated;

    protected override Task OnInitializedAsync() => LoadAsync();

    private async Task LoadAsync()
    {
        if (isLoading)
        {
            return;
        }

        isLoading = true;
        errorMessage = null;
        try
        {
            summary = await CrabApiClient.GetRelationshipInsightsAsync(lifetimeCts.Token);
            lastUpdated = DateTimeOffset.UtcNow;
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            errorMessage = "Relationship insights could not be loaded. Check the CRM and productivity services, then try again.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private static int MaxCount(IReadOnlyList<RelationshipBreakdown> values) => values.Count == 0 ? 1 : values.Max(item => item.Count);

    public ValueTask DisposeAsync()
    {
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        return ValueTask.CompletedTask;
    }
}
