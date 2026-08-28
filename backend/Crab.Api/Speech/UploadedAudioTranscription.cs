using Crab.Api.Configuration;
using Crab.Contracts.Speech;
using Google.GenAI;
using Google.GenAI.Types;
using Microsoft.Extensions.Options;

namespace Crab.Api.Speech;

/// <summary>
/// Narrow provider seam for Day 13 uploaded-audio consumers. It deliberately
/// has no HTTP endpoint or attachment persistence in Day 12.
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
/// Gemini Developer API adapter for future temporary uploaded-audio
/// transcription. Day 12 uses inline bytes, so CRAB does not leave a local
/// audio file behind and does not need a remote file cleanup call.
/// </summary>
public sealed class GeminiTranscribeAudioProvider(
    IOptions<AiOptions> aiOptions,
    IOptions<SpeechOptions> speechOptions,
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
            var response = await GetClient().Models.GenerateContentAsync(
                speech.Gemini.Model,
                new List<Content>
                {
                    new()
                    {
                        Role = "user",
                        Parts =
                        [
                            new Part
                            {
                                InlineData = new Blob
                                {
                                    Data = bytes,
                                    MimeType = string.IsNullOrWhiteSpace(mimeType) ? "audio/wav" : mimeType
                                }
                            }
                        ]
                    }
                },
                new GenerateContentConfig
                {
                    AudioTranscriptionConfig = new AudioTranscriptionConfig
                    {
                        LanguageCodes = languageCodes.ToList(),
                        CustomVocabulary = speech.Gemini.CustomVocabulary.ToList()
                    }
                },
                cancellationToken);

            var text = response.Text?.Trim() ?? string.Empty;
            logger.LogInformation(
                "Gemini audio transcription completed. Provider={Provider}, Language={Language}, Bytes={Bytes}",
                Provider,
                language,
                bytes.Length);
            return new SpeechTranscriptionResult(text, language == "auto" ? null : language);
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

    public void Dispose()
    {
        lock (sync)
        {
            (client as IDisposable)?.Dispose();
            client = null;
        }
    }
}
