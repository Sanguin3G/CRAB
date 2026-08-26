using System.ComponentModel.DataAnnotations;
using Crab.Contracts.Evaluation;
using Crab.Web.ApiClients;
using Microsoft.AspNetCore.Components;

namespace Crab.Web.Components.Pages;

public partial class DraftingMeasurement
{
    [Inject]
    private CrabApiClient ApiClient { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Parameter, SupplyParameterFromQuery(Name = "run")]
    public Guid? RequestedRunId { get; set; }

    private readonly SetupForm setup = new();
    private readonly ManualEntryForm manualEntry = new();
    private DraftMeasurementBenchmark? benchmark;
    private DraftMeasurementRun? run;
    private IReadOnlyList<DraftMeasurementRunSummary> openRuns = [];
    private IReadOnlyList<DraftMeasurementRunHistoryItem> historyRuns = [];
    private bool isLoading = true;
    private bool isCreatingRun;
    private bool isSaving;
    private bool isTimerActive;
    private bool isPublishing;
    private bool isDiscarding;
    private bool discardConfirmed;
    private Guid? quickDiscardConfirmationRunId;
    private Guid? quickDiscardingRunId;
    private bool publishConfirmed;
    private string? errorMessage;
    private string? setupError;
    private Guid? loadedRequestedRunId;

    private int CompletedScenarioCount => run?.Scenarios.Count(item => item.IsComplete) ?? 0;

    private (DraftMeasurementBenchmarkScenario Scenario, DraftMeasurementCondition Condition)? CurrentScenario
    {
        get
        {
            if (benchmark is null || run is null || run.Status is DraftMeasurementRunStatus.Published or DraftMeasurementRunStatus.Discarded)
            {
                return null;
            }

            foreach (var scenario in benchmark.Scenarios)
            {
                var result = RunScenario(scenario.ScenarioId);
                foreach (var condition in scenario.ConditionOrder)
                {
                    if ((condition == DraftMeasurementCondition.Manual ? result?.Manual : result?.CrabAssisted) is null)
                    {
                        return (scenario, condition);
                    }
                }
            }

            return null;
        }
    }

    protected override async Task OnInitializedAsync()
    {
        try
        {
            benchmark = await ApiClient.GetDraftMeasurementBenchmarkAsync();
            if (RequestedRunId is Guid runId)
            {
                run = await ApiClient.GetDraftMeasurementRunAsync(runId);
            }
            else
            {
                var openRunsTask = ApiClient.GetOpenDraftMeasurementRunsAsync();
                var historyRunsTask = ApiClient.GetDraftMeasurementHistoryAsync();
                await Task.WhenAll(openRunsTask, historyRunsTask);
                openRuns = await openRunsTask;
                historyRuns = await historyRunsTask;
            }
        }
        catch (CrabApiClientException)
        {
            errorMessage = "The drafting measurement service is unavailable. Confirm Crab.Api and PostgreSQL are running.";
        }
        finally
        {
            isLoading = false;
            loadedRequestedRunId = RequestedRunId;
        }
    }

    protected override async Task OnParametersSetAsync()
    {
        if (benchmark is null || loadedRequestedRunId == RequestedRunId)
        {
            return;
        }

        isLoading = true;
        errorMessage = null;
        run = null;
        openRuns = [];
        historyRuns = [];
        isTimerActive = false;
        discardConfirmed = false;
        quickDiscardConfirmationRunId = null;
        publishConfirmed = false;

        try
        {
            if (RequestedRunId is Guid runId)
            {
                run = await ApiClient.GetDraftMeasurementRunAsync(runId);
            }
            else
            {
                var openRunsTask = ApiClient.GetOpenDraftMeasurementRunsAsync();
                var historyRunsTask = ApiClient.GetDraftMeasurementHistoryAsync();
                await Task.WhenAll(openRunsTask, historyRunsTask);
                openRuns = await openRunsTask;
                historyRuns = await historyRunsTask;
            }
        }
        catch (CrabApiClientException)
        {
            errorMessage = "The drafting measurement service is unavailable. Confirm Crab.Api and PostgreSQL are running.";
        }
        finally
        {
            loadedRequestedRunId = RequestedRunId;
            isLoading = false;
        }
    }

    private async Task CreateRunAsync()
    {
        setupError = null;
        if (string.IsNullOrWhiteSpace(setup.ParticipantLabel))
        {
            setupError = "Enter a short participant label before starting the run.";
            return;
        }

        isCreatingRun = true;
        errorMessage = null;
        publishConfirmed = false;
        try
        {
            run = await ApiClient.CreateDraftMeasurementRunAsync(new CreateDraftMeasurementRunRequest(
                setup.ParticipantLabel.Trim(),
                DraftMeasurementParticipantType.InternalEvaluator,
                setup.CaptureMethod));
            Navigation.NavigateTo($"/evaluation/drafting?run={run.Id}", replace: true);
        }
        catch (CrabApiClientException exception)
        {
            setupError = SafeApiMessage(exception, "The measurement run could not be started.");
        }
        finally
        {
            isCreatingRun = false;
        }
    }

