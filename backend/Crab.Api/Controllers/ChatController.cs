using Crab.Api.AI;
using Crab.Contracts.AI;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Crab.Api.Attachments;
using Crab.Api.Speech;
using Crab.Contracts.Speech;

namespace Crab.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/chat")]
public sealed class ChatController(
    ICrabAgentService agentService,
    IConversationAttachmentStore attachmentStore,
    IAttachmentContentExtractor contentExtractor,
    IUploadedAudioTranscriptionService uploadedAudio) : ControllerBase
{
    /// <summary>Runs one conversational turn through the CRAB Agent Framework agent.</summary>
    [HttpPost]
    [ProducesResponseType<ChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ChatResponse>> Send(
        [FromBody] ChatRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            ModelState.AddModelError("request", "A chat request is required.");
        }
        else if (string.IsNullOrWhiteSpace(request.Message))
        {
            ModelState.AddModelError(nameof(request.Message), "Message must not be blank.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var bearerToken = Request.Headers.Authorization.ToString().Replace("Bearer ", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(bearerToken))
        {
            return Unauthorized();
        }

        return Ok(await agentService.SendAsync(request!, userId, bearerToken, cancellationToken));
    }

    [HttpGet("sessions/{conversationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> HasSession(Guid conversationId)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(userId) && await agentService.HasConversationAsync(conversationId, userId)
            ? NoContent()
            : NotFound();
    }

    [HttpDelete("sessions/{conversationId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSession(Guid conversationId)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(userId) && await agentService.DeleteConversationAsync(conversationId, userId)
            ? NoContent()
            : NotFound();
    }

    [HttpPost("attachments")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType<ConversationAttachmentUploadResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ConversationAttachmentUploadResponse>> UploadAttachment(
        [FromForm] IFormFile? file,
        [FromForm] Guid? conversationId,
        [FromForm] UploadedAudioTranscriptionProvider? provider,
        CancellationToken cancellationToken = default)
    {
        if (file is null || file.Length == 0) throw new AiRequestException("Choose a non-empty attachment.");
        if (file.Length > AttachmentContentExtractor.MaxDocumentBytes) throw new AiRequestException("Attachments must be 5 MB or smaller.");
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        var bearerToken = Request.Headers.Authorization.ToString().Replace("Bearer ", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(bearerToken)) return Unauthorized();

        var resolvedConversationId = conversationId.GetValueOrDefault();
        if (resolvedConversationId == Guid.Empty) resolvedConversationId = await agentService.EnsureConversationAsync(userId, bearerToken, cancellationToken);
        else if (!await agentService.HasConversationAsync(resolvedConversationId, userId)) throw new AiRequestException("This conversation is no longer available.");

        await using var input = file.OpenReadStream();
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        ConversationAttachmentReference attachment;
        if (extension is ".pdf" or ".txt" or ".md")
        {
            attachment = attachmentStore.Add(userId, resolvedConversationId, contentExtractor.ExtractDocument(file.FileName, file.ContentType, input));
        }
        else
        {
            var selectedProvider = provider ?? UploadedAudioTranscriptionProvider.GeminiTranscribe;
            ValidateAudioType(extension, selectedProvider);
            var mimeType = UploadedAudioFileTypes.MimeTypeFor(extension);
            if (!uploadedAudio.IsAvailable(selectedProvider)) throw new AiRequestException(selectedProvider == UploadedAudioTranscriptionProvider.GeminiTranscribe ? "Gemini Transcribe is unavailable. Choose Local Whisper in Settings." : "Local Whisper is unavailable. Install the local model or choose Gemini Transcribe in Settings.");
            var result = await uploadedAudio.TranscribeAsync(selectedProvider, input, file.FileName, mimeType, cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(result.Text))
            {
                throw new AiRequestException(selectedProvider == UploadedAudioTranscriptionProvider.GeminiTranscribe
                    ? "Gemini Transcribe returned no transcript for this recording. Try again or choose Local Whisper in Settings."
                    : "The audio did not contain a usable transcript.");
            }
            var transcript = result.Text.Trim();
            var truncated = transcript.Length > AttachmentContentExtractor.MaxNormalizedCharacters;
            if (truncated) transcript = transcript[..AttachmentContentExtractor.MaxNormalizedCharacters];
            attachment = attachmentStore.Add(userId, resolvedConversationId, new AttachmentDraft(Path.GetFileName(file.FileName), ConversationAttachmentKind.Audio, mimeType, transcript, truncated, selectedProvider.ToString()));
        }
        return Ok(new ConversationAttachmentUploadResponse(resolvedConversationId, attachment));
    }

    [HttpDelete("attachments/{conversationId:guid}/{attachmentId:guid}")]
    public IActionResult DeleteAttachment(Guid conversationId, Guid attachmentId)
    {
        var userId = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(userId) && attachmentStore.Remove(userId, conversationId, attachmentId) ? NoContent() : NotFound();
    }

    private static void ValidateAudioType(string extension, UploadedAudioTranscriptionProvider provider)
    {
        var allowed = UploadedAudioFileTypes.IsSupported(extension, provider);
        if (!allowed) throw new AiRequestException(provider == UploadedAudioTranscriptionProvider.LocalWhisper ? "Local Whisper uploaded audio supports PCM WAV files only." : "Gemini Transcribe supports WAV, MP3, M4A, OGG, and FLAC uploads in this demo.");
    }
}
