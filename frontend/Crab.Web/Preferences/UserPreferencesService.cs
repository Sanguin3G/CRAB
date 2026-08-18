using Crab.Contracts.AI;

namespace Crab.Web.Preferences;

public sealed class UserPreferencesService(UserPreferencesInterop interop) : IAsyncDisposable
{
    private readonly object sync = new();
    private UserPreferences current = new();
    private Task<UserPreferences>? loadTask;

    public UserPreferences Current
    {
        get
        {
            lock (sync)
            {
                return current;
            }
        }
    }

    public Task<UserPreferences> EnsureLoadedAsync()
    {
        lock (sync)
        {
            return loadTask ??= LoadCoreAsync();
        }
    }

    public async Task SetThemeAsync(ThemePreference theme)
    {
        await EnsureLoadedAsync();
        await UpdateAsync(Current with { Theme = theme });
    }

    public async Task SetDefaultModelAsync(CrabModelProfile model)
    {
        await EnsureLoadedAsync();
        await UpdateAsync(Current with { DefaultModel = model });
    }

    public async Task SetReasoningAsync(ReasoningPreference reasoning)
    {
        await EnsureLoadedAsync();
        await UpdateAsync(Current with { Reasoning = reasoning });
    }

    private async Task<UserPreferences> LoadCoreAsync()
    {
        var stored = await interop.LoadAsync();
        var loaded = new UserPreferences(
            ParseTheme(stored?.Theme),
            ParseModel(stored?.DefaultModel),
            ParseReasoning(stored?.Reasoning));

        lock (sync)
        {
            current = loaded;
        }

        return loaded;
    }

    private async Task UpdateAsync(UserPreferences next)
    {
        await interop.SaveAsync(next);

        lock (sync)
        {
            current = next;
        }
    }

    private static ThemePreference ParseTheme(string? value) =>
        Enum.TryParse<ThemePreference>(value, ignoreCase: true, out var theme)
            && Enum.IsDefined(theme)
            ? theme
            : ThemePreference.System;

    private static CrabModelProfile ParseModel(string? value) =>
        Enum.TryParse<CrabModelProfile>(value, ignoreCase: true, out var model)
            && Enum.IsDefined(model)
            ? model
            : CrabModelProfile.Economy;

    private static ReasoningPreference ParseReasoning(string? value) =>
        Enum.TryParse<ReasoningPreference>(value, ignoreCase: true, out var reasoning)
            && Enum.IsDefined(reasoning)
            ? reasoning
            : ReasoningPreference.Automatic;

    public ValueTask DisposeAsync() => interop.DisposeAsync();
}
