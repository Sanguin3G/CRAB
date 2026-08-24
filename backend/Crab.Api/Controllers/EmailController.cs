using System.Diagnostics;
using Crab.Api.AI;
using Crab.Api.Integrations.Email;
using Crab.Contracts.Email;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/email")]
public sealed class EmailController(
    IEmailSender emailSender,
    ICrabAgentService agentService,
    IAiAuditStore auditStore,
    TimeProvider timeProvider) : ControllerBase
{
    /// <summary>Sends exactly the email fields explicitly approved by the RM.</summary>
    [HttpPost("send")]
    [ProducesResponseType<ApprovedEmailDraftResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ApprovedEmailDraftResult>> Send(
        [FromBody] ApprovedEmailDraftRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            ModelState.AddModelError("request", "An approved email draft is required.");
        }
        else
        {
            ValidateText(request.Subject, nameof(request.Subject));
            ValidateText(request.Body, nameof(request.Body));
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var approved = request!;
        var context = await agentService.GetConversationContextAsync(approved.ConversationId, cancellationToken);
        var referenceId = context?.ActiveCustomerId;
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await emailSender.SendAsync(
                new ApprovedEmail(approved.To.Trim(), approved.Subject, approved.Body),
                cancellationToken);
            var sentAtUtc = timeProvider.GetUtcNow();
            await auditStore.RecordAsync(
                new AiAuditEvent(
                    approved.ConversationId,
                    "email_send",
                    sentAtUtc,
                    Provider: "smtp",
                    ToolName: "approved_email",
                    DurationMs: stopwatch.ElapsedMilliseconds,
                    Success: true,
                    ReferenceId: referenceId),
                cancellationToken);

            return Ok(new ApprovedEmailDraftResult(sentAtUtc));
        }
        catch (EmailDeliveryException exception)
        {
            await auditStore.RecordAsync(
                new AiAuditEvent(
                    approved.ConversationId,
                    "email_send",
                    timeProvider.GetUtcNow(),
                    Provider: "smtp",
                    ToolName: "approved_email",
                    DurationMs: stopwatch.ElapsedMilliseconds,
                    Success: false,
                    ErrorType: exception.GetType().Name,
                    ReferenceId: referenceId),
                cancellationToken);

            return Problem(
                title: "Email delivery is unavailable",
                detail: "The approved email could not be delivered. Keep the draft and try again when SMTP is available.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        finally
        {
            stopwatch.Stop();
        }
    }

    private void ValidateText(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            ModelState.AddModelError(fieldName, $"{fieldName} must not be blank.");
        }
    }
}
