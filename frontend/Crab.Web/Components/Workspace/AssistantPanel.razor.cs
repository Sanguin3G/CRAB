using Crab.Contracts.AI;
using Crab.Contracts.Customers;
using Crab.Contracts.Evaluation;
using Crab.Contracts.Reminders;
using Crab.Contracts.Speech;
using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Preferences;
using Crab.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Diagnostics;

namespace Crab.Web.Components.Workspace;

public partial class AssistantPanel : IAsyncDisposable
{
    private static readonly string[] VietnameseLanguageSignals =
    [
        "khách", "khach", "tôi", "toi", "cho tôi", "cho toi", "cơ hội", "co hoi", "chiến dịch", "chien dich",
        "tương tác", "tuong tac", "phù hợp", "phu hop", "soạn", "soan", "gọi", "goi", "bảo hiểm", "bao hiem"
    ];

    private static readonly IReadOnlyList<string> suggestedPrompts =
    [
        "Cho tôi xem Nguyễn Văn An.",
        "Anh ấy đang ở chiến dịch nào?",
        "Có những cơ hội nào đang mở?"
    ];

    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private UserPreferencesService Preferences { get; set; } = null!;

    [Inject]
    private AssistantWorkspaceState ConversationState { get; set; } = null!;

    [Inject]
    private NavigationManager Navigation { get; set; } = null!;

    [Inject]
    private IJSRuntime Js { get; set; } = null!;

    [Parameter]
    public AssistantLayoutMode LayoutMode { get; set; } = AssistantLayoutMode.Docked;

    [Parameter]
    public string? InitialPrompt { get; set; }

    [Parameter]
    public EventCallback<AssistantLayoutMode> OnLayoutModeChanged { get; set; }

    [Parameter]
    public Guid? MeasurementRunId { get; set; }

    [Parameter]
    public string? DraftScenarioId { get; set; }

    private readonly CancellationTokenSource lifetimeCts = new();
    private readonly AssistantComposerState composer = new();
    private string? errorMessage;
    private string? retryMessage;
    private bool preferencesLoaded;
    private Guid? loadedMeasurementRunId;
    private string? loadedDraftScenarioId;
    private DraftMeasurementRun? measurementRun;
    private DraftMeasurementBenchmarkScenario? measurementScenario;
    private ChatArtifact? measurementArtifact;
    private long? measurementGenerationMilliseconds;
    private bool measurementPrepared;
    private bool measurementPreparing;
    private bool measurementGenerating;
    private bool measurementEditorActive;
    private bool measurementPanelCollapsed;
    private bool measurementExitConfirmation;
    private string? measurementError;
    private string? appliedInitialPrompt;
    private IReadOnlyList<ReminderSummary> activeReminders = [];
    private IReadOnlyDictionary<string, string> reminderCustomerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    private bool remindersLoading;
    private Guid? completingReminderId;
    private Guid? pendingRailCompletionId;
    private bool workRailCollapsed;
    private readonly Dictionary<Guid, ElementReference> messageElementReferences = [];
    private AssistantScrollInterop? scrollInterop;
    [Inject]
    private AssistantConversationSessionInterop ConversationSessionInterop { get; set; } = null!;

    [Inject]
    private EphemeralAssistantConversationStore ConversationSessionStore { get; set; } = null!;

    private Guid? copiedMessageId;
    private Guid? copiedArtifactId;
    private DotNetObjectReference<AssistantPanel>? componentReference;
    private string? railNavigationMessage;
    private bool workRailCollapsedByUser;
    private ElementReference messagesElement;
    private bool showJumpToLatest;
    private bool messagesChanged;
    private MicrophoneInterop? microphone;
    private ElementReference inputLevelElement;
    private ElementReference composerInputElement;
    private IReadOnlyList<MicrophoneDevice> microphones = [];
    private string? selectedMicrophone;
    private string speechLanguage = "auto";
    private bool holdToRecord = true;
    private LiveSpeechProvider liveSpeechProvider = LiveSpeechProvider.Browser;
    private BrowserSpeechCapability? browserSpeechCapability;
    private bool microphoneMenuOpen;
    private bool microphonePreviewReady;
    private bool isRecording;
    private bool isTranscribing;
    private Task? microphoneStartTask;
    private string? speechError;
    private readonly BrowserSpeechTranscriptState browserSpeechTranscript = new();
    private bool attachmentMenuOpen;
    private bool attachmentUploading;
    private string? attachmentError;

    private bool UsesBrowserSpeech =>
        liveSpeechProvider == LiveSpeechProvider.Browser && browserSpeechCapability?.Supported == true;

    private bool UsesGeminiLive => liveSpeechProvider == LiveSpeechProvider.GeminiLive;

    private bool UsesStreamingSpeech => UsesBrowserSpeech || UsesGeminiLive;

    private string DisplayedSpeechLanguage =>
        UsesBrowserSpeech && speechLanguage == "auto" ? "vi" : speechLanguage;

    private string SpeechStatusLabel =>
        isTranscribing ? "Transcribing…" :
        isRecording ? (UsesStreamingSpeech ? "Listening…" : "Recording…") :
        microphonePreviewReady ? "Ready" :
        speechError is not null ? "Unavailable" :
        "Permission required";

    private bool IsMeasurementMode => MeasurementRunId is not null && !string.IsNullOrWhiteSpace(DraftScenarioId);

    private WorkspaceCustomerReference? WorkspaceCustomer => ConversationState.WorkspaceCustomer;

    private string? WorkspaceRecordCustomerId =>
        ConversationState.Context?.Customer?.Id ?? WorkspaceCustomer?.Id;

