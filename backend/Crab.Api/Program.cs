using Crab.Api.Configuration;
using Crab.Api.AI;
using Crab.Api.Integrations.Crm;
using Crab.Api.Integrations.Email;
using Crab.Api.Knowledge;
using Crab.Api.Evaluation;
using Crab.Api.Middleware;
using Crab.Api.Reminders;
using Crab.Api.Insights;
using Crab.Api.Productivity;
using System.Text.Json.Serialization;
using Crab.Api.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Pgvector.EntityFrameworkCore;
using Crab.Api.Auth;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Crab.Api.Speech;
using Crab.Api.Attachments;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddUserSecrets<Program>(optional: true);

if (builder.Environment.IsEnvironment("Testing"))
{
    builder.Configuration["DemoAuth:SigningKey"] = "testing-only-crab-demo-signing-key-please-do-not-use";
}

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<DemoToolAuthorizationPolicy>();
builder.Services.AddSingleton<DemoAuthService>();
builder.Services.AddOptions<DemoAuthOptions>()
    .Bind(builder.Configuration.GetSection(DemoAuthOptions.SectionName))
    .Validate(options => options.SigningKey.Length >= 32, "DemoAuth:SigningKey must be at least 32 characters and supplied through a secret or environment variable.")
    .Validate(options => options.TokenLifetimeMinutes is > 0 and <= 1440, "DemoAuth:TokenLifetimeMinutes must be between 1 and 1440.")
    .Validate(options => options.Users.Count > 0, "DemoAuth:Users must contain at least one synthetic demo identity.");
builder.Services.AddOptions<SpeechOptions>()
    .Bind(builder.Configuration.GetSection(SpeechOptions.SectionName))
    .Validate(options => options.DefaultLanguage is "auto" or "vi" or "en", "Speech:DefaultLanguage must be auto, vi, or en.")
    .Validate(options => options.MaxDurationSeconds is > 0 and <= 60, "Speech:MaxDurationSeconds must be between 1 and 60.")
    .Validate(options => options.MaxRequestBytes is > 0 and <= 10_000_000, "Speech:MaxRequestBytes is invalid.")
    .Validate(options => string.Equals(options.Gemini.Model, "gemini-3.5-transcribe", StringComparison.Ordinal), "Speech:Gemini:Model must be gemini-3.5-transcribe.")
    .Validate(options => string.Equals(options.Gemini.LiveModel, "gemini-3.5-transcribe-live", StringComparison.Ordinal), "Speech:Gemini:LiveModel must be gemini-3.5-transcribe-live.")
    .Validate(options => options.Gemini.LiveMode is "SMART" or "VERBATIM", "Speech:Gemini:LiveMode must be SMART or VERBATIM.")
    .ValidateOnStart();
builder.Services.AddSingleton<ISpeechTranscriptionService, WhisperSpeechTranscriptionService>();
builder.Services.AddSingleton<IUploadedAudioTranscriptionProvider, GeminiTranscribeAudioProvider>();
builder.Services.AddSingleton<IUploadedAudioTranscriptionProvider, LocalWhisperUploadedAudioProvider>();
builder.Services.AddSingleton<IUploadedAudioTranscriptionService, UploadedAudioTranscriptionService>();
builder.Services.AddSingleton<IGeminiLiveTokenService, GeminiLiveTokenService>();
builder.Services.AddSingleton<IConversationAttachmentStore, ConversationAttachmentStore>();
builder.Services.AddSingleton<IAttachmentContentExtractor, AttachmentContentExtractor>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var auth = builder.Configuration.GetSection(DemoAuthOptions.SectionName).Get<DemoAuthOptions>() ?? new DemoAuthOptions();
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = auth.Issuer,
            ValidateAudience = true,
            ValidAudience = auth.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(auth.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = System.Security.Claims.ClaimTypes.Name,
            RoleClaimType = System.Security.Claims.ClaimTypes.Role
        };
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = context =>
            {
                context.HttpContext.RequestServices
                    .GetRequiredService<ILoggerFactory>()
                    .CreateLogger("Crab.Api.Auth")
                    .LogWarning("Demo bearer authentication failed: {FailureType}", context.Exception.GetType().Name);
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization(options =>
{
    // API endpoints are private by default. Public endpoints opt out explicitly.
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
});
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
builder.Services.AddOptions<McpCrmOptions>()
    .Bind(builder.Configuration.GetSection(McpCrmOptions.SectionName))
    .Validate(options => options.TimeoutSeconds is > 0 and <= 120, "McpCrm:TimeoutSeconds must be between 1 and 120 seconds.")
    .Validate(options => !options.Enabled || McpCrmOptions.HasValidEndpoint(options.Endpoint), "McpCrm:Endpoint is required and must be an absolute HTTP or HTTPS URL when CRM MCP integration is enabled.")
    .ValidateOnStart();
builder.Services.AddOptions<AiOptions>()
    .Bind(builder.Configuration.GetSection(AiOptions.SectionName))
    .Validate(options => string.Equals(options.Provider, "Gemini", StringComparison.OrdinalIgnoreCase), "AI:Provider must be Gemini.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Models.Economy), "AI:Models:Economy is required.")
    .Validate(options => !string.IsNullOrWhiteSpace(options.Models.Demo), "AI:Models:Demo is required.")
    .Validate(options => Enum.IsDefined(options.DefaultProfile), "AI:DefaultProfile is not supported.")
    .ValidateOnStart();
builder.Services.AddOptions<EmailOptions>()
    .Bind(builder.Configuration.GetSection(EmailOptions.SectionName))
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.Host), "Email:Host is required when email delivery is enabled.")
    .Validate(options => options.Port is > 0 and <= 65535, "Email:Port must be between 1 and 65535.")
    .Validate(options => !options.Enabled || !string.IsNullOrWhiteSpace(options.FromAddress), "Email:FromAddress is required when email delivery is enabled.")
    .Validate(options => !options.Enabled || System.Net.Mail.MailAddress.TryCreate(options.FromAddress, out _), "Email:FromAddress must be a valid email address when email delivery is enabled.")
    .ValidateOnStart();
