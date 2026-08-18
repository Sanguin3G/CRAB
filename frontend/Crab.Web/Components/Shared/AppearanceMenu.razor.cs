using Crab.Web.Preferences;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace Crab.Web.Components.Shared;

public partial class AppearanceMenu
{
    private static readonly IReadOnlyList<AppearanceOption> options =
    [
        new(ThemePreference.System, "System", "monitor"),
        new(ThemePreference.Dark, "Dark", "moon"),
        new(ThemePreference.Light, "Light", "sun")
    ];

    [Parameter]
    public bool IsOpen { get; set; }

    [Parameter]
    public ThemePreference SelectedTheme { get; set; }

    [Parameter]
    public EventCallback<ThemePreference> OnSelect { get; set; }

    [Parameter]
    public EventCallback OnClose { get; set; }

    private Task HandleKeyDown(KeyboardEventArgs args) =>
        args.Key == "Escape" ? OnClose.InvokeAsync() : Task.CompletedTask;

    private sealed record AppearanceOption(ThemePreference Preference, string Label, string Icon);
}