    private async Task SaveTimerResultAsync(DraftMeasurementConditionTimingRequest timing) =>
        await SaveConditionAsync(timing);

    private Task SetTimerActiveAsync(bool active)
    {
        isTimerActive = active;
        return Task.CompletedTask;
    }

    private async Task SaveProgressAndExitAsync()
    {
        if (run is null || isTimerActive || isSaving || isDiscarding || isPublishing)
        {
            return;
        }

        isSaving = true;
        errorMessage = null;
        try
        {
            // Conditions are persisted when their finish action completes. Refreshing here makes
            // the save boundary explicit and ensures the resume list reflects the latest server state.
            run = await ApiClient.GetDraftMeasurementRunAsync(run.Id);
            Navigation.NavigateTo("/evaluation/drafting", replace: true);
        }
        catch (CrabApiClientException exception)
        {
            errorMessage = SafeApiMessage(exception, "The saved measurement could not be reloaded. Keep this page open and try again.");
        }
        finally
        {
            isSaving = false;
        }
    }

    private async Task SaveManualEntryAsync()
    {
        if (CurrentScenario is not { } current)
        {
            return;
        }

        await SaveConditionAsync(new DraftMeasurementConditionTimingRequest(
            current.Condition,
            manualEntry.WallClockSeconds * 1000L,
            null,
            0,
            false,
            false,
            [],
            current.Condition == DraftMeasurementCondition.CrabAssisted ? manualEntry.AiGenerationSeconds * 1000L : null));
        manualEntry.Reset();
    }

    private async Task SaveConditionAsync(DraftMeasurementConditionTimingRequest timing)
    {
        if (run is null || CurrentScenario is not { } current)
        {
            return;
        }

        isSaving = true;
        errorMessage = null;
        try
        {
            run = await ApiClient.RecordDraftMeasurementConditionAsync(run.Id, current.Scenario.ScenarioId, run.Version, timing);
        }
        catch (CrabApiClientException exception) when (exception.StatusCode == StatusCodes.Status409Conflict)
        {
            await RefreshAndRetryStaleConditionAsync(current, timing);
        }
        catch (CrabApiClientException exception)
        {
            errorMessage = SafeApiMessage(exception, "The timing could not be saved. Reload the run before trying again if it is open in another tab.");
        }
        finally
        {
            isSaving = false;
        }
    }

    private async Task RefreshAndRetryStaleConditionAsync(
        (DraftMeasurementBenchmarkScenario Scenario, DraftMeasurementCondition Condition) current,
        DraftMeasurementConditionTimingRequest timing)
    {
        if (run is null)
        {
            return;
        }

        try
        {
            var refreshed = await ApiClient.GetDraftMeasurementRunAsync(run.Id);
            var refreshedScenario = refreshed.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, current.Scenario.ScenarioId, StringComparison.OrdinalIgnoreCase));
            var savedTiming = current.Condition == DraftMeasurementCondition.Manual
                ? refreshedScenario?.Manual
                : refreshedScenario?.CrabAssisted;
            run = refreshed;

            if (savedTiming is not null)
            {
                errorMessage = "This timing was already saved from another tab. The run has been refreshed.";
                return;
            }

