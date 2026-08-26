using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Api.Evaluation;
using Crab.Contracts.Evaluation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.Api.Tests;

public sealed class DraftMeasurementApiTests
{
    [Fact]
    public async Task Benchmark_returns_safe_public_scenarios_without_canonical_reference_text()
    {
        var service = new StubDraftMeasurementService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/evaluation/drafting/benchmark");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var benchmark = await response.Content.ReadFromJsonAsync<DraftMeasurementBenchmark>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        });
        Assert.NotNull(benchmark);
        Assert.Equal("CRAB-DRAFT-v1", benchmark.Version);
        Assert.Equal(60, benchmark.StandardWordsPerMinute);
        Assert.Single(benchmark.Scenarios);
    }

    [Fact]
    public async Task Open_runs_returns_only_resumable_run_summaries()
    {
        var service = new StubDraftMeasurementService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/evaluation/drafting/runs/open");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var runs = await response.Content.ReadFromJsonAsync<IReadOnlyList<DraftMeasurementRunSummary>>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        });
        Assert.NotNull(runs);
        var run = Assert.Single(runs);
        Assert.Equal(DraftMeasurementRunStatus.InProgress, run.Status);
        Assert.Equal(1, run.CompletedScenarioCount);
        Assert.Equal(4, run.TotalScenarioCount);
    }

    [Fact]
    public async Task History_returns_safe_published_run_summaries()
    {
        var service = new StubDraftMeasurementService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/evaluation/drafting/runs/history");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var runs = await response.Content.ReadFromJsonAsync<IReadOnlyList<DraftMeasurementRunHistoryItem>>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        });
        var run = Assert.Single(runs!);
        Assert.Equal(DraftMeasurementRunStatus.Published, run.Status);
        Assert.Equal(82.1m, run.HumanReductionPercentage);
        Assert.Equal(4, run.CompletedScenarioCount);
    }

    [Fact]
    public async Task Record_condition_forwards_expected_version_and_server_timing_payload()
    {
        var service = new StubDraftMeasurementService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();
        var runId = Guid.NewGuid();
        var request = new DraftMeasurementConditionTimingRequest(
            DraftMeasurementCondition.Manual,
            5000,
            1200,
            0,
            false,
            false,
            [new DraftMeasurementFieldTiming("body", 1200)]);

        using var response = await client.PutAsJsonAsync($"/api/evaluation/drafting/runs/{runId}/scenarios/DRAFT-001/condition?expectedVersion=3", request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(3, service.ExpectedVersion);
        Assert.Equal(5000, service.LastTiming?.WallClockMilliseconds);
        Assert.Equal("DRAFT-001", service.ScenarioId);
    }

    [Fact]
    public async Task Discard_run_forwards_expected_version_and_returns_discarded_run()
    {
        var service = new StubDraftMeasurementService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();
        var runId = Guid.NewGuid();

        using var response = await client.DeleteAsync($"/api/evaluation/drafting/runs/{runId}?expectedVersion=3");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var run = await response.Content.ReadFromJsonAsync<DraftMeasurementRun>(new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        });
        Assert.NotNull(run);
        Assert.Equal(DraftMeasurementRunStatus.Discarded, run.Status);
        Assert.Equal(4, run.Version);
    }

