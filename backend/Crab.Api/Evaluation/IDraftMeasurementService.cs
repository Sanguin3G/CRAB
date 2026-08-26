using Crab.Contracts.Evaluation;

namespace Crab.Api.Evaluation;

/// <summary>Owns repeatable drafting-measurement runs and explicit publication to the safe evaluation snapshot.</summary>
public interface IDraftMeasurementService
{
    Task<DraftMeasurementBenchmark> GetBenchmarkAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DraftMeasurementRunSummary>> GetOpenRunsAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DraftMeasurementRunHistoryItem>> GetHistoryAsync(CancellationToken cancellationToken = default);

    Task<DraftMeasurementRun> CreateAsync(CreateDraftMeasurementRunRequest request, CancellationToken cancellationToken = default);

    Task<DraftMeasurementRun?> GetAsync(Guid runId, CancellationToken cancellationToken = default);

    Task<DraftMeasurementRun> RecordConditionAsync(
        Guid runId,
        string scenarioId,
        DraftMeasurementConditionTimingRequest request,
        int expectedVersion,
        CancellationToken cancellationToken = default);

    Task<DraftMeasurementRun> PublishAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default);

    Task<DraftMeasurementRun> DiscardAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default);

    Task<DraftingProductivitySummary> ImportAndPublishAsync(DraftingMeasurementSet measurementSet, CancellationToken cancellationToken = default);

    Task<DraftingSyntheticBaseline> PublishSyntheticBaselineAsync(CancellationToken cancellationToken = default);
}

/// <summary>Raised for safe client-facing measurement validation failures.</summary>
public sealed class DraftMeasurementValidationException(string message) : Exception(message);

/// <summary>Raised when PostgreSQL-backed measurement persistence is unavailable.</summary>
public sealed class DraftMeasurementUnavailableException(string message) : Exception(message);

/// <summary>Raised when another tab or stale client attempts to update a measurement run.</summary>
public sealed class DraftMeasurementConcurrencyException(string message) : Exception(message);
