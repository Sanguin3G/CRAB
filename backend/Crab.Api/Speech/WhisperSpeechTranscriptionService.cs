using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Microsoft.Extensions.Options;
using Whisper.net;
using Whisper.net.Wave;

namespace Crab.Api.Speech;

public sealed class WhisperSpeechTranscriptionService : ISpeechTranscriptionService, IDisposable
{
    private readonly SpeechOptions options;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly WhisperFactory? factory;

    public WhisperSpeechTranscriptionService(IOptions<SpeechOptions> options, IWebHostEnvironment environment, ILogger<WhisperSpeechTranscriptionService> logger)
    {
        this.options = options.Value;
        var modelPath = ResolveModelPath(this.options.ModelPath, environment.ContentRootPath);
        if (!File.Exists(modelPath))
        {
            logger.LogWarning("Whisper model is not installed at {ModelPath}.", modelPath);
            return;
        }

        try { factory = WhisperFactory.FromPath(modelPath); }
        catch (Exception exception) { logger.LogError(exception, "Whisper model could not be loaded."); }
    }

    public bool IsAvailable => factory is not null;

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
            try
            {
                await foreach (var segment in processor.ProcessAsync(wavAudio, cancellationToken))
                {
                    if (!string.IsNullOrWhiteSpace(segment.Text)) segments.Add(segment.Text.Trim());
                }
            }
            catch (CorruptedWaveException)
            {
                throw new SpeechAudioException("The recording is not a valid PCM WAV file.");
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

    private static string ResolveModelPath(string configuredPath, string contentRootPath)
    {
        if (Path.IsPathRooted(configuredPath))
        {
            return Path.GetFullPath(configuredPath);
        }

        // The setup helper stores large, ignored artifacts at the repository
        // root. Walk upward so project launches, Rider's compiled-executable
        // working directory, and other local launchers resolve the same file.
        var directory = new DirectoryInfo(Path.GetFullPath(contentRootPath));
        while (directory is not null)
        {
            var candidate = Path.GetFullPath(configuredPath, directory.FullName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return Path.GetFullPath(configuredPath, contentRootPath);
    }
}
