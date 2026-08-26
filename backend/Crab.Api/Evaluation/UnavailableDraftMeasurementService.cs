using Crab.Contracts.Evaluation;

namespace Crab.Api.Evaluation;

/// <summary>Explicitly prevents browser measurement storage when the CRAB PostgreSQL store is disabled.</summary>
public sealed class UnavailableDraftMeasurementService : IDraftMeasurementService
{
    private static Task<T> Unavailable<T>() => Task.FromException<T>(
        new DraftMeasurementUnavailableException("Drafting measurement requires the configured CRAB PostgreSQL store."));

    public Task<DraftMeasurementBenchmark> GetBenchmarkAsync(CancellationToken cancellationToken = default) => Unavailable<DraftMeasurementBenchmark>();

    public Task<IReadOnlyList<DraftMeasurementRunSummary>> GetOpenRunsAsync(CancellationToken cancellationToken = default) => Unavailable<IReadOnlyList<DraftMeasurementRunSummary>>();

    public Task<IReadOnlyList<DraftMeasurementRunHistoryItem>> GetHistoryAsync(CancellationToken cancellationToken = default) => Unavailable<IReadOnlyList<DraftMeasurementRunHistoryItem>>();

    public Task<DraftMeasurementRun> CreateAsync(CreateDraftMeasurementRunRequest request, CancellationToken cancellationToken = default) => Unavailable<DraftMeasurementRun>();

    public Task<DraftMeasurementRun?> GetAsync(Guid runId, CancellationToken cancellationToken = default) => Unavailable<DraftMeasurementRun?>();

    public Task<DraftMeasurementRun> RecordConditionAsync(Guid runId, string scenarioId, DraftMeasurementConditionTimingRequest request, int expectedVersion, CancellationToken cancellationToken = default) => Unavailable<DraftMeasurementRun>();

    public Task<DraftMeasurementRun> PublishAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default) => Unavailable<DraftMeasurementRun>();

    public Task<DraftMeasurementRun> DiscardAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default) => Unavailable<DraftMeasurementRun>();

    public Task<DraftingProductivitySummary> ImportAndPublishAsync(DraftingMeasurementSet measurementSet, CancellationToken cancellationToken = default) => Unavailable<DraftingProductivitySummary>();

    public Task<DraftingSyntheticBaseline> PublishSyntheticBaselineAsync(CancellationToken cancellationToken = default) => Unavailable<DraftingSyntheticBaseline>();
}
