using System.Globalization;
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

    private string FilterEmptyMessage => selectedFilter == "Failures"
        ? "No failed cases in this evaluation run."
        : "No cases match this filter.";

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

    private static string LatencyObservation(EvaluationLatencySummary latency, bool useP95)
    {
        var values = useP95
            ? new[] { latency.Simple.P95Milliseconds, latency.Complex.P95Milliseconds }
            : new[] { latency.Simple.MedianMilliseconds, latency.Complex.MedianMilliseconds };
        var targets = new[] { TargetMilliseconds(latency.Simple.Target), TargetMilliseconds(latency.Complex.Target) };

        if (values.Any(value => value is null) || targets.Any(target => target is null))
        {
            return "not fully measured";
        }

        var comparisons = values.Zip(targets)
            .Select(pair => pair.First!.Value <= pair.Second!.Value)
            .ToArray();
        if (comparisons.All(withinTarget => withinTarget))
        {
            return "within challenge targets";
        }

        return useP95 && comparisons.All(withinTarget => !withinTarget)
            ? "Both P95 observations exceed the challenge thresholds"
            : "above at least one challenge target";
    }

    private static long? TargetMilliseconds(string target)
    {
        var numeric = new string(target.Where(character => char.IsDigit(character) || character == '.').ToArray());
        return double.TryParse(numeric, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds)
            ? (long)(seconds * 1000)
            : null;
    }

    private static string FormatSeconds(int seconds) => seconds < 60
        ? $"{seconds}s"
        : $"{seconds / 60}m {seconds % 60:D2}s";

    private static string FormatDuration(long? milliseconds, int fallbackSeconds) => milliseconds is null
        ? FormatSeconds(fallbackSeconds)
        : milliseconds.Value < 60_000
            ? $"{milliseconds.Value / 1000d:0.0}s"
            : $"{milliseconds.Value / 60_000}m {(milliseconds.Value % 60_000) / 1000d:00.0}s";

    private static string SyntheticComparison(DraftingProductivitySummary drafting)
    {
        if (drafting.SyntheticReductionPercentage is null || drafting.SyntheticTypingMilliseconds is null)
        {
            return "Not captured";
        }

        var comparison = drafting.SyntheticReductionPercentage.Value;
        return comparison >= 0m
            ? $"{comparison:0.0}% reduction at {drafting.StandardWordsPerMinute} WPM"
            : $"{-comparison:0.0}% slower at {drafting.StandardWordsPerMinute} WPM";
    }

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