builder.Services.AddOptions<ProductivityOptions>()
    .Bind(builder.Configuration.GetSection(ProductivityOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.OwnerId), "Productivity:OwnerId is required.")
    .ValidateOnStart();
builder.Services.AddOptions<EvaluationOptions>()
    .Bind(builder.Configuration.GetSection(EvaluationOptions.SectionName))
    .Validate(options => !string.IsNullOrWhiteSpace(options.LatestReportPath), "Evaluation:LatestReportPath is required.")
    .ValidateOnStart();
builder.Services.AddOptions<AiOptions.KnowledgeOptions>()
    .Bind(builder.Configuration.GetSection(AiOptions.KnowledgeOptions.SectionName))
    .Validate(options => string.Equals(options.EmbeddingModel, "gemini-embedding-2", StringComparison.Ordinal), "Knowledge:EmbeddingModel must be gemini-embedding-2.")
    .Validate(options => options.EmbeddingDimensions == 768, "Knowledge:EmbeddingDimensions must be 768.")
    .Validate(options => options.TopK is >= 1 and <= 20, "Knowledge:TopK must be between 1 and 20.")
    .Validate(options => options.MaxCosineDistance is > 0 and < 2, "Knowledge:MaxCosineDistance must be between 0 and 2.")
    .Validate(options => options.ChunkTargetCharacters is > 0 && options.ChunkTargetCharacters <= options.ChunkMaximumCharacters, "Knowledge chunk target must be positive and no larger than the maximum.")
    .Validate(options => options.ChunkOverlapCharacters >= 0 && options.ChunkOverlapCharacters < options.ChunkTargetCharacters, "Knowledge chunk overlap must be non-negative and smaller than the target.")
    .ValidateOnStart();

var aiPostgresConfiguration = builder.Configuration
    .GetSection($"{AiOptions.SectionName}:Postgres")
    .Get<AiOptions.AiPostgresOptions>() ?? new AiOptions.AiPostgresOptions();
var aiPostgresIsConfigured = aiPostgresConfiguration.Enabled &&
                            !string.IsNullOrWhiteSpace(aiPostgresConfiguration.ConnectionString);

if (aiPostgresIsConfigured)
{
    var dataSourceBuilder = new NpgsqlDataSourceBuilder(aiPostgresConfiguration.ConnectionString);
    dataSourceBuilder.UseVector();
    var dataSource = dataSourceBuilder.Build();

    builder.Services.AddSingleton(dataSource);
    builder.Services.AddPooledDbContextFactory<CrabAiDbContext>((serviceProvider, options) =>
        options.UseNpgsql(
            serviceProvider.GetRequiredService<NpgsqlDataSource>(),
            npgsqlOptions => npgsqlOptions.UseVector()));
    builder.Services.AddSingleton<IAiAuditStore, PostgresAiAuditStore>();

    builder.Services.AddSingleton<IKnowledgeDocumentStore, KnowledgeDocumentStore>();
    builder.Services.AddSingleton<IKnowledgeCatalog, KnowledgeCatalogService>();
    builder.Services.AddSingleton<IKnowledgeSearch, PgvectorKnowledgeSearch>();
    builder.Services.AddScoped<KnowledgeIngestionService>();
    builder.Services.AddSingleton<IReminderService, ReminderService>();
    builder.Services.AddSingleton<IApprovedEmailActionStore, PostgresApprovedEmailActionStore>();
    builder.Services.AddSingleton<DraftMeasurementBenchmarkProvider>();
    builder.Services.AddSingleton<IEvaluationReportPublisher, FileEvaluationReportPublisher>();
    builder.Services.AddSingleton<IDraftMeasurementService, DraftMeasurementService>();
}
else
{
    builder.Services.AddSingleton<IAiAuditStore, NullAiAuditStore>();
    builder.Services.AddSingleton<IKnowledgeSearch, UnavailableKnowledgeSearch>();
    builder.Services.AddSingleton<IKnowledgeCatalog, UnavailableKnowledgeCatalog>();
    builder.Services.AddSingleton<IReminderService, UnavailableReminderService>();
    builder.Services.AddSingleton<IApprovedEmailActionStore, UnavailableApprovedEmailActionStore>();
    builder.Services.AddSingleton<IDraftMeasurementService, UnavailableDraftMeasurementService>();
}

