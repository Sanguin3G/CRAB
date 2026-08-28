using Microsoft.JSInterop;

namespace Crab.Web.Preferences;

public sealed class UserPreferencesInterop(IJSRuntime js) : IAsyncDisposable
{
    private const string ModulePath = "./Components/Layout/MainLayout.razor.js";
    private const string LoadMethod = "loadPreferences";
    private const string SaveMethod = "savePreferences";

    private IJSObjectReference? module;

    public async Task<StoredUserPreferences?> LoadAsync()
    {
        var preferencesModule = await GetModuleAsync();
        return await preferencesModule.InvokeAsync<StoredUserPreferences?>(LoadMethod);
    }

    public async Task SaveAsync(UserPreferences preferences)
    {
        var preferencesModule = await GetModuleAsync();
        await preferencesModule.InvokeVoidAsync(
            SaveMethod,
            preferences.Theme.ToString(),
            preferences.DefaultModel.ToString(),
            preferences.Reasoning.ToString(),
            preferences.LiveSpeechProvider.ToString(),
            preferences.UploadedAudioTranscriptionProvider.ToString(),
            preferences.SelectedMicrophone,
            preferences.HoldToRecord,
            preferences.SpeechLanguage);
    }

    private async ValueTask<IJSObjectReference> GetModuleAsync() =>
        module ??= await js.InvokeAsync<IJSObjectReference>("import", ModulePath);

    public async ValueTask DisposeAsync()
    {
        if (module is not null)
        {
            await module.DisposeAsync();
        }
    }
}

public sealed class StoredUserPreferences
{
    public string Theme { get; set; } = string.Empty;

    public string DefaultModel { get; set; } = string.Empty;

    public string Reasoning { get; set; } = string.Empty;

    public string LiveSpeechProvider { get; set; } = string.Empty;

    public string UploadedAudioTranscriptionProvider { get; set; } = string.Empty;

    public string? SelectedMicrophone { get; set; }

    public bool? HoldToRecord { get; set; }

    public string SpeechLanguage { get; set; } = string.Empty;
}
