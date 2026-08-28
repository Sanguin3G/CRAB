using Crab.Web.Configuration;
using Microsoft.Extensions.Options;
using Crab.Web.ApiClients;

namespace Crab.Web.Preferences;

public sealed class DemoWorkspaceSession(
    DemoWorkspaceSessionInterop interop,
    DemoAuthSession authSession,
    CrabApiClient apiClient) : IAsyncDisposable
{
    private const int DisplayNameMaxLength = 80;
    private readonly object sync = new();
    private Task? loadTask;
    private bool isOpen;
    private string displayName = string.Empty;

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

    public string Role => authSession.User?.Role ?? string.Empty;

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
        await authSession.ClearAsync();
        lock (sync)
        {
            isOpen = false;
        }

        Changed?.Invoke(this, EventArgs.Empty);
    }

    private async Task LoadCoreAsync()
    {
        await authSession.EnsureLoadedAsync();
        if (!string.IsNullOrWhiteSpace(authSession.Token))
        {
            try
            {
                authSession.SetUser(await apiClient.GetCurrentUserAsync());
            }
            catch (CrabApiClientException exception) when (exception.StatusCode is 401 or 403)
            {
                await authSession.ClearAsync();
            }
        }
        var stored = await interop.LoadAsync();
        lock (sync)
        {
            isOpen = stored?.IsOpen == true && authSession.IsAuthenticated;
            displayName = authSession.User?.DisplayName ?? string.Empty;
        }
    }

    private string NormalizeDisplayName(string? requestedDisplayName)
    {
        var normalized = requestedDisplayName?.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return authSession.User?.DisplayName ?? string.Empty;
        }

        return normalized.Length <= DisplayNameMaxLength
            ? normalized
            : normalized[..DisplayNameMaxLength];
    }

    public ValueTask DisposeAsync() => interop.DisposeAsync();
}