            run = await ApiClient.RecordDraftMeasurementConditionAsync(run.Id, current.Scenario.ScenarioId, run.Version, timing);
        }
        catch (CrabApiClientException exception)
        {
            errorMessage = SafeApiMessage(exception, "The timing could not be saved after refreshing the measurement run.");
        }
    }

    private async Task PublishAsync()
    {
        if (run is null || !publishConfirmed || run.HasManualPaste || run.HasInterruptions)
        {
            return;
        }

        isPublishing = true;
        errorMessage = null;
        try
        {
            run = await ApiClient.PublishDraftMeasurementRunAsync(run.Id, run.Version);
        }
        catch (CrabApiClientException exception)
        {
            errorMessage = SafeApiMessage(exception, "The measurement could not be published. Verify the run is complete, unflagged, and the latest evaluation report is available.");
        }
        finally
        {
            isPublishing = false;
        }
    }

    private async Task DiscardRunAsync()
    {
        if (run is null || !discardConfirmed)
        {
            return;
        }

        isDiscarding = true;
        errorMessage = null;
        try
        {
            await ApiClient.DiscardDraftMeasurementRunAsync(run.Id, run.Version);
            run = null;
            discardConfirmed = false;
            Navigation.NavigateTo("/evaluation/drafting", replace: true);
        }
        catch (CrabApiClientException exception)
        {
            errorMessage = SafeApiMessage(exception, "The measurement run could not be discarded.");
        }
        finally
        {
            isDiscarding = false;
        }
    }

    private Task RequestQuickDiscardConfirmationAsync(Guid runId)
    {
        if (quickDiscardingRunId is not null || isSaving || isPublishing)
        {
            return Task.CompletedTask;
        }

        quickDiscardConfirmationRunId = runId;
        return Task.CompletedTask;
    }

    private Task CancelQuickDiscardConfirmationAsync()
    {
        quickDiscardConfirmationRunId = null;
        return Task.CompletedTask;
    }

    private async Task DiscardSavedRunAsync(DraftMeasurementRunSummary savedRun)
    {
        if (quickDiscardConfirmationRunId != savedRun.Id || quickDiscardingRunId is not null)
        {
            return;
        }

        quickDiscardingRunId = savedRun.Id;
        errorMessage = null;
        try
        {
            await ApiClient.DiscardDraftMeasurementRunAsync(savedRun.Id, savedRun.Version);
            openRuns = openRuns.Where(item => item.Id != savedRun.Id).ToArray();
            quickDiscardConfirmationRunId = null;
        }
        catch (CrabApiClientException exception)
        {
            errorMessage = SafeApiMessage(exception, "The saved measurement run could not be discarded. Resume it and use the normal discard flow instead.");
        }
        finally
        {
            quickDiscardingRunId = null;
        }
    }

    private DraftMeasurementScenarioResult? RunScenario(string scenarioId) =>
        run?.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenarioId, StringComparison.OrdinalIgnoreCase));

    private static string FormatPercentage(decimal? value) => value is null ? "Pending" : $"{value.Value:0.0}%";

    private static string FormatDuration(long? milliseconds)
    {
        if (milliseconds is not > 0)
        {
            return "Pending";
        }

        var duration = TimeSpan.FromMilliseconds(milliseconds.Value);
        return duration.TotalMinutes >= 1
            ? $"{(int)duration.TotalMinutes}:{duration.Seconds:00}"
            : $"{duration.TotalSeconds:0.0}s";
    }

    private static long? CrabAssistedMilliseconds(DraftMeasurementScenarioResult scenario) =>
        scenario.CrabAssisted is { WallClockMilliseconds: > 0 } crab
            ? crab.WallClockMilliseconds + (crab.AiGenerationMilliseconds ?? 0)
            : null;

    private string AssistantMeasurementHref(DraftMeasurementBenchmarkScenario scenario) =>
        $"/assistant?measurementRunId={run!.Id}&draftScenario={Uri.EscapeDataString(scenario.ScenarioId)}";

    private static string ResumeRunHref(Guid runId) => $"/evaluation/drafting?run={runId}";

    private static string FormatRunDate(DateTimeOffset value) => value.ToLocalTime().ToString("dd MMM yyyy HH:mm");

    private static string RunProgressLabel(DraftMeasurementRunSummary savedRun)
    {
        if (savedRun.Status == DraftMeasurementRunStatus.Complete)
        {
            return savedRun.HasManualPaste || savedRun.HasInterruptions
                ? "Blocked · clean run required"
                : "Ready to publish";
        }

        return $"{savedRun.CompletedScenarioCount}/{savedRun.TotalScenarioCount} scenarios saved";
    }

    private static string RunProgressStatusClass(DraftMeasurementRunSummary savedRun) =>
        savedRun.Status == DraftMeasurementRunStatus.Complete && (savedRun.HasManualPaste || savedRun.HasInterruptions)
            ? "is-blocked"
            : string.Empty;

    private bool PublicationBlocked => run?.HasManualPaste == true || run?.HasInterruptions == true;

    private string PublicationBlockReason
    {
        get
        {
            var reasons = new List<string>();
            if (run?.HasManualPaste == true)
            {
                reasons.Add("paste was detected in a manual condition");
            }

            if (run?.HasInterruptions == true)
            {
                reasons.Add("a browser interruption was detected");
            }

            return reasons.Count == 0 ? "a measurement integrity flag is present" : string.Join(" and ", reasons);
        }
    }

    private string FlaggedScenarioSummary => run is null
        ? string.Empty
        : string.Join(", ", run.Scenarios
            .Where(item => item.Manual?.PasteDetected == true || item.Manual?.Interrupted == true || item.CrabAssisted?.Interrupted == true)
            .Select(item => $"{item.ScenarioId} · {item.Title}"));

    private void ClearSetupError()
    {
        setupError = null;
    }

    private static string SafeApiMessage(CrabApiClientException exception, string fallback) =>
        exception.StatusCode is >= 400 and < 500 && !string.IsNullOrWhiteSpace(exception.Message)
            ? exception.Message
            : fallback;

    private sealed class SetupForm
    {
        public string ParticipantLabel { get; set; } = "Internal evaluator";

        public DraftMeasurementCaptureMethod CaptureMethod { get; set; } = DraftMeasurementCaptureMethod.BuiltInTimer;
    }

    private sealed class ManualEntryForm
    {
        [Range(1, 28800)]
        public int WallClockSeconds { get; set; } = 1;

        [Range(0, 28800)]
        public int AiGenerationSeconds { get; set; }

        public void Reset()
        {
            WallClockSeconds = 1;
            AiGenerationSeconds = 0;
        }
    }
}
