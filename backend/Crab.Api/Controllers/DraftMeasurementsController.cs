using Crab.Api.Evaluation;
using Crab.Contracts.Evaluation;
using Microsoft.AspNetCore.Mvc;

namespace Crab.Api.Controllers;

/// <summary>Developer-facing, explicit drafting productivity measurement operations. These endpoints never invoke Gemini themselves.</summary>
[ApiController]
[Route("api/evaluation/drafting")]
public sealed class DraftMeasurementsController(IDraftMeasurementService measurementService) : ControllerBase
{
    /// <summary>Gets the public CRAB-DRAFT benchmark definition without canonical reference text.</summary>
    [HttpGet("benchmark")]
    [ProducesResponseType<DraftMeasurementBenchmark>(StatusCodes.Status200OK)]
    public async Task<ActionResult<DraftMeasurementBenchmark>> GetBenchmark(CancellationToken cancellationToken = default) =>
        await ExecuteAsync(() => measurementService.GetBenchmarkAsync(cancellationToken));

    /// <summary>Lists unfinished or complete-but-unpublished runs that can be resumed safely between conditions.</summary>
    [HttpGet("runs/open")]
    [ProducesResponseType<IReadOnlyList<DraftMeasurementRunSummary>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DraftMeasurementRunSummary>>> GetOpenRuns(CancellationToken cancellationToken = default) =>
        await ExecuteAsync(() => measurementService.GetOpenRunsAsync(cancellationToken));

    /// <summary>Lists published drafting measurements retained as safe historical summaries.</summary>
    [HttpGet("runs/history")]
    [ProducesResponseType<IReadOnlyList<DraftMeasurementRunHistoryItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DraftMeasurementRunHistoryItem>>> GetHistory(CancellationToken cancellationToken = default) =>
        await ExecuteAsync(() => measurementService.GetHistoryAsync(cancellationToken));

    /// <summary>Creates a repeatable mutable timing run for one participant.</summary>
    [HttpPost("runs")]
    [ProducesResponseType<DraftMeasurementRun>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DraftMeasurementRun>> CreateRun(
        [FromBody] CreateDraftMeasurementRunRequest? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return ValidationProblem(detail: "A drafting measurement run request is required.");
        }

        try
        {
            var run = await measurementService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetRun), new { runId = run.Id }, run);
        }
        catch (DraftMeasurementValidationException exception)
        {
            ModelState.AddModelError("measurement", exception.Message);
            return ValidationProblem(ModelState);
        }
        catch (DraftMeasurementUnavailableException)
        {
            return PersistenceUnavailable();
        }
    }

    /// <summary>Gets one resumable measurement run.</summary>
    [HttpGet("runs/{runId:guid}")]
    [ProducesResponseType<DraftMeasurementRun>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DraftMeasurementRun>> GetRun(Guid runId, CancellationToken cancellationToken = default)
    {
        try
        {
            var run = await measurementService.GetAsync(runId, cancellationToken);
            return run is null ? NotFound() : Ok(run);
        }
        catch (DraftMeasurementUnavailableException)
        {
            return PersistenceUnavailable();
        }
    }

    /// <summary>Records aggregate timing for one prescribed manual or CRAB-assisted scenario condition.</summary>
    [HttpPut("runs/{runId:guid}/scenarios/{scenarioId}/condition")]
    [ProducesResponseType<DraftMeasurementRun>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DraftMeasurementRun>> RecordCondition(
        Guid runId,
        string scenarioId,
        [FromQuery] int expectedVersion,
        [FromBody] DraftMeasurementConditionTimingRequest? request,
        CancellationToken cancellationToken = default) =>
        await ExecuteAsync(() => measurementService.RecordConditionAsync(runId, scenarioId, request ?? throw new DraftMeasurementValidationException("A timing result is required."), expectedVersion, cancellationToken));

    /// <summary>Publishes a complete valid run to the latest completed CRAB evaluation report without executing Gemini.</summary>
    [HttpPost("runs/{runId:guid}/publish")]
    [ProducesResponseType<DraftMeasurementRun>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DraftMeasurementRun>> Publish(
        Guid runId,
        [FromQuery] int expectedVersion,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => measurementService.PublishAsync(runId, expectedVersion, cancellationToken));

    /// <summary>Discards an unfinished or invalid run without touching completed evaluation evidence.</summary>
    [HttpDelete("runs/{runId:guid}")]
    [ProducesResponseType<DraftMeasurementRun>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<DraftMeasurementRun>> Discard(
        Guid runId,
        [FromQuery] int expectedVersion,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => measurementService.DiscardAsync(runId, expectedVersion, cancellationToken));

    /// <summary>CLI fallback: validates a source file payload and publishes it through the same API publisher as the interactive runner.</summary>
    [HttpPost("import-and-publish")]
    [ProducesResponseType<DraftingProductivitySummary>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public Task<ActionResult<DraftingProductivitySummary>> ImportAndPublish(
        [FromBody] DraftingMeasurementSet? measurementSet,
        CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => measurementService.ImportAndPublishAsync(measurementSet ?? throw new DraftMeasurementValidationException("A drafting measurement set is required."), cancellationToken));

    /// <summary>Publishes the deterministic CRAB-DRAFT 60-WPM baseline without representing it as human productivity evidence.</summary>
    [HttpPost("publish-synthetic-baseline")]
    [ProducesResponseType<DraftingSyntheticBaseline>(StatusCodes.Status200OK)]
    public Task<ActionResult<DraftingSyntheticBaseline>> PublishSyntheticBaseline(CancellationToken cancellationToken = default) =>
        ExecuteAsync(() => measurementService.PublishSyntheticBaselineAsync(cancellationToken));

    private async Task<ActionResult<T>> ExecuteAsync<T>(Func<Task<T>> operation)
    {
        try
        {
            return Ok(await operation());
        }
        catch (DraftMeasurementValidationException exception)
        {
            ModelState.AddModelError("measurement", exception.Message);
            return ValidationProblem(ModelState);
        }
        catch (DraftMeasurementConcurrencyException exception)
        {
            return Problem(title: "Drafting measurement changed", detail: exception.Message, statusCode: StatusCodes.Status409Conflict);
        }
        catch (DraftMeasurementUnavailableException)
        {
            return PersistenceUnavailable();
        }
    }

    private ActionResult PersistenceUnavailable() => Problem(
        title: "Drafting measurement persistence is unavailable",
        detail: "Drafting measurement requires the configured CRAB PostgreSQL store.",
        statusCode: StatusCodes.Status503ServiceUnavailable);
}
