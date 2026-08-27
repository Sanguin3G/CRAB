using Crab.Api.Knowledge;
using Crab.Contracts.Knowledge;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

[ApiController]
[Route("api/knowledge")]
public sealed class KnowledgeController(IKnowledgeCatalog catalog) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<KnowledgeDocumentCatalogItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IReadOnlyList<KnowledgeDocumentCatalogItem>>> List(
        [FromQuery] string? query,
        [FromQuery] string? category,
        CancellationToken cancellationToken = default)
    {
        try
        {
            return Ok(await catalog.ListAsync(query, category, cancellationToken));
        }
        catch (KnowledgeCatalogUnavailableException exception)
        {
            return Problem(title: "Knowledge catalog unavailable", detail: exception.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    [HttpGet("{documentId:guid}")]
    [ProducesResponseType<KnowledgeDocumentCatalogItem>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<KnowledgeDocumentCatalogItem>> Get(Guid documentId, CancellationToken cancellationToken = default)
    {
        try
        {
            var document = await catalog.GetAsync(documentId, cancellationToken);
            return document is null ? NotFound() : Ok(document);
        }
        catch (KnowledgeCatalogUnavailableException exception)
        {
            return Problem(title: "Knowledge catalog unavailable", detail: exception.Message, statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