builder.Services.AddSingleton<IGeminiChatClientFactory, GeminiChatClientFactory>();
builder.Services.AddSingleton<IEvaluationReportReader, FileEvaluationReportReader>();
builder.Services.AddSingleton<ICrabAgentService, CrabAgentService>();
builder.Services.AddSingleton<CrmContextSnapshotService>();
builder.Services.AddSingleton<RelationshipInsightsService>();
builder.Services.AddSingleton<KnowledgeManifestLoader>();
builder.Services.AddSingleton<KnowledgePathResolver>();
builder.Services.AddSingleton<MarkdownKnowledgeChunker>();
builder.Services.AddSingleton<IGeminiEmbeddingService, GeminiEmbeddingService>();
builder.Services.AddSingleton<ICrmMcpClient, McpCrmClient>();

var emailConfiguration = builder.Configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>() ?? new EmailOptions();
if (emailConfiguration.Enabled)
{
    builder.Services.AddSingleton<IEmailSender, MailKitEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, UnavailableEmailSender>();
}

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
builder.Services.AddHttpClient("GeminiTranscribe", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
    client.Timeout = TimeSpan.FromSeconds(90);
});
builder.Services.AddHttpClient("GeminiLive", client =>
{
    client.BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/");
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

if (aiPostgresIsConfigured && aiPostgresConfiguration.AutoMigrate)
{
    await using var scope = app.Services.CreateAsyncScope();
    var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CrabAiDbContext>>();
    await using var dbContext = await dbContextFactory.CreateDbContextAsync();
    await dbContext.Database.MigrateAsync();
}

if (args.Any(argument => string.Equals(argument, "--verify-knowledge-storage", StringComparison.OrdinalIgnoreCase)))
{
    EnsureKnowledgeStorageConfigured(aiPostgresIsConfigured);

    await using var scope = app.Services.CreateAsyncScope();
    var dbContextFactory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<CrabAiDbContext>>();
    var probe = new KnowledgeStorageProbe(dbContextFactory, TimeProvider.System);
    var result = await probe.RunAsync();

    Console.WriteLine($"Knowledge storage probe: dimensions={result.EmbeddingDimensions}, temporaryRowRemains={result.TemporaryRowRemains}");
    await app.DisposeAsync();
    return;
}

if (args.Any(argument => string.Equals(argument, "--verify-crm-mcp", StringComparison.OrdinalIgnoreCase)))
{
    await using var scope = app.Services.CreateAsyncScope();
    var mcpClient = scope.ServiceProvider.GetRequiredService<ICrmMcpClient>();
    var toolNames = await mcpClient.GetToolNamesAsync();
    var requiredTools = new[]
    {
        "search_customer",
        "get_customer",
        "get_customer_interactions",
        "get_customer_opportunities",
        "get_customer_campaigns"
    };
    var missingTools = requiredTools.Except(toolNames, StringComparer.Ordinal).ToArray();
    if (missingTools.Length > 0)
    {
        throw new InvalidOperationException($"CRM MCP server is missing required tools: {string.Join(", ", missingTools)}.");
    }

    Console.WriteLine($"CRM MCP verification passed: {string.Join(", ", requiredTools)}");
    await app.DisposeAsync();
    return;
}

var geminiSpeechArgumentIndex = Array.FindIndex(
    args,
    argument => string.Equals(argument, "--verify-gemini-transcribe", StringComparison.OrdinalIgnoreCase));
if (geminiSpeechArgumentIndex >= 0)
{
    var audioPath = args.Skip(geminiSpeechArgumentIndex + 1).FirstOrDefault();
    if (string.IsNullOrWhiteSpace(audioPath))
    {
        throw new InvalidOperationException("Pass a supported Gemini audio path after --verify-gemini-transcribe.");
    }

    if (!File.Exists(audioPath))
    {
        throw new FileNotFoundException("The Gemini transcription smoke-test audio file was not found.", audioPath);
    }

    await using var scope = app.Services.CreateAsyncScope();
    var provider = scope.ServiceProvider
        .GetServices<IUploadedAudioTranscriptionProvider>()
        .Single(item => item.Provider == Crab.Contracts.Speech.UploadedAudioTranscriptionProvider.GeminiTranscribe);
    if (!provider.IsAvailable)
    {
        throw new InvalidOperationException("Gemini Transcribe is not configured. Set AI:ApiKey through user secrets or an environment variable.");
    }

    var extension = Path.GetExtension(audioPath);
    if (!UploadedAudioFileTypes.IsSupported(extension, Crab.Contracts.Speech.UploadedAudioTranscriptionProvider.GeminiTranscribe))
    {
        throw new InvalidOperationException("Gemini transcription smoke tests support WAV, MP3, M4A, OGG, and FLAC files.");
    }

    await using var audio = File.OpenRead(audioPath);
    var result = await provider.TranscribeAsync(audio, Path.GetFileName(audioPath), UploadedAudioFileTypes.MimeTypeFor(extension));
    if (string.IsNullOrWhiteSpace(result.Text))
    {
        throw new InvalidOperationException("Gemini Transcribe returned an empty transcript.");
    }

    Console.WriteLine("Gemini Transcribe smoke test passed with a non-empty transcript.");
    await app.DisposeAsync();
    return;
}

if (args.Any(argument => string.Equals(argument, "--ingest-knowledge", StringComparison.OrdinalIgnoreCase)))
{
    EnsureKnowledgeStorageConfigured(aiPostgresIsConfigured);

    await using var scope = app.Services.CreateAsyncScope();
    var ingestionService = scope.ServiceProvider.GetRequiredService<KnowledgeIngestionService>();
    var summary = await ingestionService.IngestAsync();

    Console.WriteLine("Knowledge ingestion complete");
    Console.WriteLine($"Documents: {summary.Documents}");
    Console.WriteLine($"Created: {summary.Created}");
    Console.WriteLine($"Updated: {summary.Updated}");
    Console.WriteLine($"Skipped: {summary.Skipped}");
    Console.WriteLine($"Chunks: {summary.Chunks}");
    await app.DisposeAsync();
    return;
}

var searchArgumentIndex = Array.FindIndex(
    args,
    argument => string.Equals(argument, "--search-knowledge", StringComparison.OrdinalIgnoreCase));
if (searchArgumentIndex >= 0)
{
    EnsureKnowledgeStorageConfigured(aiPostgresIsConfigured);

    var query = args.Skip(searchArgumentIndex + 1).FirstOrDefault();
    if (string.IsNullOrWhiteSpace(query))
    {
        throw new InvalidOperationException("Pass a query after --search-knowledge.");
    }

    await using var scope = app.Services.CreateAsyncScope();
    var search = scope.ServiceProvider.GetRequiredService<IKnowledgeSearch>();
    var results = await search.SearchAsync(query);

    Console.WriteLine($"Knowledge search results: {results.Count}");
    foreach (var result in results)
    {
        Console.WriteLine($"Distance: {result.Distance:F4} | {result.SourceTitle} | {result.SourceReference} | {result.Heading}");
        Console.WriteLine(result.Content);
        Console.WriteLine();
    }

    await app.DisposeAsync();
    return;
}

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();

if (app.Environment.IsEnvironment("Testing"))
{
    // Endpoint tests exercise their business behavior as a synthetic RM unless
    // they explicitly request an anonymous request or supply a signed bearer.
    app.Use(async (context, next) =>
    {
        if (!(context.User.Identity?.IsAuthenticated ?? false) &&
            !context.Request.Headers.ContainsKey("X-Crab-Test-Anonymous"))
        {
            var identity = new System.Security.Claims.ClaimsIdentity(
                [
                    new(System.Security.Claims.ClaimTypes.NameIdentifier, "test-rm"),
                    new(System.Security.Claims.ClaimTypes.Name, "Test Relationship Manager"),
                    new(System.Security.Claims.ClaimTypes.Role, DemoRoles.RelationshipManager)
                ],
                authenticationType: "Test");
            context.User = new System.Security.Claims.ClaimsPrincipal(identity);
        }

        await next();
    });
}

app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();

static void EnsureKnowledgeStorageConfigured(bool isConfigured)
{
    if (!isConfigured)
    {
        throw new InvalidOperationException(
            "Knowledge commands require AI:Postgres:Enabled=true and a non-empty AI:Postgres:ConnectionString.");
    }
}

public partial class Program;
