using Crab.Api.AI;
using Crab.Contracts.AI;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/chat")]
public sealed class ChatController(ICrabAgentService agentService) : ControllerBase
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

        return Ok(await agentService.SendAsync(request!, cancellationToken));
    }
}
