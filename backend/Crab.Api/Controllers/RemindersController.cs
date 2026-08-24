using Crab.Api.AI;
using Crab.Api.Reminders;
using Crab.Contracts.Reminders;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/reminders")]
public sealed class RemindersController(
    ICrabAgentService agentService,
    IReminderService reminderService) : ControllerBase
{
    [HttpGet("active")]
    [ProducesResponseType<IReadOnlyList<ReminderSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ReminderSummary>>> ListActive(CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await reminderService.ListActiveAsync(cancellationToken));
        }
        catch (ReminderUnavailableException)
        {
            return PersistenceUnavailable();
        }
    }

    [HttpPost]
    [ProducesResponseType<ReminderSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ReminderSummary>> Create(
        [FromBody] CreateReminderRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            ModelState.AddModelError("request", "A reminder proposal is required.");
        }
        else if (string.IsNullOrWhiteSpace(request.Title))
        {
            ModelState.AddModelError(nameof(request.Title), "Title must not be blank.");
        }

        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        var proposal = request!;
        var context = await agentService.GetConversationContextAsync(proposal.ConversationId, cancellationToken);
        try
        {
            var reminder = await reminderService.CreateAsync(
                new ReminderCreateCommand(
                    proposal.ConversationId,
                    proposal.ArtifactId,
                    context?.ActiveCustomerId,
                    context?.ActiveOpportunityId,
                    context?.ActiveCampaignId,
                    proposal.Title,
                    proposal.DueAtUtc,
                    proposal.Note),
                cancellationToken);
            return Ok(reminder);
        }
        catch (ReminderValidationException exception)
        {
            ModelState.AddModelError(nameof(request.DueAtUtc), exception.Message);
            return ValidationProblem(ModelState);
        }
        catch (ReminderUnavailableException)
        {
            return PersistenceUnavailable();
        }
    }

    [HttpPost("{reminderId:guid}/complete")]
    [ProducesResponseType<ReminderSummary>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ReminderSummary>> Complete(Guid reminderId, CancellationToken cancellationToken = default)
    {
        try
        {
            var reminder = await reminderService.CompleteAsync(reminderId, cancellationToken);
            return reminder is null ? NotFound() : Ok(reminder);
        }
        catch (ReminderUnavailableException)
        {
            return PersistenceUnavailable();
        }
    }

    private ActionResult PersistenceUnavailable() => Problem(
        title: "Reminder persistence is unavailable",
        detail: "Reminders require the configured CRAB PostgreSQL store.",
        statusCode: StatusCodes.Status503ServiceUnavailable);
}
