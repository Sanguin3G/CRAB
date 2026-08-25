using Crab.Contracts.AI;
using Crab.Contracts.Evaluation;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class Evaluation
{
    private static readonly IReadOnlyList<string> filters = ["All", "CRM", "RAG", "CRM + RAG", "Context", "Vietnamese", "Artifacts", "Negative", "Failures", "Demo Critical"];

    [Inject]
    private CrabApiClient ApiClient { get; set; } = null!;

    [Inject]
    private ILogger<Evaluation> Logger { get; set; } = null!;

    private EvaluationReport? report;
    private bool isLoading;
    private bool emptyState;
    private string? errorMessage;
    private string selectedFilter = "All";

    private IReadOnlyList<EvaluationCaseResult> FilteredCases => report?.Cases
        .Where(MatchesFilter)
        .ToArray() ?? [];

    protected override async Task OnInitializedAsync() => await LoadAsync();

    private async Task LoadAsync()
    {
        isLoading = true;
        errorMessage = null;
        emptyState = false;

        try
        {
            report = await ApiClient.GetEvaluationReportAsync();
        }
        catch (CrabApiClientException exception) when (exception.StatusCode == StatusCodes.Status404NotFound)
        {
            report = null;
            emptyState = true;
        }
        catch (Exception exception)
        {
            Logger.LogWarning(exception, "Unable to load the evaluation report.");
            report = null;
            errorMessage = "The evaluation report could not be loaded right now.";
        }
        finally
        {
            isLoading = false;
        }
    }

    private void SelectFilter(string filter) => selectedFilter = filter;

    private bool MatchesFilter(EvaluationCaseResult evaluationCase) => selectedFilter switch
    {
        "All" => true,
        "Failures" => !evaluationCase.Passed,
        "Demo Critical" => evaluationCase.DemoCritical,
        _ => string.Equals(evaluationCase.Category, selectedFilter, StringComparison.OrdinalIgnoreCase) ||
             evaluationCase.Tags.Any(tag => string.Equals(tag, selectedFilter, StringComparison.OrdinalIgnoreCase))
    };

    private static string MetricStatus(EvaluationMetric metric) => metric.Total == 0
        ? "No cases"
        : MeetsTarget(metric)
            ? "Pass"
            : "Below target";

    private static string MetricTone(EvaluationMetric metric) => metric.Total == 0
        ? "neutral"
        : MeetsTarget(metric)
            ? "success"
            : "warning";

    private static bool MeetsTarget(EvaluationMetric metric) => metric.Target switch
    {
        "100%" => metric.Percentage >= 100m,
        "Informational" => true,
        _ => metric.Percentage >= 85m
    };

    private static string LatencyValue(long? milliseconds) => milliseconds is null
        ? "Not measured"
        : $"{milliseconds.Value / 1000d:0.0}s";

    private static string ContextSummary(CrmContextSnapshot? context)
    {
        if (context is null)
        {
            return "No current context.";
        }

        var references = new[] { context.Customer, context.Opportunity, context.Campaign }
            .Where(reference => reference is not null)
            .Select(reference => reference!.DisplayName is { Length: > 0 } ? $"{reference.DisplayName} ({reference.Id})" : reference.Id)
            .ToArray();
        return references.Length == 0 ? "No active references." : string.Join(" / ", references);
    }
}
