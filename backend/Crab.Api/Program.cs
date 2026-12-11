using System.Text.Json.Serialization;
using Crab.Api.AI;
using Crab.Api.Attachments;
using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Evaluation;
using Crab.Api.Hosting;
using Crab.Integration.Hosting;
using Crab.Api.Insights;
using Crab.Api.Integrations.Email;
using Crab.Api.Knowledge;
using Crab.Api.Middleware;
using Crab.Api.Persistence;
using Crab.Api.Productivity;
using Crab.Api.Reminders;
using Crab.Api.Speech;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Pgvector.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var services = builder.Services;
var configuration = builder.Configuration;

services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
services.AddOpenApi();
services.AddProblemDetails();
services.AddHttpContextAccessor();
services.AddHealthChecks();
services.AddSingleton(TimeProvider.System);
services.AddExceptionHandler<CrmExceptionHandler>();
services.AddExceptionHandler<AiExceptionHandler>();

// Authentication: signed demo bearer tokens; every endpoint is private unless it opts out.
services.AddCrabDemoJwtBearer(configuration);
services.AddOptions<DemoAuthOptions>()
    .Validate(options => options.TokenLifetimeMinutes is > 0 and <= 1440, "DemoAuth:TokenLifetimeMinutes must be between 1 and 1440.")
    .Validate(options => options.Users.Count > 0, "DemoAuth:Users must contain at least one synthetic demo identity.");
services.AddAuthorization(options => options.FallbackPolicy = new AuthorizationPolicyBuilder()
    .RequireAuthenticatedUser()
    .Build());
services.AddSingleton<DemoAuthService>();
services.AddSingleton<DemoToolAuthorizationPolicy>();

// Configuration with fail-fast validation.
services.AddOptions<AiOptions>()
    .Bind(configuration.GetSection(AiOptions.SectionName))
    .Validate(options => string.Equals(options.Provider, "Gemini", StringComparison.OrdinalIgnoreCase), "AI:Provider must be Gemini.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Models.Economy), "AI:Models:Economy is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Models.Demo), "AI:Models:Demo is required.")
    .Validate(options => Enum.IsDefined(options.DefaultProfile), "AI:DefaultProfile is not supported.")
    .Validate(options => options.ConversationIdleTimeout > TimeSpan.Zero, "AI:ConversationIdleTimeout must be positive.")
    .Validate(options => options.MaxConversations > 0, "AI:MaxConversations must be positive.")
    .ValidateOnStart();
services.AddOptions<AiOptions.KnowledgeOptions>()
    .Bind(configuration.GetSection(AiOptions.KnowledgeOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.EmbeddingModel), "Knowledge:EmbeddingModel is required.")
    .Validate(options => options.EmbeddingDimensions == 768, "Knowledge:EmbeddingDimensions must be 768 to match the pgvector column.")
    .Validate(options => options.TopK is >= 1 and <= 20, "Knowledge:TopK must be between 1 and 20.")
    .Validate(options => options.MaxCosineDistance is > 0 and < 2, "Knowledge:MaxCosineDistance must be between 0 and 2.")
    .Validate(options => options.ChunkTargetCharacters is > 0 && options.ChunkTargetCharacters <= options.ChunkMaximumCharacters, "Knowledge chunk target must be positive and no larger than the maximum.")
    .Validate(options => options.ChunkOverlapCharacters >= 0 && options.ChunkOverlapCharacters < options.ChunkTargetCharacters, "Knowledge chunk overlap must be non-negative and smaller than the target.")
    .ValidateOnStart();
services.AddOptions<SpeechOptions>()
    .Bind(configuration.GetSection(SpeechOptions.SectionName))
    .Validate(options => options.DefaultLanguage is "auto" or "vi" or "en", "Speech:DefaultLanguage must be auto, vi, or en.")
    .Validate(options => options.MaxDurationSeconds is > 0 and <= 60, "Speech:MaxDurationSeconds must be between 1 and 60.")
    .Validate(options => options.MaxRequestBytes is > 0 and <= 10_000_000, "Speech:MaxRequestBytes is invalid.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Gemini.Model), "Speech:Gemini:Model is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Gemini.LiveModel), "Speech:Gemini:LiveModel is required.")
    .Validate(options => options.Gemini.LiveMode is "SMART" or "VERBATIM", "Speech:Gemini:LiveMode must be SMART or VERBATIM.")
    .ValidateOnStart();
services.AddOptions<McpCrmOptions>()
    .Bind(configuration.GetSection(McpCrmOptions.SectionName))
    .Validate(options => options.TimeoutSeconds is > 0 and <= 120, "McpCrm:TimeoutSeconds must be between 1 and 120 seconds.")
    .Validate(options => !options.Enabled || McpCrmOptions.HasValidEndpoint(options.Endpoint), "McpCrm:Endpoint is required and must be an absolute HTTP or HTTPS URL when CRM MCP integration is enabled.")
    .ValidateOnStart();
services.AddOptions<EmailOptions>()
    .Bind(configuration.GetSection(EmailOptions.SectionName))
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.Host), "Email:Host is required when email delivery is enabled.")
    .Validate(options => options.Port is > 0 and <= 65535, "Email:Port must be between 1 and 65535.")
    .Validate(options => !options.Enabled || System.Net.Mail.MailAddress.TryCreate(options.FromAddress, out _), "Email:FromAddress must be a valid email address when email delivery is enabled.")
    .ValidateOnStart();
