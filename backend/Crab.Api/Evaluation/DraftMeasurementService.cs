using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Api.AI;
using Crab.Api.Persistence;
using Crab.Contracts.Evaluation;
using Microsoft.EntityFrameworkCore;

namespace Crab.Api.Evaluation;

/// <summary>Persists aggregate timing evidence, recalculates every metric server-side, and publishes only a complete valid run.</summary>
public sealed class DraftMeasurementService(
    IDbContextFactory<CrabAiDbContext> contextFactory,
    DraftMeasurementBenchmarkProvider benchmarkProvider,
    IEvaluationReportPublisher publisher,
    IAiAuditStore auditStore,
    TimeProvider timeProvider) : IDraftMeasurementService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public Task<DraftMeasurementBenchmark> GetBenchmarkAsync(CancellationToken cancellationToken = default) =>
        benchmarkProvider.GetAsync(cancellationToken);

    public async Task<IReadOnlyList<DraftMeasurementRunSummary>> GetOpenRunsAsync(CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.DraftMeasurementRuns
            .AsNoTracking()
            .Include(item => item.Scenarios)
            .Where(item => item.Status == DraftMeasurementRunStatus.InProgress || item.Status == DraftMeasurementRunStatus.Complete)
            .OrderByDescending(item => item.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return entities
            .Select(entity =>
            {
                var mapped = Map(entity, source);
                return new DraftMeasurementRunSummary(
                    entity.Id,
                    entity.BenchmarkVersion,
                    entity.ParticipantLabel,
                    entity.ParticipantType,
                    entity.CaptureMethod,
                    entity.Status,
                    entity.CreatedAtUtc,
                    entity.CompletedAtUtc,
                    mapped.Scenarios.Count(item => item.IsComplete),
                    source.Scenarios.Count,
                    entity.Version,
                    mapped.HasManualPaste,
                    mapped.HasInterruptions);
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<DraftMeasurementRunHistoryItem>> GetHistoryAsync(CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entities = await db.DraftMeasurementRuns
            .AsNoTracking()
            .Include(item => item.Scenarios)
            .Where(item => item.Status == DraftMeasurementRunStatus.Published)
            .OrderByDescending(item => item.PublishedAtUtc ?? item.CompletedAtUtc ?? item.CreatedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);

        return entities.Select(entity =>
        {
            var mapped = Map(entity, source);
            return new DraftMeasurementRunHistoryItem(
                entity.Id,
                entity.BenchmarkVersion,
                entity.ParticipantLabel,
                entity.ParticipantType,
                entity.CaptureMethod,
                entity.Status,
                entity.CreatedAtUtc,
                entity.CompletedAtUtc,
                entity.PublishedAtUtc,
                mapped.Scenarios.Count(item => item.IsComplete),
                source.Scenarios.Count,
                mapped.HumanReductionPercentage,
                mapped.ActiveEditingReductionPercentage,
                mapped.SyntheticReductionPercentage,
                mapped.SyntheticTypingMilliseconds,
                entity.StandardWordsPerMinute);
        }).ToArray();
    }

    public async Task<DraftMeasurementRun> CreateAsync(
        CreateDraftMeasurementRunRequest request,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.ParticipantLabel))
        {
            throw new DraftMeasurementValidationException("Participant label is required.");
        }

        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var entity = new DraftMeasurementRunEntity
        {
            Id = Guid.NewGuid(),
            BenchmarkVersion = source.MeasurementSetVersion,
            ParticipantLabel = request.ParticipantLabel.Trim(),
            ParticipantAlias = TrimOrNull(request.ParticipantAlias),
            ParticipantType = request.ParticipantType,
            CaptureMethod = request.CaptureMethod,
            StandardWordsPerMinute = source.StandardWordsPerMinute,
            Status = DraftMeasurementRunStatus.InProgress,
            CreatedAtUtc = now,
            Version = 1
        };

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        db.DraftMeasurementRuns.Add(entity);
        await db.SaveChangesAsync(cancellationToken);
        await RecordAuditAsync(entity.Id, "draft_measurement_started", entity.BenchmarkVersion, cancellationToken);
        return Map(entity, source);
    }

    public async Task<DraftMeasurementRun?> GetAsync(Guid runId, CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await FindAsync(db, runId, cancellationToken);
        return entity is null ? null : Map(entity, source);
    }

    public async Task<DraftMeasurementRun> RecordConditionAsync(
        Guid runId,
        string scenarioId,
        DraftMeasurementConditionTimingRequest request,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        var scenario = FindScenario(source, scenarioId);
        ValidateConditionTiming(request, scenario, expectedVersion);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await FindAsync(db, runId, cancellationToken)
            ?? throw new DraftMeasurementValidationException("Drafting measurement run was not found.");
        EnsureWritable(entity, expectedVersion);
        EnsureExpectedCondition(entity, scenario, request.Condition);

        var stored = entity.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenario.ScenarioId, StringComparison.OrdinalIgnoreCase));
        if (stored is null)
        {
            stored = new DraftScenarioMeasurementEntity
            {
                Id = Guid.NewGuid(),
                RunId = entity.Id,
                ScenarioId = scenario.ScenarioId
            };
            entity.Scenarios.Add(stored);
            db.DraftScenarioMeasurements.Add(stored);
        }

        if (request.Condition == DraftMeasurementCondition.Manual)
        {
            stored.ManualTimingJson = JsonSerializer.Serialize(request, SerializerOptions);
        }
        else
        {
            stored.CrabTimingJson = JsonSerializer.Serialize(request, SerializerOptions);
        }

        var previousStatus = entity.Status;
        entity.Version++;
        UpdateCompletion(entity, source);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DraftMeasurementConcurrencyException("This measurement run changed in another tab. Reload it before continuing.");
        }
        if (previousStatus != DraftMeasurementRunStatus.Complete && entity.Status == DraftMeasurementRunStatus.Complete)
        {
            await RecordAuditAsync(entity.Id, "draft_measurement_completed", scenario.ScenarioId, cancellationToken);
        }
        return Map(entity, source);
    }

    public async Task<DraftMeasurementRun> PublishAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await FindAsync(db, runId, cancellationToken)
            ?? throw new DraftMeasurementValidationException("Drafting measurement run was not found.");
        EnsureWritable(entity, expectedVersion);
        UpdateCompletion(entity, source);
        if (entity.Status != DraftMeasurementRunStatus.Complete)
        {
            throw new DraftMeasurementValidationException("All official scenarios require valid manual and CRAB-assisted timings before publication.");
        }

        var mapped = Map(entity, source);
        if (mapped.HasManualPaste)
        {
            throw new DraftMeasurementValidationException("A manual-condition paste was detected. Restart that scenario before publishing a standard measurement.");
        }

        if (mapped.HasInterruptions)
        {
            throw new DraftMeasurementValidationException("An interruption was detected. Restart the affected scenario before publishing a standard measurement.");
        }

        var summary = BuildProductivitySummary(entity, source);
        await publisher.PublishDraftingProductivityAsync(summary, cancellationToken);

        entity.Status = DraftMeasurementRunStatus.Published;
        entity.PublishedAtUtc = timeProvider.GetUtcNow();
        entity.Version++;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DraftMeasurementConcurrencyException("This measurement run changed in another tab. Reload it before continuing.");
        }
        await RecordAuditAsync(entity.Id, "draft_measurement_published", entity.BenchmarkVersion, cancellationToken);
        return Map(entity, source);
    }

    public async Task<DraftMeasurementRun> DiscardAsync(Guid runId, int expectedVersion, CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var entity = await FindAsync(db, runId, cancellationToken)
            ?? throw new DraftMeasurementValidationException("Drafting measurement run was not found.");
        EnsureWritable(entity, expectedVersion);

        entity.Status = DraftMeasurementRunStatus.Discarded;
        entity.Version++;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DraftMeasurementConcurrencyException("This measurement run changed in another tab. Reload it before continuing.");
        }
        await RecordAuditAsync(entity.Id, "draft_measurement_discarded", entity.BenchmarkVersion, cancellationToken);
        return Map(entity, source);
    }

    public async Task<DraftingProductivitySummary> ImportAndPublishAsync(
        DraftingMeasurementSet measurementSet,
        CancellationToken cancellationToken = default)
    {
        var summary = DraftingProductivityCalculator.Calculate(measurementSet);
        await publisher.PublishDraftingProductivityAsync(summary, cancellationToken);
        return summary;
    }

    public async Task<DraftingSyntheticBaseline> PublishSyntheticBaselineAsync(CancellationToken cancellationToken = default)
    {
        var source = await benchmarkProvider.GetSourceAsync(cancellationToken);
        var scenarios = source.Scenarios.Select(scenario =>
        {
            var characterCount = scenario.CanonicalReference.Length;
            return new DraftingSyntheticBaselineScenario(
                scenario.ScenarioId,
                scenario.Title,
                scenario.ArtifactType,
                characterCount,
                DraftMeasurementCalculator.CalculateSyntheticTypingMilliseconds(characterCount, source.StandardWordsPerMinute));
        }).ToArray();
        var baseline = new DraftingSyntheticBaseline(
            source.MeasurementSetVersion,
            source.StandardWordsPerMinute,
            scenarios,
            scenarios.Sum(scenario => scenario.SyntheticTypingMilliseconds),
            "A fixed 60-WPM text-entry reference calculated from locked CRAB-DRAFT-v1 canonical text. It is not human drafting-time evidence and does not measure CRAB-assisted reduction.");

        await publisher.PublishDraftingSyntheticBaselineAsync(baseline, cancellationToken);
        return baseline;
    }

    private static async Task<DraftMeasurementRunEntity?> FindAsync(
        CrabAiDbContext db,
        Guid runId,
        CancellationToken cancellationToken) =>
        await db.DraftMeasurementRuns.Include(item => item.Scenarios)
            .SingleOrDefaultAsync(item => item.Id == runId, cancellationToken);

    private static DraftMeasurementScenarioSource FindScenario(DraftMeasurementBenchmarkSource source, string scenarioId) =>
        source.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenarioId, StringComparison.OrdinalIgnoreCase))
        ?? throw new DraftMeasurementValidationException("Drafting scenario was not found in the active benchmark.");

    private static void ValidateConditionTiming(
        DraftMeasurementConditionTimingRequest request,
        DraftMeasurementScenarioSource scenario,
        int expectedVersion)
    {
        if (expectedVersion < 1 || request.WallClockMilliseconds <= 0 || request.OffPageMilliseconds < 0 ||
            request.ActiveEditingMilliseconds is < 0 || request.AiGenerationMilliseconds is < 0)
        {
            throw new DraftMeasurementValidationException("Timing values must be non-negative and wall-clock time must be positive.");
        }

        if (!scenario.ConditionOrder.Contains(request.Condition) ||
            (request.Condition == DraftMeasurementCondition.Manual && request.AiGenerationMilliseconds is not null))
        {
            throw new DraftMeasurementValidationException("The submitted timing condition is not valid for this scenario.");
        }

        var timings = request.FieldTimings ?? [];
        if (timings.Count > 12 || timings.Any(item => string.IsNullOrWhiteSpace(item.Field) || item.Field.Length > 64 || item.ActiveMilliseconds < 0))
        {
            throw new DraftMeasurementValidationException("Field timings must contain only named aggregate non-negative durations.");
        }
    }

    private static void EnsureWritable(DraftMeasurementRunEntity entity, int expectedVersion)
    {
        if (entity.Status is DraftMeasurementRunStatus.Published or DraftMeasurementRunStatus.Discarded)
        {
            throw new DraftMeasurementValidationException("This measurement run is no longer editable.");
        }

        if (entity.Version != expectedVersion)
        {
            throw new DraftMeasurementConcurrencyException("This measurement run changed in another tab. Reload it before continuing.");
        }
    }

    private static void EnsureExpectedCondition(
        DraftMeasurementRunEntity entity,
        DraftMeasurementScenarioSource scenario,
        DraftMeasurementCondition condition)
    {
        var stored = entity.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenario.ScenarioId, StringComparison.OrdinalIgnoreCase));
        var manual = Deserialize(stored?.ManualTimingJson);
        var crab = Deserialize(stored?.CrabTimingJson);
        var conditionIndex = Array.IndexOf(scenario.ConditionOrder.ToArray(), condition);
        for (var index = 0; index < conditionIndex; index++)
        {
            var prior = scenario.ConditionOrder[index] == DraftMeasurementCondition.Manual ? manual : crab;
            if (prior is null)
            {
                throw new DraftMeasurementValidationException("Record the prescribed previous condition before this one to preserve the benchmark order.");
            }
        }
    }

    private void UpdateCompletion(DraftMeasurementRunEntity entity, DraftMeasurementBenchmarkSource source)
    {
        var complete = source.Scenarios.All(scenario =>
        {
            var stored = entity.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenario.ScenarioId, StringComparison.OrdinalIgnoreCase));
            var manual = Deserialize(stored?.ManualTimingJson);
            var crab = Deserialize(stored?.CrabTimingJson);
            return manual is { WallClockMilliseconds: > 0 } && crab is { WallClockMilliseconds: > 0 } &&
                   (entity.CaptureMethod == DraftMeasurementCaptureMethod.ManualEntry || crab.AiGenerationMilliseconds is > 0);
        });

        entity.Status = complete ? DraftMeasurementRunStatus.Complete : DraftMeasurementRunStatus.InProgress;
        entity.CompletedAtUtc = complete ? timeProvider.GetUtcNow() : null;
    }

    private static DraftMeasurementRun Map(DraftMeasurementRunEntity entity, DraftMeasurementBenchmarkSource source)
    {
        var scenarios = source.Scenarios.Select(scenario =>
        {
            var stored = entity.Scenarios.SingleOrDefault(item => string.Equals(item.ScenarioId, scenario.ScenarioId, StringComparison.OrdinalIgnoreCase));
            var manual = Deserialize(stored?.ManualTimingJson);
            var crab = Deserialize(stored?.CrabTimingJson);
            var complete = manual is { WallClockMilliseconds: > 0 } && crab is { WallClockMilliseconds: > 0 } &&
                           (entity.CaptureMethod == DraftMeasurementCaptureMethod.ManualEntry || crab.AiGenerationMilliseconds is > 0);
            var synthetic = DraftMeasurementCalculator.CalculateSyntheticTypingMilliseconds(scenario.CanonicalReference.Length, entity.StandardWordsPerMinute);
            return new DraftMeasurementScenarioResult(
                scenario.ScenarioId,
                scenario.Title,
                scenario.ArtifactType,
                scenario.ConditionOrder,
                manual,
                crab,
                complete,
                complete ? DraftMeasurementCalculator.CalculateReductionPercentage(manual!.WallClockMilliseconds, crab!.WallClockMilliseconds + (crab.AiGenerationMilliseconds ?? 0)) : null,
                manual?.ActiveEditingMilliseconds is > 0 && crab?.ActiveEditingMilliseconds is not null
                    ? DraftMeasurementCalculator.CalculateReductionPercentage(manual.ActiveEditingMilliseconds.Value, crab.ActiveEditingMilliseconds.Value)
                    : null,
                synthetic,
                complete ? DraftMeasurementCalculator.CalculateReductionPercentage(synthetic, crab!.WallClockMilliseconds + (crab.AiGenerationMilliseconds ?? 0)) : null);
        }).ToArray();

        var completeScenarios = scenarios.Where(item => item.IsComplete).ToArray();
        var manualTotal = completeScenarios.Sum(item => item.Manual!.WallClockMilliseconds);
        var crabTotal = completeScenarios.Sum(item => item.CrabAssisted!.WallClockMilliseconds + (item.CrabAssisted.AiGenerationMilliseconds ?? 0));
        var manualActiveTotal = completeScenarios.Where(item => item.Manual!.ActiveEditingMilliseconds is not null).Sum(item => item.Manual!.ActiveEditingMilliseconds ?? 0);
        var crabActiveTotal = completeScenarios.Where(item => item.CrabAssisted!.ActiveEditingMilliseconds is not null).Sum(item => item.CrabAssisted!.ActiveEditingMilliseconds ?? 0);
        var syntheticTotal = scenarios.Sum(item => item.SyntheticTypingMilliseconds ?? 0);
        var hasActiveMetrics = completeScenarios.Length == scenarios.Length &&
                               completeScenarios.All(item => item.Manual!.ActiveEditingMilliseconds is not null && item.CrabAssisted!.ActiveEditingMilliseconds is not null) &&
                               manualActiveTotal > 0;
        var hasManualPaste = scenarios.Any(item => item.Manual?.PasteDetected == true);
        var hasInterruptions = scenarios.Any(item => item.Manual?.Interrupted == true || item.CrabAssisted?.Interrupted == true);

        return new DraftMeasurementRun(
            entity.Id,
            entity.BenchmarkVersion,
            entity.ParticipantLabel,
            entity.ParticipantType,
            entity.CaptureMethod,
            entity.StandardWordsPerMinute,
            entity.Status,
            entity.CreatedAtUtc,
            entity.CompletedAtUtc,
            entity.PublishedAtUtc,
            entity.Version,
            scenarios,
            completeScenarios.Length == scenarios.Length ? DraftMeasurementCalculator.CalculateReductionPercentage(manualTotal, crabTotal) : null,
            hasActiveMetrics ? DraftMeasurementCalculator.CalculateReductionPercentage(manualActiveTotal, crabActiveTotal) : null,
            completeScenarios.Length == scenarios.Length ? syntheticTotal : null,
            completeScenarios.Length == scenarios.Length ? DraftMeasurementCalculator.CalculateReductionPercentage(syntheticTotal, crabTotal) : null,
            hasInterruptions,
            hasManualPaste,
            entity.Status == DraftMeasurementRunStatus.Complete && (hasManualPaste || hasInterruptions)
                ? "Review the paste/interruption flags before publishing."
                : null);
    }

    private static DraftingProductivitySummary BuildProductivitySummary(DraftMeasurementRunEntity entity, DraftMeasurementBenchmarkSource source)
    {
        var mapped = Map(entity, source);
        var measurements = mapped.Scenarios.Select(item => new DraftingMeasurement(
            item.Title,
            item.ArtifactType,
            Seconds(item.Manual!.WallClockMilliseconds),
            Seconds(item.CrabAssisted!.AiGenerationMilliseconds ?? 0),
            Seconds(item.CrabAssisted.WallClockMilliseconds),
            entity.ParticipantType.ToString(),
            ScenarioId: item.ScenarioId,
            MeasurementType: "Internal single-user demonstration measurement",
            MeasuredAtUtc: entity.CompletedAtUtc,
            ManualMilliseconds: item.Manual.WallClockMilliseconds,
            CrabGenerateMilliseconds: item.CrabAssisted.AiGenerationMilliseconds ?? 0,
            CrabEditMilliseconds: item.CrabAssisted.WallClockMilliseconds,
            ManualActiveMilliseconds: item.Manual.ActiveEditingMilliseconds,
            CrabActiveMilliseconds: item.CrabAssisted.ActiveEditingMilliseconds,
            SyntheticTypingMilliseconds: item.SyntheticTypingMilliseconds,
            ActiveEditingReductionPercentage: item.ActiveEditingReductionPercentage,
            SyntheticReductionPercentage: item.SyntheticReductionPercentage,
            Interrupted: item.Manual.Interrupted || item.CrabAssisted.Interrupted,
            ManualPasteDetected: item.Manual.PasteDetected)).ToArray();
        var set = new DraftingMeasurementSet(
            entity.BenchmarkVersion,
            entity.ParticipantLabel,
            "Internal single-user demonstration measurement",
            source.Scenarios.Select(item => new DraftingMeasurementScenario(item.ScenarioId, item.Title, item.ArtifactType, item.Context)).ToArray(),
            measurements,
            "Formal validation with three Relationship Managers remains future pilot validation.",
            1,
            entity.ParticipantType == DraftMeasurementParticipantType.RelationshipManager ? "Relationship Manager" : "Project evaluator / developer");
        return DraftingProductivityCalculator.Calculate(set) with
        {
            ActiveEditingReductionPercentage = mapped.ActiveEditingReductionPercentage,
            SyntheticTypingMilliseconds = mapped.SyntheticTypingMilliseconds,
            SyntheticReductionPercentage = mapped.SyntheticReductionPercentage,
            StandardWordsPerMinute = entity.StandardWordsPerMinute,
            CaptureMethod = entity.CaptureMethod.ToString()
        };
    }

    private static DraftMeasurementConditionTimingRequest? Deserialize(string? json) => string.IsNullOrWhiteSpace(json)
        ? null
        : JsonSerializer.Deserialize<DraftMeasurementConditionTimingRequest>(json, SerializerOptions);

    private static string? TrimOrNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static int Seconds(long milliseconds) => (int)Math.Round(milliseconds / 1000d, MidpointRounding.AwayFromZero);

    private Task RecordAuditAsync(Guid runId, string eventType, string referenceId, CancellationToken cancellationToken) =>
        auditStore.RecordAsync(
            new AiAuditEvent(
                runId,
                eventType,
                timeProvider.GetUtcNow(),
                Provider: "CRAB",
                ToolName: "drafting_measurement",
                ReferenceId: referenceId),
            cancellationToken);
}
