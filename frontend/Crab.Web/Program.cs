using System.Globalization;
using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Components;
using Crab.Web.Preferences;
using Crab.Web.Services;
using Crab.Web.Components.Workspace;

var builder = WebApplication.CreateBuilder(args);

var crabApiOptions = builder.Configuration
    .GetSection(CrabApiOptions.SectionName)
    .Get<CrabApiOptions>()
    ?? throw new InvalidOperationException(
        $"The '{CrabApiOptions.SectionName}' configuration section is required.");

if (crabApiOptions.BaseUrl is null || !crabApiOptions.BaseUrl.IsAbsoluteUri)
{
    throw new InvalidOperationException(
        $"'{CrabApiOptions.SectionName}:BaseUrl' must be a valid absolute URI.");
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<DemoAuthSessionInterop>();
builder.Services.AddScoped<DemoAuthSession>();
builder.Services.AddScoped<UserPreferencesInterop>();
builder.Services.AddScoped<UserPreferencesService>();
builder.Services.AddScoped<DemoWorkspaceSessionInterop>();
builder.Services.AddScoped<DemoWorkspaceSession>();
builder.Services.AddScoped<AssistantWorkspaceState>();
builder.Services.AddScoped<AssistantConversationSessionInterop>();
builder.Services.AddScoped<MicrophoneInterop>();
builder.Services.AddSingleton<EphemeralAssistantConversationStore>();

builder.Services.AddHttpClient<CrabApiClient>(client =>
{
    client.BaseAddress = crabApiOptions.BaseUrl;
});

var app = builder.Build();

// The UI is English; keep dates and numbers independent of the server's OS locale.
var uiCulture = CultureInfo.GetCultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentCulture = uiCulture;
CultureInfo.DefaultThreadCurrentUICulture = uiCulture;
app.UseRequestLocalization(options =>
{
    options.SetDefaultCulture(uiCulture.Name);
    options.SupportedCultures = [uiCulture];
    options.SupportedUICultures = [uiCulture];
    options.RequestCultureProviders.Clear();
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
