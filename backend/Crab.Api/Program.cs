using Crab.Api.Configuration;
using Crab.Api.AI;
using Crab.Api.Integrations.Crm;
using Crab.Api.Middleware;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<CrmExceptionHandler>();
builder.Services.AddExceptionHandler<AiExceptionHandler>();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddOptions<CrmApiOptions>()
    .Bind(builder.Configuration.GetSection(CrmApiOptions.SectionName))
    .Validate(options => CrmApiOptions.IsSupportedProvider(options.Provider), "CrmApi:Provider must be LocalMock until a real CRM adapter is implemented.")
    .Validate(options => options.TimeoutSeconds is > 0 and <= 120, "CrmApi:TimeoutSeconds must be between 1 and 120 seconds.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.BaseUrl), "CrmApi:BaseUrl is required when CRM integration is enabled.")
    .Validate(options => CrmApiOptions.HasValidBaseUrl(options.BaseUrl), "CrmApi:BaseUrl must be an absolute HTTP or HTTPS URL when supplied.")
    .ValidateOnStart();
builder.Services.AddOptions<AiOptions>()
    .Bind(builder.Configuration.GetSection(AiOptions.SectionName))
    .Validate(options => string.Equals(options.Provider, "Gemini", StringComparison.OrdinalIgnoreCase), "AI:Provider must be Gemini.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Models.Economy), "AI:Models:Economy is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Models.Demo), "AI:Models:Demo is required.")
    .Validate(options => Enum.IsDefined(options.DefaultProfile), "AI:DefaultProfile is not supported.")
    .ValidateOnStart();

builder.Services.AddSingleton<IGeminiChatClientFactory, GeminiChatClientFactory>();
builder.Services.AddSingleton<ICrabAgentService, CrabAgentService>();

builder.Services.AddHttpClient<ICrmClient, MockCrmClient>((serviceProvider, client) =>
{
    var options = serviceProvider.GetRequiredService<IOptions<CrmApiOptions>>().Value;

    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
    client.DefaultRequestHeaders.Accept.Add(
        new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));

    if (options.Enabled && Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri))
    {
        client.BaseAddress = baseUri;
    }
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthorization();

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();

public partial class Program;
