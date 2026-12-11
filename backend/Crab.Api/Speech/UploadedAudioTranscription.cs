using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Contracts.Speech;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crab.Api.Speech;

/// <summary>
/// Narrow provider seam used by Day 13 temporary uploaded-audio attachments.
/// </summary>
public interface IUploadedAudioTranscriptionProvider
{
    UploadedAudioTranscriptionProvider Provider { get; }

    bool IsAvailable { get; }

    Task<SpeechTranscriptionResult> TranscribeAsync(
        Stream audio,
        string fileName,
        string mimeType,
        string language = "auto",
        CancellationToken cancellationToken = default);
}

public interface IUploadedAudioTranscriptionService
{
    bool IsAvailable(UploadedAudioTranscriptionProvider provider);

    Task<SpeechTranscriptionResult> TranscribeAsync(
        UploadedAudioTranscriptionProvider provider,
        Stream audio,
        string fileName,
        string mimeType,
        string language = "auto",
        CancellationToken cancellationToken = default);
}

/// <summary>
/// The browser's reported content type is not reliable enough to send directly
/// to Gemini. Resolve it from the already-whitelisted file extension instead.
/// </summary>
public static class UploadedAudioFileTypes
{
    public static bool IsSupported(string extension, UploadedAudioTranscriptionProvider provider)
    {
        var normalizedExtension = extension.ToLowerInvariant();
        return provider == UploadedAudioTranscriptionProvider.LocalWhisper
            ? normalizedExtension == ".wav"
            : normalizedExtension is ".wav" or ".mp3" or ".m4a" or ".ogg" or ".flac";
    }

    public static string MimeTypeFor(string extension) => extension.ToLowerInvariant() switch
    {
        ".wav" => "audio/wav",
        ".mp3" => "audio/mpeg",
        ".m4a" => "audio/m4a",
        ".ogg" => "audio/ogg",
        ".flac" => "audio/flac",
        _ => "application/octet-stream"
    };
}

public sealed class UploadedAudioTranscriptionService(
    IEnumerable<IUploadedAudioTranscriptionProvider> providers) : IUploadedAudioTranscriptionService
{
    private readonly IReadOnlyDictionary<UploadedAudioTranscriptionProvider, IUploadedAudioTranscriptionProvider> providers =
        providers.ToDictionary(provider => provider.Provider);

    public bool IsAvailable(UploadedAudioTranscriptionProvider provider) =>
        providers.TryGetValue(provider, out var selected) && selected.IsAvailable;

    public Task<SpeechTranscriptionResult> TranscribeAsync(
        UploadedAudioTranscriptionProvider provider,
        Stream audio,
        string fileName,
        string mimeType,
        string language = "auto",
        CancellationToken cancellationToken = default) =>
        providers.TryGetValue(provider, out var selected)
            ? selected.TranscribeAsync(audio, fileName, mimeType, language, cancellationToken)
            : throw new SpeechAudioException("The selected audio transcription provider is unavailable.");
}

public sealed class LocalWhisperUploadedAudioProvider(
    ISpeechTranscriptionService whisper) : IUploadedAudioTranscriptionProvider
{
    public UploadedAudioTranscriptionProvider Provider => UploadedAudioTranscriptionProvider.LocalWhisper;

    public bool IsAvailable => whisper.IsAvailable;

    public Task<SpeechTranscriptionResult> TranscribeAsync(
        Stream audio,
        string fileName,
        string mimeType,
        string language = "auto",
        CancellationToken cancellationToken = default) =>
        whisper.TranscribeAsync(audio, language, cancellationToken);
}