services.AddOptions<ProductivityOptions>()
    .Bind(configuration.GetSection(ProductivityOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.OwnerId), "Productivity:OwnerId is required.")
    .ValidateOnStart();
services.AddOptions<EvaluationOptions>()
    .Bind(configuration.GetSection(EvaluationOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.LatestReportPath), "Evaluation:LatestReportPath is required.")
    .ValidateOnStart();

// CRM: direct reads go through ICrmClient; the Assistant goes through the MCP server.
services.AddCrabCrmClient(configuration);
services.AddSingleton<ICrmMcpClient, McpCrmClient>();

// Assistant.
services.AddSingleton<IGeminiChatClientFactory, GeminiChatClientFactory>();
services.AddSingleton<ICrabAgentService, CrabAgentService>();
services.AddSingleton<CrmContextSnapshotService>();
services.AddSingleton<RelationshipInsightsService>();
services.AddSingleton<IEvaluationReportReader, FileEvaluationReportReader>();
services.AddSingleton<IConversationAttachmentStore, ConversationAttachmentStore>();
services.AddSingleton<IAttachmentContentExtractor, AttachmentContentExtractor>();

// Knowledge (ingestion and retrieval need PostgreSQL; see below).
services.AddSingleton<KnowledgeManifestLoader>();
services.AddSingleton<KnowledgePathResolver>();
services.AddSingleton<MarkdownKnowledgeChunker>();
services.AddSingleton<IGeminiEmbeddingService, GeminiEmbeddingService>();

// Speech.
services.AddSingleton<ISpeechTranscriptionService, WhisperSpeechTranscriptionService>();
services.AddSingleton<IUploadedAudioTranscriptionProvider, GeminiTranscribeAudioProvider>();
services.AddSingleton<IUploadedAudioTranscriptionProvider, LocalWhisperUploadedAudioProvider>();
services.AddSingleton<IUploadedAudioTranscriptionService, UploadedAudioTranscriptionService>();
services.AddSingleton<IGeminiLiveTokenService, GeminiLiveTokenService>();
services.AddHttpClient("GeminiTranscribe", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
    client.Timeout = TimeSpan.FromSeconds(90);
});
services.AddHttpClient("GeminiLive", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
    client.Timeout = TimeSpan.FromSeconds(15);
});

// Email delivery is optional; without it, approved drafts cannot be sent.
if (configuration.GetValue<bool>($"{EmailOptions.SectionName}:Enabled"))
{
    services.AddSingleton<IEmailSender, MailKitEmailSender>();
}
else
{
    services.AddSingleton<IEmailSender, UnavailableEmailSender>();
}

// PostgreSQL is optional. Without it the app still serves CRM and chat, and the
// audit, knowledge, reminder and measurement features report themselves unavailable.
var postgres = configuration.GetSection($"{AiOptions.SectionName}:Postgres").Get<AiOptions.AiPostgresOptions>()
               ?? new AiOptions.AiPostgresOptions();
var postgresConfigured = postgres.Enabled && !string.IsNullOrWhiteSpace(postgres.ConnectionString);

if (postgresConfigured)
{
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(postgres.ConnectionString);
    dataSourceBuilder.UseVector();
    services.AddSingleton(dataSourceBuilder.Build());
    services.AddPooledDbContextFactory<CrabAiDbContext>((serviceProvider, options) =>
        options.UseNpgsql(serviceProvider.GetRequiredService<NpgsqlDataSource>(), npgsql => npgsql.UseVector()));

    services.AddSingleton<IAiAuditStore, PostgresAiAuditStore>();
    services.AddSingleton<IKnowledgeDocumentStore, KnowledgeDocumentStore>();
    services.AddSingleton<IKnowledgeCatalog, KnowledgeCatalogService>();
    services.AddSingleton<IKnowledgeSearch, PgvectorKnowledgeSearch>();
    services.AddScoped<KnowledgeIngestionService>();
    services.AddSingleton<IReminderService, ReminderService>();
    services.AddSingleton<IApprovedEmailActionStore, PostgresApprovedEmailActionStore>();
    services.AddSingleton<DraftMeasurementBenchmarkProvider>();
    services.AddSingleton<IEvaluationReportPublisher, FileEvaluationReportPublisher>();
    services.AddSingleton<IDraftMeasurementService, DraftMeasurementService>();
}
else
{
    services.AddSingleton<IAiAuditStore, NullAiAuditStore>();
    services.AddSingleton<IKnowledgeSearch, UnavailableKnowledgeSearch>();
    services.AddSingleton<IKnowledgeCatalog, UnavailableKnowledgeCatalog>();
    services.AddSingleton<IReminderService, UnavailableReminderService>();
    services.AddSingleton<IApprovedEmailActionStore, UnavailableApprovedEmailActionStore>();
    services.AddSingleton<IDraftMeasurementService, UnavailableDraftMeasurementService>();
}

var app = builder.Build();

if (postgresConfigured && postgres.AutoMigrate)
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CrabAiDbContext>>();
    await using var dbContext = await dbContextFactory.CreateDbContextAsync();
    await dbContext.Database.MigrateAsync();
}

if (await ApiCommands.TryRunAsync(app, args, postgresConfigured))
{
    return;
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();

public partial class Program;
