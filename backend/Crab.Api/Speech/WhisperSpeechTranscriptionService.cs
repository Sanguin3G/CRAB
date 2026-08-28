using Crab.Api.Configuration;
using Microsoft.Extensions.Options;
using Whisper.net;

namespace Crab.Api.Speech;

public sealed class WhisperSpeechTranscriptionService : ISpeechTranscriptionService, IDisposable
{
    private readonly SpeechOptions options;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly WhisperFactory? factory;

    public WhisperSpeechTranscriptionService(IOptions<SpeechOptions> options, IWebHostEnvironment environment, ILogger<WhisperSpeechTranscriptionService> logger)
    {
        this.options = options.Value;
        var modelPath = Path.GetFullPath(this.options.ModelPath, environment.ContentRootPath);
        if (!File.Exists(modelPath))
        {
            logger.LogWarning("Whisper model is not installed at {ModelPath}.", modelPath);
            return;
        }

        try { factory = WhisperFactory.FromPath(modelPath); }
        catch (Exception exception) { logger.LogError(exception, "Whisper model could not be loaded."); }
    }

    public async Task<SpeechTranscriptionResult> TranscribeAsync(Stream wavAudio, string language, CancellationToken cancellationToken = default)
    {
        if (factory is null)
        {
            throw new SpeechModelMissingException("The local Whisper model is not installed. Run scripts/setup-whisper.ps1 before the demo.");
        }

        if (language is not ("auto" or "vi" or "en"))
        {
            throw new SpeechAudioException("Language must be auto, vi, or en.");
        }

        await gate.WaitAsync(cancellationToken);
        try
        {
            using var processor = factory.CreateBuilder().WithLanguage(language).Build();
            var segments = new List<string>();
            await foreach (var segment in processor.ProcessAsync(wavAudio, cancellationToken))
            {
                if (!string.IsNullOrWhiteSpace(segment.Text)) segments.Add(segment.Text.Trim());
            }

            return new SpeechTranscriptionResult(string.Join(" ", segments));
        }
        finally { gate.Release(); }
    }

    public void Dispose()
    {
        factory?.Dispose();
        gate.Dispose();
    }
}
