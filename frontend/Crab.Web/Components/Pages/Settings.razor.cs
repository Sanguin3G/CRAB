using Crab.Contracts.AI;
using Crab.Contracts.Speech;
using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Preferences;
using Crab.Web.Components.Workspace;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace Crab.Web.Components.Pages;

public partial class Settings
{
    [Inject]
    private UserPreferencesService Preferences { get; set; } = null!;

    [Inject]
    private CrabApiClient CrabApiClient { get; set; } = null!;

    [Inject]
    private MicrophoneInterop Microphone { get; set; } = null!;

    private CrabModelProfile selectedModel = CrabModelProfile.Economy;
    private ReasoningPreference selectedReasoning = ReasoningPreference.Automatic;
    private LiveSpeechProvider selectedLiveSpeechProvider = LiveSpeechProvider.Browser;
    private UploadedAudioTranscriptionProvider selectedUploadedAudioProvider = UploadedAudioTranscriptionProvider.GeminiTranscribe;
    private BrowserSpeechCapability? browserSpeechCapability;
    private SpeechProviderStatus? speechProviderStatus;
    private bool preferencesLoaded;

    private bool browserSpeechUnavailable => browserSpeechCapability is { Supported: false };
    private bool localWhisperUnavailable => speechProviderStatus is { LocalWhisperAvailable: false };
    private bool geminiUnavailable => speechProviderStatus is { GeminiTranscribeConfigured: false };
    private bool geminiLiveUnavailable => speechProviderStatus is { GeminiLiveConfigured: false };

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender)
        {
            return;
        }

        await Preferences.EnsureLoadedAsync();
        selectedModel = Preferences.Current.DefaultModel;
        selectedReasoning = Preferences.Current.Reasoning;
        selectedLiveSpeechProvider = Preferences.Current.LiveSpeechProvider;
        selectedUploadedAudioProvider = Preferences.Current.UploadedAudioTranscriptionProvider;
        try
        {
            browserSpeechCapability = await Microphone.GetBrowserSpeechCapabilityAsync();
        }
        catch (JSException)
        {
            browserSpeechCapability = new BrowserSpeechCapability(false, false);
        }

        try
        {
            speechProviderStatus = await CrabApiClient.GetSpeechProviderStatusAsync();
        }
        catch (Exception exception) when (exception is CrabApiClientException or HttpRequestException)
        {
            speechProviderStatus = null;
        }

        if (browserSpeechUnavailable && selectedLiveSpeechProvider == LiveSpeechProvider.Browser && !localWhisperUnavailable)
        {
            selectedLiveSpeechProvider = LiveSpeechProvider.LocalWhisper;
            await Preferences.SetLiveSpeechProviderAsync(selectedLiveSpeechProvider);
        }

        if (geminiLiveUnavailable && selectedLiveSpeechProvider == LiveSpeechProvider.GeminiLive)
        {
            selectedLiveSpeechProvider = LiveSpeechProvider.Browser;
            await Preferences.SetLiveSpeechProviderAsync(selectedLiveSpeechProvider);
        }

        if (geminiUnavailable && selectedUploadedAudioProvider == UploadedAudioTranscriptionProvider.GeminiTranscribe && !localWhisperUnavailable)
        {
            selectedUploadedAudioProvider = UploadedAudioTranscriptionProvider.LocalWhisper;
            await Preferences.SetUploadedAudioTranscriptionProviderAsync(selectedUploadedAudioProvider);
        }

        preferencesLoaded = true;
        await InvokeAsync(StateHasChanged);
    }

    private async Task HandleModelChanged(ChangeEventArgs args)
    {
        if (!Enum.TryParse<CrabModelProfile>(args.Value?.ToString(), ignoreCase: true, out var model))
        {
            return;
        }

        selectedModel = model;
        await Preferences.SetDefaultModelAsync(model);
    }

    private async Task HandleReasoningChanged(ChangeEventArgs args)
    {
        if (!Enum.TryParse<ReasoningPreference>(args.Value?.ToString(), ignoreCase: true, out var reasoning))
        {
            return;
        }

        selectedReasoning = reasoning;
        await Preferences.SetReasoningAsync(reasoning);
    }

    private async Task HandleLiveSpeechProviderChanged(ChangeEventArgs args)
    {
        if (!Enum.TryParse<LiveSpeechProvider>(args.Value?.ToString(), ignoreCase: true, out var provider) ||
            (provider == LiveSpeechProvider.Browser && browserSpeechUnavailable) ||
            (provider == LiveSpeechProvider.GeminiLive && geminiLiveUnavailable) ||
            (provider == LiveSpeechProvider.LocalWhisper && localWhisperUnavailable))
        {
            return;
        }

        selectedLiveSpeechProvider = provider;
        await Preferences.SetLiveSpeechProviderAsync(provider);
    }

    private async Task HandleUploadedAudioProviderChanged(ChangeEventArgs args)
    {
        if (!Enum.TryParse<UploadedAudioTranscriptionProvider>(args.Value?.ToString(), ignoreCase: true, out var provider) ||
            (provider == UploadedAudioTranscriptionProvider.GeminiTranscribe && geminiUnavailable) ||
            (provider == UploadedAudioTranscriptionProvider.LocalWhisper && localWhisperUnavailable))
        {
            return;
        }

        selectedUploadedAudioProvider = provider;
        await Preferences.SetUploadedAudioTranscriptionProviderAsync(provider);
    }
}
