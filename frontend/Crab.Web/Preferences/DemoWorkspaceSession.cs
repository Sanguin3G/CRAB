using Crab.Web.Configuration;
using Microsoft.Extensions.Options;

namespace Crab.Web.Preferences;

public sealed class DemoWorkspaceSession(
    DemoWorkspaceSessionInterop interop,
    IOptions<DemoUserOptions> demoUserOptions) : IAsyncDisposable
{
    private const int DisplayNameMaxLength = 80;
    private readonly object sync = new();
    private Task? loadTask;
    private bool isOpen;
    private string displayName = demoUserOptions.Value.DisplayName;

    public event EventHandler? Changed;

    public bool IsOpen
    {
        get
        {
            lock (sync)
            {
                return isOpen;
            }
        }
    }

    public string DisplayName
    {
        get
        {
            lock (sync)
            {
                return displayName;
            }
        }
    }

    public string Role => demoUserOptions.Value.Role;

    public Task EnsureLoadedAsync()
    {
        lock (sync)
        {
            return loadTask ??= LoadCoreAsync();
        }
    }

    public async Task OpenAsync(string? requestedDisplayName)
    {
        await EnsureLoadedAsync();
        var nextName = NormalizeDisplayName(requestedDisplayName);
        await interop.SaveAsync(isOpen: true, nextName);
        lock (sync)
        {
            isOpen = true;
            displayName = nextName;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    public async Task SignOutAsync()
    {
        await EnsureLoadedAsync();
        var nextName = DisplayName;
        await interop.SaveAsync(isOpen: false, nextName);
        lock (sync)
        {
            isOpen = false;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task LoadCoreAsync()
    {
        var stored = await interop.LoadAsync();
        lock (sync)
        {
            isOpen = stored?.IsOpen == true;
            displayName = NormalizeDisplayName(stored?.DisplayName);
        }
    }

    private string NormalizeDisplayName(string? requestedDisplayName)
    {
        var normalized = requestedDisplayName?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return demoUserOptions.Value.DisplayName;
        }

        return normalized.Length <= DisplayNameMaxLength
            ? normalized
            : normalized[..DisplayNameMaxLength];
    }

    public ValueTask DisposeAsync() => interop.DisposeAsync();
}
