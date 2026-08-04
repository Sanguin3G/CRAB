using Crab.Web.ApiClients;
using Crab.Web.Configuration;
using Crab.Web.Components;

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
