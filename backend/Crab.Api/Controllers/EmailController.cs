using System.Diagnostics;
using Crab.Api.AI;
using Crab.Api.Integrations.Email;
using Crab.Api.Productivity;
using Crab.Contracts.Email;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/email")]
public sealed class EmailController(
    IEmailSender emailSender,
    IApprovedEmailActionStore emailActions,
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
        ApprovedEmailActionClaim? action = null;

        try
        {
            action = await emailActions.BeginAsync(
                approved.ConversationId,
                approved.ArtifactId,
                referenceId,
                cancellationToken);
            if (action.WasAlreadySent)
            {
                return Ok(new ApprovedEmailDraftResult(action.SentAtUtc!.Value));
            }

            await emailSender.SendAsync(
                new ApprovedEmail(approved.To.Trim(), approved.Subject, approved.Body),
                cancellationToken);
            var sentAtUtc = timeProvider.GetUtcNow();
            await emailActions.MarkSentAsync(action.ActionId, sentAtUtc, cancellationToken);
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
            if (action is not null)
            {
                await emailActions.MarkFailedAsync(action.ActionId, CancellationToken.None);
            }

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
        catch (ApprovedEmailActionInProgressException)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Email delivery is already in progress",
                Detail = "Wait for the current approved email delivery to complete."
            });
        }
        catch (ApprovedEmailActionUnavailableException)
        {
            return Problem(
                title: "Approved email delivery is unavailable",
                detail: "Approved email delivery requires the configured CRAB PostgreSQL store.",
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
