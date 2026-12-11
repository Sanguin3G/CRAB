using Crab.Integration.Hosting;
using Crab.Api.AI;
using Crab.Api.Auth;
using Crab.Integration.Auth;
using Crab.Api.Knowledge;
using Crab.Api.Persistence;
using Crab.Api.Speech;
using Crab.Contracts.Speech;
using Microsoft.EntityFrameworkCore;

namespace Crab.Api.Hosting;

/// <summary>
/// One-shot maintenance commands run through the API host, e.g.
/// <c>dotnet run --project backend/Crab.Api -- --ingest-knowledge</c>.
/// </summary>
public static class ApiCommands
{
    /// <summary>Runs the command named in <paramref name="args"/>. Returns false when the host should serve HTTP instead.</summary>
    public static async Task<bool> TryRunAsync(WebApplication app, string[] args, bool knowledgeStorageConfigured)
    {
        Func<IServiceProvider, Task>? command = FirstCommand(args) switch
        {
            ("--verify-knowledge-storage", _) => RequireStorage(knowledgeStorageConfigured, VerifyKnowledgeStorageAsync),
            ("--verify-crm-mcp", _) => VerifyCrmMcpAsync,
            ("--verify-gemini-transcribe", var path) => services => VerifyGeminiTranscribeAsync(services, path),
            ("--ingest-knowledge", _) => RequireStorage(knowledgeStorageConfigured, IngestKnowledgeAsync),
            ("--search-knowledge", var query) => RequireStorage(knowledgeStorageConfigured, services => SearchKnowledgeAsync(services, query)),
            _ => null
        };

        if (command is null)
        {
            return false;
        }

        await using (var scope = app.Services.CreateAsyncScope())
        {
            await command(scope.ServiceProvider);
        }

        await app.DisposeAsync();
        return true;
    }

    private static (string? Name, string? Argument) FirstCommand(string[] args)
    {
        var index = Array.FindIndex(args, argument => argument.StartsWith("--", StringComparison.Ordinal) && IsKnown(argument));
        return index < 0 ? (null, null) : (args[index].ToLowerInvariant(), args.ElementAtOrDefault(index + 1));
    }

    private static bool IsKnown(string argument) => argument.ToLowerInvariant() is
        "--verify-knowledge-storage" or "--verify-crm-mcp" or "--verify-gemini-transcribe" or
        "--ingest-knowledge" or "--search-knowledge";

    private static Func<IServiceProvider, Task> RequireStorage(bool configured, Func<IServiceProvider, Task> command) =>
        configured
            ? command
            : _ => throw new InvalidOperationException(
                "Knowledge commands require AI:Postgres:Enabled=true and a non-empty AI:Postgres:ConnectionString.");

    private static async Task VerifyKnowledgeStorageAsync(IServiceProvider services)
    {
        var probe = new KnowledgeStorageProbe(services.GetRequiredService<IDbContextFactory<CrabAiDbContext>>(), TimeProvider.System);
        var result = await probe.RunAsync();
        Console.WriteLine($"Knowledge storage probe: dimensions={result.EmbeddingDimensions}, temporaryRowRemains={result.TemporaryRowRemains}");
    }

    private static async Task VerifyCrmMcpAsync(IServiceProvider services)
    {
        var toolNames = await services.GetRequiredService<ICrmMcpClient>().GetToolNamesAsync();
        var missing = CrmToolNames.All.Except(toolNames, StringComparer.Ordinal).ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException($"CRM MCP server is missing required tools: {string.Join(", ", missing)}.");
        }

        Console.WriteLine($"CRM MCP verification passed: {string.Join(", ", CrmToolNames.All)}");
    }

    private static async Task VerifyGeminiTranscribeAsync(IServiceProvider services, string? audioPath)
    {
        if (string.IsNullOrWhiteSpace(audioPath))
        {
            throw new InvalidOperationException("Pass a supported Gemini audio path after --verify-gemini-transcribe.");
        }

        if (!File.Exists(audioPath))
        {
            throw new FileNotFoundException("The Gemini transcription smoke-test audio file was not found.", audioPath);
        }

        var provider = services
            .GetServices<IUploadedAudioTranscriptionProvider>()
            .Single(item => item.Provider == UploadedAudioTranscriptionProvider.GeminiTranscribe);
        if (!provider.IsAvailable)
        {
            throw new InvalidOperationException("Gemini Transcribe is not configured. Set AI:ApiKey through user secrets or an environment variable.");
        }

        var extension = Path.GetExtension(audioPath);
        if (!UploadedAudioFileTypes.IsSupported(extension, UploadedAudioTranscriptionProvider.GeminiTranscribe))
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
    }

    private static async Task IngestKnowledgeAsync(IServiceProvider services)
    {
        var summary = await services.GetRequiredService<KnowledgeIngestionService>().IngestAsync();
        Console.WriteLine($"""
            Knowledge ingestion complete
            Documents: {summary.Documents}
            Created: {summary.Created}
            Updated: {summary.Updated}
            Skipped: {summary.Skipped}
            Chunks: {summary.Chunks}
            """);
    }

    private static async Task SearchKnowledgeAsync(IServiceProvider services, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            throw new InvalidOperationException("Pass a query after --search-knowledge.");
        }

        var results = await services.GetRequiredService<IKnowledgeSearch>().SearchAsync(query);
        Console.WriteLine($"Knowledge search results: {results.Count}");
        foreach (var result in results)
        {
            Console.WriteLine($"Distance: {result.Distance:F4} | {result.SourceTitle} | {result.SourceReference} | {result.Heading}");
            Console.WriteLine(result.Content);
            Console.WriteLine();
        }
    }
}
