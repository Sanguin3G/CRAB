using Crab.Web.Preferences;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crab.Web.Components.Shared;

public partial class UserMenu
{
    [Parameter]
    public bool IsCompact { get; set; }

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public bool AppearanceOpen { get; set; }

    [Parameter]
    public ThemePreference SelectedTheme { get; set; }

    [Parameter]
    public EventCallback OnToggle { get; set; }

    [Parameter]
    public EventCallback OnToggleAppearance { get; set; }

    [Parameter]
    public EventCallback<ThemePreference> OnThemeSelected { get; set; }

    [Parameter]
    public EventCallback OnCloseAppearance { get; set; }

    [Parameter]
    public EventCallback OnCloseMenu { get; set; }

    [Parameter]
    public EventCallback OnSignOut { get; set; }

    private string TriggerTitle => IsCompact
        ? $"{DemoWorkspaceSession.DisplayName} - {DemoWorkspaceSession.Role}"
        : "Open user menu";

    private string AvatarInitials
    {
        get
        {
            var initials = DemoWorkspaceSession.DisplayName
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(part => char.ToUpperInvariant(part[0]))
                .Take(2)
                .ToArray();
            return initials.Length == 0 ? "RM" : new string(initials);
        }
    }

    private Task HandleKeyDown(KeyboardEventArgs args) =>
        args.Key == "Escape"
            ? AppearanceOpen ? OnCloseAppearance.InvokeAsync() : OnCloseMenu.InvokeAsync()
            : Task.CompletedTask;
}