/// <summary>
/// Gemini Developer API adapter for temporary uploaded-audio transcription.
/// The provider uploads a temporary Gemini file, invokes the current
/// Interactions API transcription contract with its file URI, then deletes the
/// Gemini file immediately. CRAB keeps only the resulting transcript.
/// </summary>
public sealed class GeminiTranscribeAudioProvider(
    IOptions<AiOptions> aiOptions,
    IOptions<SpeechOptions> speechOptions,
    IHttpClientFactory httpClientFactory,
    ILogger<GeminiTranscribeAudioProvider> logger) : IUploadedAudioTranscriptionProvider, IDisposable
{
    private readonly AiOptions ai = aiOptions.Value;
    private readonly SpeechOptions speech = speechOptions.Value;
    private readonly Lock sync = new();
    private Client? client;

    public UploadedAudioTranscriptionProvider Provider => UploadedAudioTranscriptionProvider.GeminiTranscribe;

    public bool IsAvailable =>
        string.Equals(ai.Provider, "Gemini", StringComparison.OrdinalIgnoreCase) &&
        !string.IsNullOrWhiteSpace(ai.ApiKey);

    public async Task<SpeechTranscriptionResult> TranscribeAsync(
        Stream audio,
        string fileName,
        string mimeType,
        string language = "auto",
        CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            throw new SpeechModelMissingException("Gemini Transcribe is not configured.");
        }

        if (audio is null || !audio.CanRead)
        {
            throw new SpeechAudioException("The audio stream could not be read.");
        }

        await using var buffer = new MemoryStream();
        await audio.CopyToAsync(buffer, cancellationToken);
        var bytes = buffer.ToArray();
        if (bytes.Length == 0)
        {
            throw new SpeechAudioException("The audio recording is empty.");
        }

        var languageCodes = language switch
        {
            "vi" => new[] { "vi-VN" },
            "en" => new[] { "en-US" },
            "auto" => Array.Empty<string>(),
            _ => throw new SpeechAudioException("Language must be auto, vi, or en.")
        };

        try
        {
            var resolvedMimeType = string.IsNullOrWhiteSpace(mimeType) ? "audio/wav" : mimeType;
            var geminiFile = await GetClient().Files.UploadAsync(
                bytes,
                Path.GetFileName(fileName),
                new UploadFileConfig
                {
                    MimeType = resolvedMimeType,
                    DisplayName = Path.GetFileName(fileName)
                },
                cancellationToken);

            if (string.IsNullOrWhiteSpace(geminiFile.Name) || string.IsNullOrWhiteSpace(geminiFile.Uri))
            {
                throw new SpeechAudioException("Gemini Transcribe could not prepare this audio.");
            }

            var geminiFileName = geminiFile.Name;

            try
            {
                geminiFile = await WaitForGeminiFileAsync(GetClient(), geminiFile, cancellationToken);
                var text = await TranscribeGeminiFileAsync(
                    geminiFile.Uri!,
                    resolvedMimeType,
                    languageCodes,
                    cancellationToken);
                logger.LogInformation(
                    "Gemini audio transcription completed. Provider={Provider}, Language={Language}, MimeType={MimeType}, Bytes={Bytes}, HasText={HasText}",
                    Provider,
                    language,
                    resolvedMimeType,
                    bytes.Length,
                    !string.IsNullOrWhiteSpace(text));
                return new SpeechTranscriptionResult(text, language == "auto" ? null : language);
            }
            finally
            {
                try
                {
                    await GetClient().Files.DeleteAsync(geminiFileName, cancellationToken: CancellationToken.None);
                    logger.LogInformation("Gemini temporary audio file deleted. Provider={Provider}, Bytes={Bytes}", Provider, bytes.Length);
                }
                catch (Exception exception)
                {
                    logger.LogWarning(exception, "Gemini temporary audio file cleanup failed. Provider={Provider}", Provider);
                }
            }
        }
        catch (SpeechAudioException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Gemini audio transcription failed.");
            throw new SpeechAudioException("Gemini Transcribe could not process this audio.");
        }
    }

    private Client GetClient()
    {
        lock (sync)
        {
            return client ??= new Client(apiKey: ai.ApiKey);
        }
    }

    private async Task<string> TranscribeGeminiFileAsync(
        string fileUri,
        string mimeType,
        IReadOnlyList<string> languageCodes,
        CancellationToken cancellationToken)
    {
        var request = new GeminiTranscriptionInteractionRequest(
            speech.Gemini.Model,
            [new GeminiTranscriptionAudioInput(fileUri, mimeType)],
            new GeminiTranscriptionGenerationConfig(
                new GeminiTranscriptionConfig(
                    languageCodes,
                    speech.Gemini.CustomVocabulary)));

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, "interactions")
        {
            Content = JsonContent.Create(request)
        };
        httpRequest.Headers.Add("x-goog-api-key", ai.ApiKey);

        using var response = await httpClientFactory
            .CreateClient("GeminiTranscribe")
            .SendAsync(httpRequest, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogWarning(
                "Gemini transcription interaction was rejected. Provider={Provider}, StatusCode={StatusCode}",
                Provider,
                (int)response.StatusCode);
            throw new SpeechAudioException("Gemini Transcribe could not process this audio.");
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var interaction = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
        var transcript = ExtractTranscript(interaction.RootElement);
        if (string.IsNullOrWhiteSpace(transcript))
        {
            logger.LogWarning(
                "Gemini transcription interaction completed without text. Provider={Provider}, Status={Status}, ResponseFields={ResponseFields}, StepFields={StepFields}, StepContentFields={StepContentFields}",
                Provider,
                interaction.RootElement.TryGetProperty("status", out var status) ? status.GetString() : null,
                string.Join(",", interaction.RootElement.EnumerateObject().Select(property => property.Name)),
                DescribeFirstObjectFields(interaction.RootElement, "steps"),
                DescribeNestedFirstObjectFields(interaction.RootElement, "steps", "content"));
        }

        return transcript?.Trim() ?? string.Empty;
    }

    internal static string? ExtractTranscript(JsonElement interaction)
    {
        if (interaction.TryGetProperty("output_text", out var outputText) && outputText.ValueKind == JsonValueKind.String)
        {
            return outputText.GetString();
        }

        if (interaction.TryGetProperty("outputText", out outputText) && outputText.ValueKind == JsonValueKind.String)
        {
            return outputText.GetString();
        }

        if (interaction.TryGetProperty("outputs", out var outputs) && outputs.ValueKind == JsonValueKind.Array)
        {
            var outputFragments = outputs
                .EnumerateArray()
                .Where(output => output.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
                .Select(output => output.GetProperty("text").GetString())
                .Where(text => !string.IsNullOrWhiteSpace(text));
            var outputTranscript = string.Concat(outputFragments);
            if (!string.IsNullOrWhiteSpace(outputTranscript))
            {
                return outputTranscript;
            }
        }

        if (!interaction.TryGetProperty("steps", out var steps))
        {
            return null;
        }

        return ExtractTextFromStepContent(steps);
    }

    private static string? ExtractTextFromStepContent(JsonElement steps)
    {
        if (steps.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var fragments = steps
            .EnumerateArray()
            .Where(step => step.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.Array)
            .SelectMany(step => step.GetProperty("content").EnumerateArray())
            .Where(content => content.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
            .Select(content => content.GetProperty("text").GetString())
            .Where(text => !string.IsNullOrWhiteSpace(text));
        return string.Concat(fragments);
    }

    private static string DescribeFirstObjectFields(JsonElement parent, string propertyName)
    {
        if (!parent.TryGetProperty(propertyName, out var values) || values.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var first = values.EnumerateArray().FirstOrDefault();
        return first.ValueKind == JsonValueKind.Object
            ? string.Join(",", first.EnumerateObject().Select(property => property.Name))
            : string.Empty;
    }

    private static string DescribeNestedFirstObjectFields(JsonElement parent, string arrayPropertyName, string nestedArrayPropertyName)
    {
        if (!parent.TryGetProperty(arrayPropertyName, out var values) || values.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var firstParent = values.EnumerateArray().FirstOrDefault();
        if (!firstParent.TryGetProperty(nestedArrayPropertyName, out var nestedValues) || nestedValues.ValueKind != JsonValueKind.Array)
        {
            return string.Empty;
        }

        var firstNested = nestedValues.EnumerateArray().FirstOrDefault();
        return firstNested.ValueKind == JsonValueKind.Object
            ? string.Join(",", firstNested.EnumerateObject().Select(property => property.Name))
            : firstNested.ValueKind.ToString();
    }

    private async Task<Google.GenAI.Types.File> WaitForGeminiFileAsync(
        Client geminiClient,
        Google.GenAI.Types.File uploadedFile,
        CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var currentFile = uploadedFile;
        for (var attempt = 0; attempt < 40; attempt++)
        {
            var state = currentFile.State?.Value;
            if (string.Equals(state, "ACTIVE", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogInformation("Gemini temporary audio file is ready. Provider={Provider}, DurationMs={DurationMs}", Provider, stopwatch.ElapsedMilliseconds);
                return currentFile;
            }

            if (string.Equals(state, "FAILED", StringComparison.OrdinalIgnoreCase))
            {
                throw new SpeechAudioException("Gemini Transcribe could not prepare this audio.");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken);
            currentFile = await geminiClient.Files.GetAsync(uploadedFile.Name!, cancellationToken: cancellationToken);
        }

        throw new SpeechAudioException("Gemini Transcribe is taking too long to prepare this audio. Try a shorter recording or try again.");
    }

    public void Dispose()
    {
        lock (sync)
        {
            (client as IDisposable)?.Dispose();
            client = null;
        }
    }

    private sealed record GeminiTranscriptionInteractionRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("input")] IReadOnlyList<GeminiTranscriptionAudioInput> Input,
        [property: JsonPropertyName("generation_config")] GeminiTranscriptionGenerationConfig GenerationConfig);

    private sealed record GeminiTranscriptionAudioInput(
        [property: JsonPropertyName("uri")] string Uri,
        [property: JsonPropertyName("mime_type")] string MimeType)
    {
        [JsonPropertyName("type")]
        public string Type { get; init; } = "audio";
    }

    private sealed record GeminiTranscriptionGenerationConfig(
        [property: JsonPropertyName("transcription_config")] GeminiTranscriptionConfig TranscriptionConfig);

    private sealed record GeminiTranscriptionConfig(
        [property: JsonPropertyName("language_codes")] IReadOnlyList<string> LanguageCodes,
        [property: JsonPropertyName("custom_vocabulary")] IReadOnlyList<string> CustomVocabulary);

}
