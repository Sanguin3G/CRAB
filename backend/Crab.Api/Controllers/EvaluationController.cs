using Crab.Api.Evaluation;
using Crab.Contracts.Evaluation;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/evaluation")]
public sealed class EvaluationController(IEvaluationReportReader reportReader) : ControllerBase
{
    /// <summary>Returns the latest complete developer-published CRAB evaluation report.</summary>
    [HttpGet("report")]
    [ProducesResponseType<EvaluationReport>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EvaluationReport>> GetLatest(CancellationToken cancellationToken = default)
    {
        var report = await reportReader.GetLatestAsync(cancellationToken);
        return report is null
            ? Problem(
                title: "No completed evaluation report is available",
                detail: "Run the explicit CRAB evaluation command to publish a completed report.",
                statusCode: StatusCodes.Status404NotFound)
            : Ok(report);
    }
}