    private string WorkspaceRecordHref => string.IsNullOrWhiteSpace(WorkspaceRecordCustomerId)
        ? "/workspace"
        : $"/workspace?customerId={Uri.EscapeDataString(WorkspaceRecordCustomerId)}";

    private RmLanguage PreferredLanguage => IsVietnamese(CurrentRmLanguageText) ? RmLanguage.Vietnamese : RmLanguage.English;

    private string CurrentRmLanguageText =>
        ConversationState.Messages.LastOrDefault(item => item.IsUser)?.Text ?? composer.Message;

    private string WorkspaceContextSummary
    {
        get
        {
            var context = ConversationState.Context;
            var references = new List<string>();
            if (context?.Customer is not null)
            {
                references.Add(ContextLabel(context.Customer));
            }
            else if (WorkspaceCustomer is not null)
            {
                references.Add($"Workspace selection: {WorkspaceCustomer.FullName} · {WorkspaceCustomer.Id}");
            }

            if (context?.Opportunity is not null)
            {
                references.Add($"OPP · {ContextShortLabel(context.Opportunity)}");
            }

            if (context?.Campaign is not null)
            {
                references.Add($"CMP · {ContextShortLabel(context.Campaign)}");
            }

            return references.Count > 0 ? string.Join("  ·  ", references) : "No active customer";
        }
    }

    private bool HasWorkspaceContext =>
        ConversationState.Context is { Customer: not null }
        or { Opportunity: not null }
        or { Campaign: not null }
        || WorkspaceCustomer is not null;

    protected override void OnInitialized() => ConversationState.Changed += OnWorkspaceStateChanged;

    private IReadOnlyList<AssistantQuickAction> QuickActionPrompts
    {
        get
        {
            var context = ConversationState.Context;
            if (context?.Opportunity is not null)
            {
                return PreferredLanguage == RmLanguage.Vietnamese
                    ?
                    [
                        new("Đánh giá phù hợp", "Đánh giá mức độ phù hợp của cơ hội hiện tại và nêu rõ các thông tin còn thiếu."),
                        new("Hành động tiếp theo", "Đề xuất Hành động tiếp theo có căn cứ cho cơ hội hiện tại."),
                        new("Soạn email", "Soạn email theo dõi có thể chỉnh sửa cho cơ hội hiện tại."),
                        new("Kịch bản gọi", "Chuẩn bị kịch bản gọi có cấu trúc cho cơ hội hiện tại.")
                    ]
                    :
                    [
                        new("Assess suitability", "Assess the suitability of the active opportunity and list any missing facts."),
                        new("Next Best Action", "What is the grounded Next Best Action for this opportunity?"),
                        new("Draft email", "Prepare an editable follow-up email draft for this opportunity."),
                        new("Call script", "Prepare a structured call script for this opportunity.")
                    ];
            }

            if (context?.Customer is not null || WorkspaceCustomer is not null)
            {
                var usesConversationCustomer = context?.Customer is not null;
                var workspaceCustomer = WorkspaceCustomer;
                return PreferredLanguage == RmLanguage.Vietnamese
                    ?
                    [
                        new("Cơ hội", usesConversationCustomer
                            ? "Hiển thị các cơ hội hiện tại của khách hàng này."
                            : $"Hiển thị các cơ hội hiện tại của khách hàng {workspaceCustomer!.FullName} ({workspaceCustomer.Id})."),
                        new("Tương tác", usesConversationCustomer
                            ? "Hiển thị các tương tác gần đây của khách hàng này."
                            : $"Hiển thị các tương tác gần đây của khách hàng {workspaceCustomer!.FullName} ({workspaceCustomer.Id})."),
                        new("Chiến dịch", usesConversationCustomer
                            ? "Hiển thị mức độ tham gia chiến dịch của khách hàng này."
                            : $"Hiển thị mức độ tham gia chiến dịch của khách hàng {workspaceCustomer!.FullName} ({workspaceCustomer.Id})."),
                        new("Bước tiếp theo", usesConversationCustomer
                            ? "Đề xuất Bước tiếp theo có căn cứ cho khách hàng này."
                            : $"Đề xuất Bước tiếp theo có căn cứ cho khách hàng {workspaceCustomer!.FullName} ({workspaceCustomer.Id}).")
                    ]
                    :
                    [
                        new("Opportunities", usesConversationCustomer
                            ? "Show this customer's current opportunities."
                            : $"Show the current opportunities for {workspaceCustomer!.FullName} ({workspaceCustomer.Id})."),
                        new("Interactions", usesConversationCustomer
                            ? "Show this customer's recent interactions."
                            : $"Show the recent interactions for {workspaceCustomer!.FullName} ({workspaceCustomer.Id})."),
                        new("Campaigns", usesConversationCustomer
                            ? "Show this customer's campaign participation."
                            : $"Show the campaign participation for {workspaceCustomer!.FullName} ({workspaceCustomer.Id})."),
                        new("Next Best Action", usesConversationCustomer
                            ? "What is the grounded Next Best Action for this customer?"
                            : $"What is the grounded Next Best Action for {workspaceCustomer!.FullName} ({workspaceCustomer.Id})?")
                    ];
            }

            return [];
        }
    }

    private string MeasurementStatusLabel =>
        !string.IsNullOrWhiteSpace(measurementError) ? "Needs attention" :
        measurementScenario is null || measurementRun is null ? "Loading" :
        measurementPreparing ? "Preparing context" :
        measurementGenerating ? "Generating draft" :
        measurementArtifact is not null ? "Editing" :
        measurementPrepared ? "Context ready" :
        "Ready to prepare";

