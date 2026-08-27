using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Components;
using Crab.Web.Preferences;
using Crab.Web.Services;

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

builder.Services.AddOptions<DemoUserOptions>()
    .Bind(builder.Configuration.GetSection(DemoUserOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.UserId), "DemoUser:UserId is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.DisplayName), "DemoUser:DisplayName is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Role), "DemoUser:Role is required.")
    .ValidateOnStart();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<UserPreferencesInterop>();
builder.Services.AddScoped<UserPreferencesService>();
builder.Services.AddScoped<DemoWorkspaceSessionInterop>();
builder.Services.AddScoped<DemoWorkspaceSession>();
builder.Services.AddScoped<AssistantWorkspaceState>();
builder.Services.AddScoped<AssistantConversationSessionInterop>();
builder.Services.AddSingleton<EphemeralAssistantConversationStore>();

builder.Services.AddHttpClient<CrabApiClient>(client =>
{
    client.BaseAddress = crabApiOptions.BaseUrl;
});

var app = builder.Build();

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
