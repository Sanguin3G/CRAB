using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Crab.Api.Speech;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Crab.Contracts.Speech;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/speech")]
public sealed class SpeechController(ISpeechTranscriptionService transcriptionService, IGeminiLiveTokenService geminiLiveTokens, IOptions<SpeechOptions> options, ILogger<SpeechController> logger) : ControllerBase
{
    [HttpGet("status")]
    [ProducesResponseType<SpeechProviderStatus>(StatusCodes.Status200OK)]
    public ActionResult<SpeechProviderStatus> GetStatus(
        [FromServices] IUploadedAudioTranscriptionService uploadedAudioTranscriptionService) =>
        Ok(new SpeechProviderStatus(
            transcriptionService.IsAvailable,
            uploadedAudioTranscriptionService.IsAvailable(UploadedAudioTranscriptionProvider.GeminiTranscribe),
            geminiLiveTokens.IsAvailable));

    [HttpPost("live-token")]
    [ProducesResponseType<GeminiLiveTokenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<GeminiLiveTokenResponse>> CreateLiveToken(
        [FromBody] GeminiLiveTokenRequest? request,
        CancellationToken cancellationToken = default)
    {
        var language = request?.Language ?? "auto";
        if (language is not ("auto" or "vi" or "en"))
        {
            return BadRequest(new { message = "Language must be auto, vi, or en." });
        }

        try
        {
            return Ok(await geminiLiveTokens.CreateAsync(language, cancellationToken));
        }
        catch (GeminiLiveUnavailableException)
        {
            return Problem("Gemini Live is unavailable. Try again or choose another speech provider in Settings.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpPost("transcribe")]
    [RequestSizeLimit(6_000_000)]
    [ProducesResponseType<SpeechTranscriptionResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SpeechTranscriptionResult>> Transcribe([FromForm] IFormFile? audio, [FromForm] string language = "auto", CancellationToken cancellationToken = default)
    {
        var speechOptions = options.Value;
        if (audio is null || audio.Length == 0) return BadRequest(new { message = "An audio recording is required." });
        if (audio.Length > speechOptions.MaxRequestBytes) return BadRequest(new { message = "The audio recording is too large." });
        if (language is not ("auto" or "vi" or "en")) return BadRequest(new { message = "Language must be auto, vi, or en." });

        await using var stream = audio.OpenReadStream();
        if (!await IsPcmWavAsync(stream, cancellationToken)) return BadRequest(new { message = "The recording must be a PCM WAV file." });
        stream.Position = 0;
        var duration = await GetWavDurationAsync(stream, cancellationToken);
        if (duration <= TimeSpan.Zero) return BadRequest(new { message = "The audio recording is empty." });
        if (duration > TimeSpan.FromSeconds(speechOptions.MaxDurationSeconds)) return BadRequest(new { message = "The audio recording exceeds the 60-second limit." });
        stream.Position = 0;

        try
        {
            var result = await transcriptionService.TranscribeAsync(stream, language, cancellationToken);
            return string.IsNullOrWhiteSpace(result.Text)
                ? BadRequest(new { message = "No speech was detected. Try recording again." })
                : Ok(result);
        }
        catch (SpeechModelMissingException exception)
        {
            logger.LogWarning(exception, "Speech transcription requested while the local model is unavailable.");
            return Problem("Local speech recognition is not ready. Run the Whisper model setup helper.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        catch (SpeechAudioException exception)
        {
            logger.LogInformation(exception, "Speech transcription audio was rejected.");
            return BadRequest(new { message = exception.Message });
        }
    }

    private static async Task<bool> IsPcmWavAsync(Stream stream, CancellationToken cancellationToken)
    {
        var header = new byte[44];
        var read = await stream.ReadAsync(header, cancellationToken);
        return read >= 44 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' &&
               header[8] == 'W' && header[9] == 'A' && header[10] == 'V' && header[11] == 'E' &&
               BitConverter.ToUInt16(header, 20) == 1 && BitConverter.ToUInt16(header, 22) == 1 &&
               BitConverter.ToUInt32(header, 24) == 16000 && BitConverter.ToUInt16(header, 34) == 16 &&
               BitConverter.ToUInt32(header, 40) > 0 &&
               BitConverter.ToUInt32(header, 40) <= stream.Length - header.Length;
    }

    private static async Task<TimeSpan> GetWavDurationAsync(Stream stream, CancellationToken cancellationToken)
    {
        var header = new byte[44];
        var read = await stream.ReadAsync(header, cancellationToken);
        if (read < 44)
        {
            return TimeSpan.Zero;
        }

        var byteRate = BitConverter.ToUInt32(header, 28);
        var dataLength = BitConverter.ToUInt32(header, 40);
        return byteRate == 0
            ? TimeSpan.Zero
            : TimeSpan.FromSeconds((double)dataLength / byteRate);
    }
}
