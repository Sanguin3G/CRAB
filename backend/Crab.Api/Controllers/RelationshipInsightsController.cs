using Crab.Api.Insights;
using Crab.Contracts.Insights;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/relationship-insights")]
public sealed class RelationshipInsightsController(RelationshipInsightsService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<RelationshipInsightsSummary>(StatusCodes.Status200OK)]
    public Task<RelationshipInsightsSummary> Get(CancellationToken cancellationToken = default) =>
        service.GetAsync(cancellationToken);
}
