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
    private bool isLoading = true;
    private bool isCreatingRun;
    private bool isSaving;
    private bool isPublishing;
    private bool isDiscarding;
    private bool discardConfirmed;
    private bool publishConfirmed;
    private string? errorMessage;
    private string? setupError;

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
        }
        catch (CrabApiClientException)
        {
            errorMessage = "The drafting measurement service is unavailable. Confirm Crab.Api and PostgreSQL are running.";
        }
        finally
        {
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
        if (run is null || !publishConfirmed)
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

    private DraftMeasurementScenarioResult? RunScenario(string scenarioId) =>
        run?.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenarioId, StringComparison.OrdinalIgnoreCase));

    private static string FormatPercentage(decimal? value) => value is null ? "Pending" : $"{value.Value:0.0}%";

    private string AssistantMeasurementHref(DraftMeasurementBenchmarkScenario scenario) =>
        $"/assistant?measurementRunId={run!.Id}&draftScenario={Uri.EscapeDataString(scenario.ScenarioId)}";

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