    [Fact]
    public async Task Publish_synthetic_baseline_returns_a_supporting_non_human_benchmark()
    {
        var service = new StubDraftMeasurementService();
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();

        using var response = await client.PostAsync("/api/evaluation/drafting/publish-synthetic-baseline", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var baseline = await response.Content.ReadFromJsonAsync<DraftingSyntheticBaseline>();
        Assert.NotNull(baseline);
        Assert.Equal("CRAB-DRAFT-v1", baseline.MeasurementSetVersion);
        Assert.Equal(60, baseline.StandardWordsPerMinute);
        Assert.Contains("not human drafting-time evidence", baseline.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Record_condition_returns_conflict_when_another_tab_changed_the_run()
    {
        var service = new StubDraftMeasurementService { ThrowConcurrencyOnRecord = true };
        using var factory = CreateFactory(service);
        using var client = factory.CreateClient();
        var request = new DraftMeasurementConditionTimingRequest(
            DraftMeasurementCondition.Manual,
            5000,
            1200,
            0,
            false,
            false);

        using var response = await client.PutAsJsonAsync($"/api/evaluation/drafting/runs/{Guid.NewGuid()}/scenarios/DRAFT-001/condition?expectedVersion=3", request);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateFactory(StubDraftMeasurementService service) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDraftMeasurementService>();
                services.AddSingleton<IDraftMeasurementService>(service);
            }));

    private sealed class StubDraftMeasurementService : IDraftMeasurementService
    {
        private readonly DraftMeasurementBenchmark benchmark = new(
            "CRAB-DRAFT-v1",
            60,
            [new DraftMeasurementBenchmarkScenario(
                "DRAFT-001",
                "Synthetic email",
                "EmailDraft",
                "Synthetic context",
                [DraftMeasurementCondition.Manual, DraftMeasurementCondition.CrabAssisted],
                "Prepare",
                "Draft")],
            "Wall-clock is primary.");

        public int ExpectedVersion { get; private set; }

        public string? ScenarioId { get; private set; }

        public DraftMeasurementConditionTimingRequest? LastTiming { get; private set; }

        public bool ThrowConcurrencyOnRecord { get; set; }

        public Task<DraftMeasurementBenchmark> GetBenchmarkAsync(CancellationToken cancellationToken = default) => Task.FromResult(benchmark);

        public Task<IReadOnlyList<DraftMeasurementRunSummary>> GetOpenRunsAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DraftMeasurementRunSummary>>(
            [new DraftMeasurementRunSummary(
                Guid.NewGuid(),
                "CRAB-DRAFT-v1",
                "Internal evaluator",
                DraftMeasurementParticipantType.InternalEvaluator,
                DraftMeasurementCaptureMethod.BuiltInTimer,
                DraftMeasurementRunStatus.InProgress,
                DateTimeOffset.UtcNow,
                null,
                1,
                 4,
                 3)]);

        public Task<IReadOnlyList<DraftMeasurementRunHistoryItem>> GetHistoryAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<DraftMeasurementRunHistoryItem>>(
            [new DraftMeasurementRunHistoryItem(
                Guid.NewGuid(),
                "CRAB-DRAFT-v1",
                "Internal evaluator",
                DraftMeasurementParticipantType.InternalEvaluator,
                DraftMeasurementCaptureMethod.BuiltInTimer,
                DraftMeasurementRunStatus.Published,
                DateTimeOffset.UtcNow.AddMinutes(-5),
                DateTimeOffset.UtcNow.AddMinutes(-1),
                DateTimeOffset.UtcNow,
                4,
                4,
                82.1m,
                71.2m,
                51.4m,
                120_000,
                60)]);

        public Task<DraftMeasurementRun> CreateAsync(CreateDraftMeasurementRunRequest request, CancellationToken cancellationToken = default) => Task.FromResult(CreateRun());

        public Task<DraftMeasurementRun?> GetAsync(Guid runId, CancellationToken cancellationToken = default) => Task.FromResult<DraftMeasurementRun?>(CreateRun(runId));

        public Task<DraftMeasurementRun> RecordConditionAsync(Guid runId, string scenarioId, DraftMeasurementConditionTimingRequest request, int expectedVersion, CancellationToken cancellationToken = default)
        {
            if (ThrowConcurrencyOnRecord)
            {
                return Task.FromException<DraftMeasurementRun>(new DraftMeasurementConcurrencyException("This measurement run changed in another tab. Reload it before continuing."));
            }

            ExpectedVersion = expectedVersion;
            ScenarioId = scenarioId;
            LastTiming = request;
            return Task.FromResult(CreateRun(runId));
        }

        public Task<DraftMeasurementRun> PublishAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default) => Task.FromResult(CreateRun(runId));

        public Task<DraftMeasurementRun> DiscardAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateRun(runId) with { Status = DraftMeasurementRunStatus.Discarded, Version = expectedVersion + 1 });

        public Task<DraftingProductivitySummary> ImportAndPublishAsync(DraftingMeasurementSet measurementSet, CancellationToken cancellationToken = default) =>
            Task.FromResult(DraftingProductivityCalculator.Calculate(measurementSet));

        public Task<DraftingSyntheticBaseline> PublishSyntheticBaselineAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(new DraftingSyntheticBaseline(
                "CRAB-DRAFT-v1",
                60,
                [new DraftingSyntheticBaselineScenario("DRAFT-001", "Synthetic email", "EmailDraft", 60, 12_000)],
                12_000,
                "A fixed 60-WPM text-entry reference; not human drafting-time evidence."));

        private static DraftMeasurementRun CreateRun(Guid? id = null) => new(
            id ?? Guid.NewGuid(),
            "CRAB-DRAFT-v1",
            "Internal evaluator",
            DraftMeasurementParticipantType.InternalEvaluator,
            DraftMeasurementCaptureMethod.BuiltInTimer,
            60,
            DraftMeasurementRunStatus.InProgress,
            DateTimeOffset.UtcNow,
            null,
            null,
            3,
            [new DraftMeasurementScenarioResult("DRAFT-001", "Synthetic email", "EmailDraft", [DraftMeasurementCondition.Manual, DraftMeasurementCondition.CrabAssisted], null, null, false, null, null, 1000, null)],
            null,
            null,
            null,
            null,
            false,
            false);
    }
}
