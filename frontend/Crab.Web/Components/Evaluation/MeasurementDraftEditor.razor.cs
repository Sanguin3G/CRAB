using Crab.Contracts.AI;
using Crab.Contracts.Evaluation;
using Crab.Web.Interop;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Components.Evaluation;

public partial class MeasurementDraftEditor : IAsyncDisposable
{
    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Parameter, EditorRequired]
    public DraftMeasurementBenchmarkScenario Scenario { get; set; } = null!;

    [Parameter, EditorRequired]
    public DraftMeasurementCondition Condition { get; set; }

    [Parameter]
    public long? AiGenerationMilliseconds { get; set; }

    [Parameter]
    public ChatArtifact? InitialArtifact { get; set; }

    [Parameter]
    public bool StartImmediately { get; set; }

    [Parameter]
    public EventCallback<bool> OnTimerActivityChanged { get; set; }

    [Parameter]
    public EventCallback<DraftMeasurementConditionTimingRequest> OnCompleted { get; set; }

    private readonly string headingId = $"draft-measurement-{Guid.NewGuid():N}";
    private ElementReference editorElement;
    private DraftMeasurementTimerInterop? timer;
    private bool isRunning;
    private bool isFinishing;
    private bool pasteDetected;
    private string emailTo = string.Empty;
    private string emailSubject = string.Empty;
    private string emailBody = string.Empty;
    private string objective = string.Empty;
    private string opening = string.Empty;
    private string questions = string.Empty;
    private string talkingPoints = string.Empty;
    private string closing = string.Empty;
    private Guid? initializedArtifactId;
    private bool automaticStartPending;

    private string ConditionLabel => Condition == DraftMeasurementCondition.Manual ? "Manual draft" : "CRAB editing";

    private string FinishLabel => Condition == DraftMeasurementCondition.Manual ? "Finish manual draft" : "Mark draft ready";

    protected override void OnParametersSet()
    {
        if (InitialArtifact is null || initializedArtifactId == InitialArtifact.Id)
        {
            return;
        }

        initializedArtifactId = InitialArtifact.Id;
        RestoreInitialArtifact();

        automaticStartPending = StartImmediately;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (automaticStartPending && !isRunning)
        {
            automaticStartPending = false;
            await StartAsync();
        }
    }

    private async Task StartAsync()
    {
        timer ??= new DraftMeasurementTimerInterop(Js);
        await timer.StartAsync(editorElement, Condition);
        isRunning = true;
        pasteDetected = false;
        await OnTimerActivityChanged.InvokeAsync(true);
    }

    private async Task FinishAsync()
    {
        if (!isRunning || timer is null)
        {
            return;
        }

        isFinishing = true;
        try
        {
            var result = await timer.FinishAsync();
            pasteDetected = result.PasteDetected;
            isRunning = false;
            await OnTimerActivityChanged.InvokeAsync(false);
            await OnCompleted.InvokeAsync(new DraftMeasurementConditionTimingRequest(
                Condition,
                result.WallClockMilliseconds,
                result.ActiveEditingMilliseconds,
                result.OffPageMilliseconds,
                result.PasteDetected,
                result.Interrupted,
                result.FieldTimings,
                AiGenerationMilliseconds));
        }
        finally
        {
            isFinishing = false;
        }
    }

    private async Task DiscardAsync()
    {
        if (!isRunning || timer is null || !await timer.ConfirmDiscardAsync())
        {
            return;
        }

        await timer.CancelAsync();
        isRunning = false;
        pasteDetected = false;
        ResetDraftFields();
        await OnTimerActivityChanged.InvokeAsync(false);
    }

    private void ResetDraftFields()
    {
        emailTo = string.Empty;
        emailSubject = string.Empty;
        emailBody = string.Empty;
        objective = string.Empty;
        opening = string.Empty;
        questions = string.Empty;
        talkingPoints = string.Empty;
        closing = string.Empty;

        if (Condition == DraftMeasurementCondition.CrabAssisted && InitialArtifact is not null)
        {
            RestoreInitialArtifact();
        }
    }

    private void RestoreInitialArtifact()
    {
        switch (InitialArtifact)
        {
            case EmailDraftArtifact emailDraft:
                emailTo = emailDraft.To;
                emailSubject = emailDraft.Subject;
                emailBody = emailDraft.Body;
                break;
            case CallScriptArtifact callScript:
                objective = callScript.Objective;
                opening = callScript.Opening;
                questions = string.Join(Environment.NewLine, callScript.KeyQuestions);
                talkingPoints = string.Join(Environment.NewLine, callScript.TalkingPoints);
                closing = callScript.Closing;
                break;
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (timer is not null)
        {
            await timer.DisposeAsync();
        }
    }
}