    private string MeasurementStatusDescription =>
        !string.IsNullOrWhiteSpace(measurementError) ? "This measurement condition needs attention. Return to the runner and open the current prescribed condition." :
        measurementScenario is null || measurementRun is null ? "Loading measurement details..." :
        measurementPreparing ? "Preparing CRM context; this step is outside the timed generation measurement." :
        measurementGenerating ? "Generating the structured draft; user-visible generation time is being measured." :
        measurementArtifact is not null ? "Editing timer is running. Mark the draft ready when it is usable." :
        measurementPrepared ? "Context is ready. Generate the real structured draft to start the timed condition." :
        "Prepare context, then generate the real structured draft.";

    protected override async Task OnParametersSetAsync()
    {
        if (!string.IsNullOrWhiteSpace(InitialPrompt) &&
            !string.Equals(InitialPrompt, appliedInitialPrompt, StringComparison.Ordinal) &&
            !composer.IsBusy)
        {
            composer.Message = InitialPrompt.Trim();
            appliedInitialPrompt = InitialPrompt;
        }

        if (!IsMeasurementMode || (loadedMeasurementRunId == MeasurementRunId && string.Equals(loadedDraftScenarioId, DraftScenarioId, StringComparison.Ordinal)))
        {
            return;
        }

        loadedMeasurementRunId = MeasurementRunId;
        loadedDraftScenarioId = DraftScenarioId;
        measurementArtifact = null;
        measurementGenerationMilliseconds = null;
        measurementPrepared = false;
        measurementError = null;
        try
        {
            var benchmark = await CrabApiClient.GetDraftMeasurementBenchmarkAsync(lifetimeCts.Token);
            measurementRun = await CrabApiClient.GetDraftMeasurementRunAsync(MeasurementRunId!.Value, lifetimeCts.Token);
            measurementScenario = benchmark.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, DraftScenarioId, StringComparison.OrdinalIgnoreCase));
            var scenarioResult = measurementRun.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, DraftScenarioId, StringComparison.OrdinalIgnoreCase));
            if (measurementScenario is null)
            {
                measurementError = $"The requested drafting condition '{DraftScenarioId}' is not part of the active benchmark. Return to the measurement runner and open its current condition.";
            }
            else if (scenarioResult?.CrabAssisted is not null)
            {
                measurementError = $"The CRAB-assisted condition for {measurementScenario.ScenarioId} is already saved. Return to the measurement runner and continue its prescribed order.";
            }
        }
        catch (CrabApiClientException)
        {
            measurementError = "The drafting measurement run could not be loaded.";
        }
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            scrollInterop = new AssistantScrollInterop(Js);
            microphone = new MicrophoneInterop(Js);
            componentReference = DotNetObjectReference.Create(this);
            await microphone.InitializeAsync(inputLevelElement, componentReference);
            var nearBottom = await scrollInterop.InitializeConversationScrollAsync(componentReference, messagesElement);
            showJumpToLatest = !nearBottom;

            if (LayoutMode == AssistantLayoutMode.Focus)
            {
                workRailCollapsed = await scrollInterop.InitializeWorkRailPresentationAsync(componentReference);
            }

            await Preferences.EnsureLoadedAsync();
            holdToRecord = Preferences.Current.HoldToRecord;
            speechLanguage = SpeechInputCatalog.NormalizeLanguage(Preferences.Current.SpeechLanguage);
            selectedMicrophone = Preferences.Current.SelectedMicrophone;
            liveSpeechProvider = Preferences.Current.LiveSpeechProvider;
            try
            {
                browserSpeechCapability = await microphone.GetBrowserSpeechCapabilityAsync();
            }
            catch (JSException)
            {
                browserSpeechCapability = new BrowserSpeechCapability(false, false);
            }
            if (liveSpeechProvider == LiveSpeechProvider.Browser && browserSpeechCapability.Supported == false)
            {
                liveSpeechProvider = LiveSpeechProvider.LocalWhisper;
                if (!microphonePreviewReady)
                {
                    speechError = "Browser speech recognition is not supported here. Local Whisper is selected.";
                }
            }
            ConversationState.Initialize(Preferences.Current);
            await RestoreConversationAsync();
            preferencesLoaded = true;
            await RefreshActiveRemindersAsync();
            await InvokeAsync(StateHasChanged);
        }

        if (microphoneMenuOpen)
        {
            await microphone!.SetLevelElementAsync(inputLevelElement);
        }

        if (messagesChanged)
        {
            messagesChanged = false;
            if (!showJumpToLatest)
            {
                try
                {
                    await scrollInterop!.ScrollToLatestAsync(messagesElement);
                }
                catch (JSDisconnectedException)
                {
                }
            }
        }
    }

    private async Task ToggleMicrophoneMenuAsync()
    {
        microphoneMenuOpen = !microphoneMenuOpen;
        if (microphoneMenuOpen && microphone is not null)
        {
            speechError = null;
            try
            {
                await microphone.StartPreviewAsync(selectedMicrophone, componentReference);
                microphones = await microphone.ListDevicesAsync();
                if (microphones.Count == 0)
                {
                    throw new JSException("microphone-error:NotFoundError");
                }
                microphonePreviewReady = true;
            }
            catch (JSException exception)
            {
                microphonePreviewReady = false;
                speechError = GetSpeechErrorMessage(exception);
                try { await microphone.StopPreviewAsync(); }
                catch (JSException) { }
            }
            catch
            {
                microphonePreviewReady = false;
                speechError = "The microphone is unavailable. Try another device.";
                try { await microphone.StopPreviewAsync(); }
                catch (JSException) { }
            }
        }
        else if (!microphoneMenuOpen && microphone is not null)
        {
            microphonePreviewReady = false;
            try { await microphone.StopPreviewAsync(); }
            catch (JSException) { }
        }
    }

    private async Task HandleMicrophoneSelectionChangedAsync(ChangeEventArgs eventArgs)
    {
        selectedMicrophone = eventArgs.Value?.ToString();
        await Preferences.SetSelectedMicrophoneAsync(selectedMicrophone);
        if (!microphoneMenuOpen || microphone is null || isRecording || isTranscribing)
        {
            return;
        }

        speechError = null;
        try
        {
            await microphone.StartPreviewAsync(selectedMicrophone, componentReference);
            microphones = await microphone.ListDevicesAsync();
            microphonePreviewReady = true;
        }
        catch (JSException exception)
        {
            microphonePreviewReady = false;
            speechError = GetSpeechErrorMessage(exception);
            try { await microphone.StopPreviewAsync(); }
            catch (JSException) { }
        }
        catch
        {
            microphonePreviewReady = false;
            speechError = "The microphone is unavailable. Try another device.";
            try { await microphone.StopPreviewAsync(); }
            catch (JSException) { }
        }
    }

    private async Task HandleSpeechLanguageChangedAsync(ChangeEventArgs eventArgs)
    {
        speechLanguage = SpeechInputCatalog.NormalizeLanguage(eventArgs.Value?.ToString());
        await Preferences.SetSpeechLanguageAsync(speechLanguage);
    }

    private async Task HandleMicrophoneMenuKeyDownAsync(KeyboardEventArgs eventArgs)
    {
        if (string.Equals(eventArgs.Key, "Escape", StringComparison.Ordinal))
        {
            await ToggleMicrophoneMenuAsync();
        }
    }

    private async Task HandleComposerShellKeyDownAsync(KeyboardEventArgs eventArgs)
    {
        if (microphoneMenuOpen && string.Equals(eventArgs.Key, "Escape", StringComparison.Ordinal))
        {
            await ToggleMicrophoneMenuAsync();
        }
    }

    private async Task HandleHoldToRecordChangedAsync(ChangeEventArgs eventArgs)
    {
        holdToRecord = eventArgs.Value is bool value
            ? value
            : bool.TryParse(eventArgs.Value?.ToString(), out var parsed) && parsed;
        await Preferences.SetHoldToRecordAsync(holdToRecord);
    }

    private async Task StartRecordingAsync()
    {
        if (composer.IsBusy || isRecording || isTranscribing || microphone is null) return;
        speechError = null;
        browserSpeechTranscript.Reset();
        isRecording = true;
        var startTask = StartMicrophoneCoreAsync();
        microphoneStartTask = startTask;
        var startSucceeded = false;
        try
        {
            await startTask;
            startSucceeded = true;
        }
        catch (JSException exception) { speechError = GetSpeechErrorMessage(exception); }
        catch { speechError = "Speech input could not start. Try another device or switch provider in Settings."; }
        finally
        {
            if (ReferenceEquals(microphoneStartTask, startTask))
            {
                microphoneStartTask = null;
            }

            if (!startSucceeded)
            {
                isRecording = false;
            }
        }
    }

    private async Task StartMicrophoneCoreAsync()
    {
        if (UsesBrowserSpeech)
        {
            await microphone!.StartBrowserSpeechAsync(
                SpeechInputCatalog.BrowserLanguage(speechLanguage),
                componentReference,
                selectedMicrophone,
                composerInputElement);
        }
        else if (UsesGeminiLive)
        {
            var token = await CrabApiClient.CreateGeminiLiveTokenAsync(speechLanguage, lifetimeCts.Token);
            await microphone!.StartGeminiLiveAsync(
                token.Token,
                speechLanguage,
                componentReference,
                selectedMicrophone,
                composerInputElement);
        }
        else
        {
            await microphone!.StartAsync(selectedMicrophone, componentReference);
        }

        try
        {
            microphones = await microphone.ListDevicesAsync();
        }
        catch
        {
            // Recording is already active; device enumeration is only a
            // convenience refresh and must not orphan the recording state.
        }
    }

    private async Task StopRecordingAsync()
    {
        if (!isRecording || microphone is null) return;
        if (microphoneStartTask is not null)
        {
            try
            {
                await microphoneStartTask;
            }
            catch
            {
                return;
            }
        }

        if (!isRecording) return;
        isRecording = false;
        isTranscribing = !UsesStreamingSpeech;
        try
        {
            if (UsesBrowserSpeech)
            {
                var text = await microphone.StopBrowserSpeechAsync();
                composer.AppendText(browserSpeechTranscript.Commit(text));
            }
            else if (UsesGeminiLive)
            {
                var text = await microphone.StopGeminiLiveAsync();
                composer.AppendText(browserSpeechTranscript.Commit(text));
            }
            else
            {
                await using var audio = await microphone.StopAsync();
                await using var stream = await audio.OpenReadStreamAsync(6_000_000, lifetimeCts.Token);
                var result = await CrabApiClient.TranscribeAsync(stream, speechLanguage, lifetimeCts.Token);
                composer.AppendText(result.Text);
            }
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested) { }
        catch (CrabApiClientException exception) when (exception.StatusCode == 503)
        {
            speechError = UsesGeminiLive
                ? "Gemini Live is unavailable. Try again or choose another speech provider in Settings."
                : "Local speech recognition is not ready. Install the Whisper model first.";
        }
        catch (JSException exception) { speechError = GetSpeechErrorMessage(exception); }
        catch { speechError = "Speech input failed. You can try recording again or switch provider in Settings."; }
        finally
        {
            isTranscribing = false;
            await ResumeMicrophonePreviewAsync();
        }
    }

    private async Task CancelRecordingAsync()
    {
        if (microphone is not null)
        {
            if (UsesBrowserSpeech)
            {
                await microphone.CancelBrowserSpeechAsync();
            }
            else if (UsesGeminiLive)
            {
                await microphone.CancelGeminiLiveAsync();
            }
            else
            {
                await microphone.CancelAsync();
            }
        }

        isRecording = false;
        browserSpeechTranscript.Abort();
        await ResumeMicrophonePreviewAsync();
    }

    private async Task ResumeMicrophonePreviewAsync()
    {
        if (!microphoneMenuOpen || microphone is null || isTranscribing)
        {
            return;
        }

        try
        {
            await microphone.StartPreviewAsync(selectedMicrophone, componentReference);
            microphonePreviewReady = true;
        }
        catch (JSException exception)
        {
            microphonePreviewReady = false;
            speechError ??= GetSpeechErrorMessage(exception);
        }
        catch
        {
            microphonePreviewReady = false;
            speechError ??= "The microphone is unavailable. Try another device.";
        }
    }

    private Task HandleMicPointerDownAsync() => holdToRecord ? StartRecordingAsync() : Task.CompletedTask;
    private Task HandleMicPointerUpAsync() => holdToRecord ? StopRecordingAsync() : Task.CompletedTask;
    private Task HandleMicPointerCancelAsync() => holdToRecord ? CancelRecordingAsync() : Task.CompletedTask;
    private Task HandleMicClickAsync() => holdToRecord ? Task.CompletedTask : (isRecording ? StopRecordingAsync() : StartRecordingAsync());

    [JSInvokable]
    public Task OnMicrophoneLimitReached() => StopRecordingAsync();

    [JSInvokable]
    public async Task OnBrowserSpeechEnded(string text, string? error)
    {
        if (!isRecording)
        {
            return;
        }

        var committedText = browserSpeechTranscript.Commit(text);
        if (!string.IsNullOrWhiteSpace(committedText))
        {
            composer.AppendText(committedText);
        }

        isRecording = false;
        if (!string.IsNullOrWhiteSpace(error))
        {
            speechError = GetBrowserSpeechErrorMessage(error);
        }

        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task OnGeminiLiveEnded(string text, string? error)
    {
        if (!isRecording)
        {
            return;
        }

        var committedText = browserSpeechTranscript.Commit(text);
        if (!string.IsNullOrWhiteSpace(committedText))
        {
            composer.AppendText(committedText);
        }

        isRecording = false;
        if (!string.IsNullOrWhiteSpace(error))
        {
            speechError = "Gemini Live connection was interrupted. Try again or choose another speech provider in Settings.";
        }

        await ResumeMicrophonePreviewAsync();
        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task OnMicrophoneDevicesChanged()
    {
        if (microphone is null) return;
        microphones = await microphone.ListDevicesAsync();
        if (!string.IsNullOrWhiteSpace(selectedMicrophone) && microphones.All(device => device.DeviceId != selectedMicrophone))
        {
            selectedMicrophone = null;
            await Preferences.SetSelectedMicrophoneAsync(null);
            speechError = "Selected microphone is unavailable. The default microphone will be used.";
        }

        if (microphoneMenuOpen && !isRecording && !isTranscribing)
        {
            await ResumeMicrophonePreviewAsync();
        }

        await InvokeAsync(StateHasChanged);
    }

    [JSInvokable]
    public async Task OnMicrophoneFallbackToDefault()
    {
        selectedMicrophone = null;
        await Preferences.SetSelectedMicrophoneAsync(null);
        speechError = "Selected microphone is unavailable. Recording with the default microphone.";
        microphonePreviewReady = false;
        await InvokeAsync(StateHasChanged);
    }

    private static string GetSpeechErrorMessage(JSException exception)
    {
        var message = exception.Message;
        if (message.Contains("browser-speech-error:", StringComparison.Ordinal))
        {
            return GetBrowserSpeechErrorMessage(message[(message.IndexOf(':') + 1)..]);
        }

        if (message.Contains("NotAllowedError", StringComparison.Ordinal)) return "Microphone permission was denied.";
        if (message.Contains("NotFoundError", StringComparison.Ordinal)) return "No microphone was detected.";
        if (message.Contains("NotReadableError", StringComparison.Ordinal)) return "The microphone is busy or unavailable.";
        if (message.Contains("OverconstrainedError", StringComparison.Ordinal)) return "The selected microphone is unavailable. Choose another device.";
        return "The microphone is unavailable. Try another device.";
    }

    private static string GetBrowserSpeechErrorMessage(string error) => error switch
    {
        "not-allowed" => "Microphone permission was denied.",
        "audio-capture" => "The microphone is unavailable.",
        "no-speech" => "No speech was detected. Try again.",
        "network" => "The browser speech service is unavailable. Switch to Local Whisper in Settings.",
        "service-not-allowed" => "The browser speech service is unavailable. Switch to Local Whisper in Settings.",
        "language-not-supported" => "The selected speech language is not supported by this browser.",
        "unsupported" => "Browser speech recognition is not supported here. Use Local Whisper.",
        "browser-device-selection-unsupported" => "Browser recognition follows the system microphone in this browser. Select Default or use Local Whisper.",
        "aborted" => string.Empty,
        _ => "Speech recognition failed. Try again or switch to Local Whisper in Settings."
    };

    private async Task SubmitAsync()
    {
        if (IsMeasurementMode)
        {
            return;
        }

        if (!composer.TryBeginSend(out var message))
        {
            return;
        }

        await Preferences.EnsureLoadedAsync();
        if (!preferencesLoaded)
        {
            ConversationState.Initialize(Preferences.Current);
            preferencesLoaded = true;
        }

        await SendMessageAsync(message, addUserMessage: true);
    }

    private async Task RetryAsync()
    {
        if (IsMeasurementMode)
        {
            return;
        }

        if (!composer.TryBeginRetry(retryMessage, out var message))
        {
            return;
        }

        await SendMessageAsync(message, addUserMessage: false);
    }

    private async Task SendMessageAsync(string message, bool addUserMessage)
    {
        errorMessage = null;
        if (addUserMessage)
        {
            ConversationState.AddUserMessage(message);
        }

        await InvokeAsync(StateHasChanged);

        try
        {
            var response = await CrabApiClient.SendChatAsync(
                new ChatRequest
                {
                    ConversationId = ConversationState.ConversationId,
                    Message = message,
                    ModelProfile = ConversationState.ConversationProfile,
                    Reasoning = ConversationState.ConversationReasoning,
                    AttachmentIds = ConversationState.ActiveAttachments.Select(item => item.AttachmentId).ToArray()
                },
                lifetimeCts.Token);

            ConversationState.SetConversationId(response.ConversationId);
            ConversationState.AddAgentMessage(response);
            retryMessage = null;
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (JSDisconnectedException)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            if (exception.Message.Contains("temporary attachments are unavailable", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var attachment in ConversationState.ActiveAttachments.ToArray()) ConversationState.RemoveActiveAttachment(attachment.AttachmentId);
            }
            retryMessage = message;
            errorMessage = exception is CrabApiClientException ? exception.Message : "The assistant could not complete that request. Your current CRM context has been preserved. Check that Crab.Api and Gemini are available, then retry.";
        }
        finally
        {
            composer.CompleteSend();
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task RestoreConversationAsync()
    {
        if (ConversationState.Messages.Count > 0)
        {
            return;
        }

        var conversationId = await ConversationSessionInterop.LoadAsync();
        if (conversationId is not Guid id || !ConversationSessionStore.TryGet(id, out var snapshot) || snapshot is null)
        {
            if (conversationId is not null)
            {
                await ConversationSessionInterop.ClearAsync();
            }

            return;
        }

        bool sessionStillExists;
        try
        {
            sessionStillExists = await CrabApiClient.HasConversationSessionAsync(id, lifetimeCts.Token);
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            // A stale or unreachable API session must not leave the UI attached to
            // an empty/new agent session. Treat it as expired and start cleanly.
            sessionStillExists = false;
        }

        if (!sessionStillExists)
        {
            ConversationSessionStore.Remove(id);
            await ConversationSessionInterop.ClearAsync();
            return;
        }

        ConversationState.RestoreSnapshot(snapshot);
    }

    private async Task PrepareMeasurementContextAsync()
    {
        if (measurementScenario is null || composer.IsBusy)
        {
            return;
        }

        measurementPreparing = true;
        measurementError = null;
        try
        {
            await SendMessageAsync(measurementScenario.CrabPreparationPrompt, addUserMessage: true);
            measurementPrepared = string.IsNullOrWhiteSpace(errorMessage);
        }
        finally
        {
            measurementPreparing = false;
        }
    }

    private async Task GenerateMeasurementDraftAsync()
    {
        if (measurementScenario is null || composer.IsBusy || !measurementPrepared)
        {
            return;
        }

        measurementGenerating = true;
        measurementError = null;
        var stopwatch = Stopwatch.StartNew();
        try
        {
            await SendMessageAsync(measurementScenario.CrabDraftPrompt, addUserMessage: true);
            stopwatch.Stop();
            var latestArtifact = ConversationState.Messages.LastOrDefault(item => !item.IsUser)?.Artifacts
                .FirstOrDefault(item => MatchesScenarioArtifact(item, measurementScenario.ArtifactType));
            if (latestArtifact is null || !string.IsNullOrWhiteSpace(errorMessage))
            {
                measurementError = "CRAB did not return the expected structured artifact, so no editing measurement was started.";
                return;
            }

            measurementArtifact = latestArtifact;
            measurementGenerationMilliseconds = stopwatch.ElapsedMilliseconds;
        }
        finally
        {
            measurementGenerating = false;
        }
    }

    private async Task SaveMeasurementArtifactAsync(DraftMeasurementConditionTimingRequest timing)
    {
        if (measurementRun is null || measurementScenario is null)
        {
            return;
        }

        try
        {
            measurementRun = await CrabApiClient.RecordDraftMeasurementConditionAsync(
                measurementRun.Id,
                measurementScenario.ScenarioId,
                measurementRun.Version,
                timing,
                lifetimeCts.Token);
            Navigation.NavigateTo($"/evaluation/drafting?run={measurementRun.Id}");
        }
        catch (CrabApiClientException)
        {
            measurementError = "The CRAB-assisted timing could not be saved. Return to the measurement runner and reload the run.";
        }
    }

    private Task SetMeasurementEditorActiveAsync(bool active)
    {
        measurementEditorActive = active;
        return Task.CompletedTask;
    }

    private Task ToggleMeasurementPanelAsync()
    {
        measurementPanelCollapsed = !measurementPanelCollapsed;
        return Task.CompletedTask;
    }

    private Task RequestExitMeasurementAsync()
    {
        if (measurementEditorActive || measurementGenerating)
        {
            measurementExitConfirmation = true;
            return Task.CompletedTask;
        }

        return ExitMeasurementAsync();
    }

    private Task CancelExitMeasurementAsync()
    {
        measurementExitConfirmation = false;
        return Task.CompletedTask;
    }

    private Task ExitMeasurementAsync()
    {
        Navigation.NavigateTo(measurementRun is null ? "/evaluation/drafting" : $"/evaluation/drafting?run={measurementRun.Id}");
        return Task.CompletedTask;
    }

    private Task UsePromptAsync(string prompt)
    {
        composer.Message = prompt;
        return InvokeAsync(StateHasChanged);
    }

    private async void OnWorkspaceStateChanged()
    {
        try
        {
            var snapshot = ConversationState.CaptureSnapshot();
            ConversationSessionStore.Save(snapshot);
            if (snapshot.ConversationId is Guid conversationId)
            {
                await ConversationSessionInterop.SaveAsync(conversationId);
            }

            messagesChanged = true;
            await InvokeAsync(async () =>
            {
                await RefreshActiveRemindersAsync();
                StateHasChanged();
            });
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task RefreshActiveRemindersAsync()
    {
        if (lifetimeCts.IsCancellationRequested)
        {
            return;
        }

        remindersLoading = true;
        try
        {
            activeReminders = await CrabApiClient.GetActiveRemindersAsync(lifetimeCts.Token);
            reminderCustomerNames = await LoadReminderCustomerNamesAsync(activeReminders, lifetimeCts.Token);
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            activeReminders = [];
            reminderCustomerNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
        finally
        {
            remindersLoading = false;
        }
    }

    private async Task<IReadOnlyDictionary<string, string>> LoadReminderCustomerNamesAsync(
        IReadOnlyList<ReminderSummary> reminders,
        CancellationToken cancellationToken)
    {
        var ids = reminders
            .Select(item => item.CustomerId)
            .Where(item => !string.IsNullOrWhiteSpace(item))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .ToArray();

        var customers = await Task.WhenAll(ids.Select(async id =>
        {
            try
            {
                var customer = await CrabApiClient.GetCustomerAsync(id, cancellationToken);
                return (id, name: customer?.FullName);
            }
            catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
            {
                return (id, name: (string?)null);
            }
        }));

        return customers
            .Where(item => !string.IsNullOrWhiteSpace(item.name))
            .ToDictionary(item => item.id, item => item.name!, StringComparer.OrdinalIgnoreCase);
    }

    private Task OpenReminderFromRailAsync(ReminderSummary reminder)
    {
        Navigation.NavigateTo($"/today?reminderId={reminder.Id:D}");
        return Task.CompletedTask;
    }

    private Task RequestCompleteReminderFromRailAsync(Guid reminderId)
    {
        if (completingReminderId is null)
        {
            pendingRailCompletionId = reminderId;
        }

        return Task.CompletedTask;
    }

    private Task CancelCompleteReminderFromRailAsync()
    {
        pendingRailCompletionId = null;
        return Task.CompletedTask;
    }

    private async Task CompleteReminderFromRailAsync(Guid reminderId)
    {
        if (completingReminderId is not null || pendingRailCompletionId != reminderId)
        {
            return;
        }

        completingReminderId = reminderId;
        try
        {
            var completed = await CrabApiClient.CompleteReminderAsync(reminderId, lifetimeCts.Token);
            if (completed is not null)
            {
                activeReminders = activeReminders.Where(item => item.Id != reminderId).ToArray();
            }
        }
        catch (OperationCanceledException) when (lifetimeCts.IsCancellationRequested)
        {
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
        }
        finally
        {
            completingReminderId = null;
            pendingRailCompletionId = null;
        }
    }

    private Task OnWorkRailCollapsedChanged(bool collapsed)
    {
        workRailCollapsed = collapsed;
        workRailCollapsedByUser = collapsed;
        return Task.CompletedTask;
    }

    private Task OpenWorkRailAsync()
    {
        workRailCollapsed = false;
        workRailCollapsedByUser = false;
        return Task.CompletedTask;
    }

    [JSInvokable]
    public async Task OnWorkRailViewportChanged(bool useDrawer)
    {
        await InvokeAsync(() =>
        {
            workRailCollapsed = useDrawer || workRailCollapsedByUser;
            StateHasChanged();
        });
    }

    [JSInvokable]
    public async Task OnConversationScrollPositionChanged(bool nearBottom)
    {
        await InvokeAsync(() =>
        {
            showJumpToLatest = !nearBottom;
            StateHasChanged();
        });
    }

    private void UpdateMessage(ChangeEventArgs eventArgs) =>
        composer.Message = eventArgs.Value?.ToString() ?? string.Empty;

    private async Task HandleComposerKeyDownAsync(KeyboardEventArgs eventArgs)
    {
        if (eventArgs.Key == "Enter" && (eventArgs.CtrlKey || eventArgs.MetaKey) && !eventArgs.IsComposing)
        {
            await SubmitAsync();
        }
    }

    private async Task OpenArtifactAsync(Guid artifactId)
    {
        railNavigationMessage = null;
        try
        {
            scrollInterop ??= new AssistantScrollInterop(Js);
            if (await scrollInterop.ScrollToIdAsync($"assistant-artifact-{artifactId:D}"))
            {
                return;
            }
        }
        catch (JSDisconnectedException)
        {
            return;
        }

        await ScrollToMessageAsync(ConversationState.Messages.LastOrDefault(message =>
            !message.IsUser && message.Artifacts.Any(artifact => artifact.Id == artifactId))?.Id);
    }

    private async Task CopyMessageAsync(AssistantMessage message)
    {
        try
        {
            scrollInterop ??= new AssistantScrollInterop(Js);
            if (await scrollInterop.CopyTextAsync(message.Text))
            {
                copiedMessageId = message.Id;
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task CopyArtifactAsync(ArtifactCopyRequest request)
    {
        try
        {
            scrollInterop ??= new AssistantScrollInterop(Js);
            if (await scrollInterop.CopyTextAsync(request.Text))
            {
                copiedArtifactId = request.ArtifactId;
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private Task OpenEvidenceAsync(Guid messageId) =>
        ScrollToMessageAsync(ConversationState.Messages.LastOrDefault(message =>
            !message.IsUser && message.Id == messageId)?.Id);

    private async Task ScrollToMessageAsync(Guid? messageId)
    {
        railNavigationMessage = null;
        if (messageId is not Guid id || !messageElementReferences.TryGetValue(id, out var element))
        {
            railNavigationMessage = "This item is no longer in the current conversation.";
            return;
        }

        try
        {
            scrollInterop ??= new AssistantScrollInterop(Js);
            await scrollInterop.ScrollIntoViewAsync(element);
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task JumpToLatestAsync()
    {
        try
        {
            scrollInterop ??= new AssistantScrollInterop(Js);
            await scrollInterop.ScrollToLatestAsync(messagesElement);
            showJumpToLatest = false;
        }
        catch (JSDisconnectedException)
        {
        }
    }

    private async Task ResetConversationAsync()
    {
        if (composer.IsBusy)
        {
            return;
        }

        var previousConversationId = ConversationState.ConversationId;
        if (previousConversationId is Guid conversationId)
        {
            try { await CrabApiClient.DeleteConversationSessionAsync(conversationId, lifetimeCts.Token); }
            catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException) { }
        }
        ConversationState.StartNewConversation(Preferences.Current);
        ConversationSessionStore.Remove(previousConversationId);
        await ConversationSessionInterop.ClearAsync();
        composer.Message = string.Empty;
        errorMessage = null;
        retryMessage = null;
        await InvokeAsync(StateHasChanged);
    }

    private Task ToggleAttachmentMenuAsync()
    {
        attachmentMenuOpen = !attachmentMenuOpen;
        attachmentError = null;
        return Task.CompletedTask;
    }

    private Task UploadDocumentAsync(InputFileChangeEventArgs args) => UploadAttachmentAsync(args.File);

    private Task UploadAudioAsync(InputFileChangeEventArgs args) => UploadAttachmentAsync(args.File);

    private async Task UploadAttachmentAsync(IBrowserFile file)
    {
        if (attachmentUploading || IsMeasurementMode) return;
        attachmentUploading = true;
        attachmentError = null;
        attachmentMenuOpen = false;
        try
        {
            await Preferences.EnsureLoadedAsync();
            await using var input = file.OpenReadStream(5 * 1024 * 1024, lifetimeCts.Token);
            var response = await CrabApiClient.UploadAttachmentAsync(
                input,
                file.Name,
                file.ContentType,
                ConversationState.ConversationId,
                Preferences.Current.UploadedAudioTranscriptionProvider,
                lifetimeCts.Token);
            ConversationState.SetConversationId(response.ConversationId);
            ConversationState.AddActiveAttachment(response.Attachment);
        }
        catch (Exception exception) when (exception is CrabApiClientException or IOException)
        {
            attachmentError = exception.Message;
        }
        finally
        {
            attachmentUploading = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    private async Task RemoveAttachmentAsync(ConversationAttachmentReference attachment)
    {
        var wasUsed = ConversationState.Messages.Any(message => message.Attachments?.Any(item => item.AttachmentId == attachment.AttachmentId) == true);
        ConversationState.RemoveActiveAttachment(attachment.AttachmentId);
        if (!wasUsed && ConversationState.ConversationId is Guid conversationId)
        {
            try { await CrabApiClient.DeleteAttachmentAsync(conversationId, attachment.AttachmentId, lifetimeCts.Token); }
            catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException) { }
        }
    }

    private static string ProfileLabel(CrabModelProfile profile) => CrabModelProfileCatalog.Label(profile);

    private static string ProfileName(CrabModelProfile profile) => CrabModelProfileCatalog.ProfileName(profile);

    private static string ProviderModelLabel(CrabModelProfile profile) => CrabModelProfileCatalog.ProviderModelLabel(profile);

    private static string ReasoningLabel(ReasoningPreference preference) =>
        preference == ReasoningPreference.Automatic ? "Automatic" : preference.ToString();

    private static string SourceSummary(ChatKnowledgeSource source)
    {
        var category = source.Category?.ToLowerInvariant() switch
        {
            "insurance" => "Insurance product",
            "insurance-guidance" => "Suitability guidance",
            "term-deposit" => "Term deposit product",
            _ => "Knowledge guidance"
        };

        return string.IsNullOrWhiteSpace(source.ProductCode)
            ? category
            : $"{category} · {source.ProductCode}";
    }

    private static string ContextLabel(CrmContextReference reference) =>
        string.IsNullOrWhiteSpace(reference.DisplayName)
            ? reference.Id
            : $"{reference.DisplayName} · {reference.Id}";

    private static string ContextShortLabel(CrmContextReference reference) =>
        string.IsNullOrWhiteSpace(reference.DisplayName) ? reference.Id : reference.DisplayName;

    private static bool IsVietnamese(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        VietnameseLanguageSignals.Any(signal => value.Contains(signal, StringComparison.OrdinalIgnoreCase));

    private bool IsMeasurementArtifact(ChatArtifact artifact) =>
        measurementArtifact is not null && artifact.Id == measurementArtifact.Id;

    private static bool MatchesScenarioArtifact(ChatArtifact artifact, string artifactType) => artifactType switch
    {
        "EmailDraft" => artifact is EmailDraftArtifact,
        "CallScript" => artifact is CallScriptArtifact,
        _ => false
    };

    private static string FormatMeasurementDuration(long? milliseconds) => milliseconds is null
        ? "Pending"
        : $"{milliseconds.Value / 1000d:0.0}s";

    public async ValueTask DisposeAsync()
    {
        ConversationState.Changed -= OnWorkspaceStateChanged;
        lifetimeCts.Cancel();
        lifetimeCts.Dispose();
        if (scrollInterop is not null)
        {
            await scrollInterop.DisposeAsync();
        }

        componentReference?.Dispose();
        if (microphone is not null) await microphone.DisposeAsync();
    }

    private sealed record AssistantQuickAction(string Label, string Prompt);

    private enum RmLanguage
    {
        Vietnamese,
        English
    }
}
