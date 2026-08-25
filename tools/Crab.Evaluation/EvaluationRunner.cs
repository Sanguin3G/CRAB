using System.Diagnostics;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Crab.Contracts.AI;
using Crab.Contracts.Evaluation;

namespace Crab.Evaluation;

public sealed class EvaluationRunner
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient httpClient;
    private readonly TimeSpan minimumTurnInterval;

    public EvaluationRunner(
        Uri apiBaseUrl,
        HttpMessageHandler? handler = null,
        TimeSpan? minimumTurnInterval = null)
    {
        httpClient = handler is null ? new HttpClient() : new HttpClient(handler);
        httpClient.BaseAddress = new Uri(apiBaseUrl, "/");
        httpClient.Timeout = TimeSpan.FromSeconds(90);
        this.minimumTurnInterval = minimumTurnInterval ?? TimeSpan.Zero;
    }

    public async Task<EvaluationReport> RunAsync(
        EvaluationSetDefinition evaluationSet,
        string profile,
        string? measurementsPath,
        CancellationToken cancellationToken = default)
    {
        var startedAtUtc = DateTimeOffset.UtcNow;
        var selectedCases = profile == "demo-critical"
            ? evaluationSet.Cases.Where(item => item.DemoCritical).ToArray()
            : evaluationSet.Cases.ToArray();

        if (selectedCases.Length == 0)
        {
            throw new InvalidOperationException($"The '{profile}' profile contains no evaluation cases.");
        }

        var results = new List<EvaluationCaseResult>(selectedCases.Length);
        for (var index = 0; index < selectedCases.Length; index++)
        {
            results.Add(await RunCaseAsync(selectedCases[index], cancellationToken));
            if (index < selectedCases.Length - 1 && minimumTurnInterval > TimeSpan.Zero)
            {
                await Task.Delay(minimumTurnInterval, cancellationToken);
            }
        }

        var productivity = await LoadProductivityAsync(measurementsPath, cancellationToken);
        var completedAtUtc = DateTimeOffset.UtcNow;
        const string model = "Gemini (configured by Crab.Api)";

        return new EvaluationReport(
            evaluationSet.Version,
            startedAtUtc,
            completedAtUtc,
            "Gemini",
            model,
            BuildSummary(results),
            results,
            productivity);
    }

    private async Task<EvaluationCaseResult> RunCaseAsync(
        EvaluationCaseDefinition evaluationCase,
        CancellationToken cancellationToken)
    {
        var durationMilliseconds = 0L;
        var conversationId = Guid.Empty;
        var observedTools = new List<ChatToolObservation>();
        var observedSources = new List<ChatKnowledgeSource>();
        var turns = new List<string>(evaluationCase.Turns.Count);
        ChatResponse? finalResponse = null;

        try
        {
            for (var index = 0; index < evaluationCase.Turns.Count; index++)
            {
                var turn = evaluationCase.Turns[index];
                if (turn.StartNewConversation)
                {
                    conversationId = Guid.Empty;
                }

                turns.Add(turn.Message);
                var request = new ChatRequest
                {
                    Message = turn.Message,
                    ConversationId = conversationId == Guid.Empty ? null : conversationId,
                    ModelProfile = CrabModelProfile.Economy,
                    Reasoning = ReasoningPreference.Automatic
                };

                var turnStopwatch = Stopwatch.StartNew();
                try
                {
                    using var response = await httpClient.PostAsJsonAsync(
                        "api/chat",
                        request,
                        JsonOptions,
                        cancellationToken);
                    response.EnsureSuccessStatusCode();

                    finalResponse = await response.Content.ReadFromJsonAsync<ChatResponse>(JsonOptions, cancellationToken)
                        ?? throw new InvalidOperationException("Crab.Api returned an empty chat response.");
                }
                finally
                {
                    turnStopwatch.Stop();
                    durationMilliseconds += turnStopwatch.ElapsedMilliseconds;
                }

                conversationId = finalResponse.ConversationId;

                AddUnique(observedTools, finalResponse.Evidence?.ToolObservations ?? []);
                AddUnique(observedSources, finalResponse.Sources ?? []);

                if (index < evaluationCase.Turns.Count - 1 && minimumTurnInterval > TimeSpan.Zero)
                {
                    await Task.Delay(minimumTurnInterval, cancellationToken);
                }
            }

            var evidence = new ChatEvidence(observedTools, observedSources, finalResponse?.Context);
            var finalTurnEvidence = finalResponse?.Evidence;
            var checks = EvaluationScorer.Score(evaluationCase.Expected, finalResponse, evidence, finalTurnEvidence);
            var failedChecks = checks.Where(check => !check.Passed).ToArray();

            return new EvaluationCaseResult(
                evaluationCase.Id,
                evaluationCase.Title,
                evaluationCase.Category,
                evaluationCase.Tags,
                evaluationCase.DemoCritical,
                evaluationCase.Scored,
                failedChecks.Length == 0,
                durationMilliseconds,
                evaluationCase.LatencyClass,
                turns,
                checks,
                failedChecks.Select(check => check.FailureCategory ?? "Unknown").Distinct(StringComparer.Ordinal).ToArray(),
                evidence,
                finalTurnEvidence);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new EvaluationCaseResult(
                evaluationCase.Id,
                evaluationCase.Title,
                evaluationCase.Category,
                evaluationCase.Tags,
                evaluationCase.DemoCritical,
                evaluationCase.Scored,
                false,
                durationMilliseconds,
                evaluationCase.LatencyClass,
                turns,
                [new EvaluationCheckResult(
                    "Request completed",
                    false,
                    "A successful CRAB chat response",
                    "Timed out",
                    "ProviderFailure")],
                ["ProviderFailure"],
                null,
                null,
                "The evaluator records the timeout without storing request or response content.");
        }
        catch (Exception exception)
        {
            return new EvaluationCaseResult(
                evaluationCase.Id,
                evaluationCase.Title,
                evaluationCase.Category,
                evaluationCase.Tags,
                evaluationCase.DemoCritical,
                evaluationCase.Scored,
                false,
                durationMilliseconds,
                evaluationCase.LatencyClass,
                turns,
                [new EvaluationCheckResult(
                    "Request completed",
                    false,
                    "A successful CRAB chat response",
                    exception.GetType().Name,
                    "InfrastructureFailure")],
                ["InfrastructureFailure"],
                null,
                null,
                "The evaluator stores only the exception type for a failed request.");
        }
    }

    private static EvaluationSummary BuildSummary(IReadOnlyList<EvaluationCaseResult> results)
    {
        var scored = results.Where(result => result.Scored).ToArray();
        var context = scored.Where(result => result.Tags.Contains("context", StringComparer.OrdinalIgnoreCase)).ToArray();
        var vietnamese = scored.Where(result => result.Tags.Any(tag => tag is "vietnamese" or "no-diacritics" or "abbreviation")).ToArray();

        return new EvaluationSummary(
            Metric("Accuracy", scored, ">= 85%", "A case passes only when all declared observable checks pass."),
            Metric("Context continuity", context, "100%", "Customer, opportunity, and campaign references are observed from the server snapshot."),
            Metric("Vietnamese robustness", vietnamese, "Informational", "Normal Vietnamese, no-diacritics, and supported abbreviations only."),
            new EvaluationLatencySummary(
                Latency(results, "Simple", "<= 5s"),
                Latency(results, "Complex", "<= 15s")));
    }

    private static EvaluationMetric Metric(string label, IReadOnlyList<EvaluationCaseResult> results, string target, string note) =>
        new(label, results.Count(result => result.Passed), results.Count, target, note);

    private static EvaluationLatencyMetric Latency(
        IReadOnlyList<EvaluationCaseResult> results,
        string latencyClass,
        string target)
    {
        var durations = results.Where(result => string.Equals(result.LatencyClass, latencyClass, StringComparison.OrdinalIgnoreCase))
            .Select(result => result.DurationMilliseconds)
            .OrderBy(duration => duration)
            .ToArray();

        if (durations.Length == 0)
        {
            return new EvaluationLatencyMetric(0, null, null, target);
        }

        var median = durations[(durations.Length - 1) / 2];
        var p95 = durations[(int)Math.Ceiling(durations.Length * 0.95) - 1];
        return new EvaluationLatencyMetric(durations.Length, median, p95, target);
    }

    internal static async Task<DraftingProductivitySummary?> LoadProductivityAsync(
        string? measurementsPath,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(measurementsPath) || !File.Exists(measurementsPath))
        {
            return null;
        }

        await using var stream = File.OpenRead(measurementsPath);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var measurementSet = document.RootElement.ValueKind == JsonValueKind.Array
            ? new DraftingMeasurementSet(
                "CRAB-DRAFT-v1",
                "Unspecified internal participant",
                "Internal demonstration measurement",
                [],
                document.RootElement.Deserialize<IReadOnlyList<DraftingMeasurement>>(JsonOptions) ?? [],
                ParticipantCount: 1,
                ParticipantRole: "Unspecified internal participant")
            : document.RootElement.Deserialize<DraftingMeasurementSet>(JsonOptions)
                ?? throw new InvalidDataException($"Drafting measurement file '{measurementsPath}' is empty or invalid.");

        if (measurementSet.Measurements.Count == 0)
        {
            return null;
        }

        return DraftingProductivityCalculator.Calculate(measurementSet);
    }

    private static void AddUnique<T>(List<T> destination, IEnumerable<T> source)
    {
        foreach (var item in source)
        {
            if (!destination.Contains(item))
            {
                destination.Add(item);
            }
        }
    }
}

public static class DraftingProductivityCalculator
{
    public static DraftingProductivitySummary Calculate(DraftingMeasurementSet measurementSet)
    {
        ArgumentNullException.ThrowIfNull(measurementSet);

        if (string.IsNullOrWhiteSpace(measurementSet.MeasurementSetVersion))
        {
            throw new ArgumentException("Measurement set version is required.", nameof(measurementSet));
        }

        if (measurementSet.Measurements.Count == 0)
        {
            throw new ArgumentException("At least one drafting measurement is required.", nameof(measurementSet));
        }

        if (string.IsNullOrWhiteSpace(measurementSet.ParticipantLabel) ||
            string.IsNullOrWhiteSpace(measurementSet.MeasurementType) ||
            string.IsNullOrWhiteSpace(measurementSet.ParticipantRole) ||
            measurementSet.ParticipantCount < 1)
        {
            throw new ArgumentException(
                "A completed drafting measurement set requires a participant label, role, measurement type, and positive participant count.",
                nameof(measurementSet));
        }

        var invalidScenarioIds = measurementSet.Measurements
            .Where(measurement => !measurement.IsValid)
            .Select(measurement => measurement.ScenarioId ?? measurement.Scenario)
            .ToArray();
        if (invalidScenarioIds.Length > 0)
        {
            throw new ArgumentException(
                $"Invalid drafting measurement(s): {string.Join(", ", invalidScenarioIds)}. Manual seconds must be positive and generation/edit seconds cannot be negative.",
                nameof(measurementSet));
        }

        ValidateScenarioCoverage(measurementSet);

        var manualSeconds = measurementSet.Measurements.Sum(measurement => measurement.ManualSeconds);
        var crabTotalSeconds = measurementSet.Measurements.Sum(measurement => measurement.CrabTotalSeconds);
        var reduction = decimal.Round((manualSeconds - crabTotalSeconds) * 100m / manualSeconds, 1);

        return new DraftingProductivitySummary(
            measurementSet.Measurements,
            reduction,
            string.IsNullOrWhiteSpace(measurementSet.MeasurementType)
                ? "Internal demonstration measurement"
                : measurementSet.MeasurementType,
            string.IsNullOrWhiteSpace(measurementSet.Notes)
                ? "Formal validation with three relationship managers remains a pilot/demo-day activity."
                : measurementSet.Notes,
            measurementSet.MeasurementSetVersion,
            manualSeconds,
            crabTotalSeconds,
            measurementSet.ParticipantCount,
            measurementSet.ParticipantRole);
    }

    private static void ValidateScenarioCoverage(DraftingMeasurementSet measurementSet)
    {
        if (measurementSet.Scenarios.Count == 0)
        {
            return;
        }

        var scenarioIds = measurementSet.Scenarios
            .Select(scenario => scenario.ScenarioId)
            .ToArray();
        var duplicateScenarioIds = scenarioIds
            .GroupBy(id => id, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateScenarioIds.Length > 0 || scenarioIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Drafting scenario IDs must be present and unique.",
                nameof(measurementSet));
        }

        var measurementIds = measurementSet.Measurements
            .Select(measurement => measurement.ScenarioId)
            .ToArray();
        if (measurementIds.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException(
                "Measurements for a predefined drafting set must include a scenario ID.",
                nameof(measurementSet));
        }

        var duplicateMeasurementIds = measurementIds
            .Cast<string>()
            .GroupBy(id => id, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();
        if (duplicateMeasurementIds.Length > 0)
        {
            throw new ArgumentException(
                $"Duplicate drafting measurement scenario IDs: {string.Join(", ", duplicateMeasurementIds)}.",
                nameof(measurementSet));
        }

        var expectedIds = scenarioIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var measuredIds = measurementIds.Cast<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!expectedIds.SetEquals(measuredIds))
        {
            throw new ArgumentException(
                "A completed drafting measurement set must include exactly one measurement for every predefined scenario.",
                nameof(measurementSet));
        }
    }
}

public static class EvaluationScorer
{
    public static IReadOnlyList<EvaluationCheckResult> Score(
        EvaluationExpectation expected,
        ChatResponse? response,
        ChatEvidence evidence,
        ChatEvidence? finalTurnEvidence = null)
    {
        var checks = new List<EvaluationCheckResult>();
        var context = response?.Context;

        AddReferenceCheck(checks, "Active customer", expected.CustomerId, context?.Customer?.Id, "EntityResolution");
        AddReferenceCheck(checks, "Active opportunity", expected.OpportunityId, context?.Opportunity?.Id, "OpportunitySelection");
        AddReferenceCheck(checks, "Active campaign", expected.CampaignId, context?.Campaign?.Id, "CampaignSelection");
        AddBooleanCheck(checks, "Opportunity remains unset", expected.OpportunityMustBeUnset, context?.Opportunity is null, "OpportunitySelection");
        AddBooleanCheck(checks, "Campaign remains unset", expected.CampaignMustBeUnset, context?.Campaign is null, "CampaignSelection");

        foreach (var tool in expected.RequiredTools ?? [])
        {
            var found = evidence.ToolObservations.Any(observation =>
                observation.Succeeded && string.Equals(observation.Name, tool, StringComparison.Ordinal));
            checks.Add(new EvaluationCheckResult("Tool use", found, tool, found ? tool : "Not observed", "ToolSelection"));
        }

        foreach (var category in expected.RequiredKnowledgeCategories ?? [])
        {
            var found = evidence.KnowledgeSources.Any(source => string.Equals(source.Category, category, StringComparison.OrdinalIgnoreCase));
            checks.Add(new EvaluationCheckResult("Knowledge evidence", found, category, found ? category : "Not observed", "KnowledgeRetrieval"));
        }

        foreach (var artifact in expected.RequiredArtifacts ?? [])
        {
            var found = (response?.Artifacts ?? []).Any(item => string.Equals(ArtifactKind(item), artifact, StringComparison.Ordinal));
            checks.Add(new EvaluationCheckResult("Structured artifact", found, artifact, found ? artifact : "Not observed", "ArtifactGeneration"));
        }

        AddBooleanCheck(checks, "Knowledge evidence remains empty", expected.KnowledgeMustBeEmpty, evidence.KnowledgeSources.Count == 0, "Grounding");
        AddBooleanCheck(
            checks,
            "No tool is invoked on the final turn",
            expected.ToolsMustBeEmpty,
            (finalTurnEvidence ?? evidence).ToolObservations.Count == 0,
            "ToolSelection");

        var message = response?.Message ?? string.Empty;
        if (expected.MessageMustContainAny is { Count: > 0 } requiredWords)
        {
            var found = requiredWords.Any(word => message.Contains(word, StringComparison.OrdinalIgnoreCase));
            checks.Add(new EvaluationCheckResult("Response limitation", found, string.Join(" | ", requiredWords), found ? "Observed" : "Not observed", "MissingFacts"));
        }

        foreach (var prohibited in expected.MessageMustNotContain ?? [])
        {
            var found = message.Contains(prohibited, StringComparison.OrdinalIgnoreCase);
            checks.Add(new EvaluationCheckResult("Unsupported claim absent", !found, $"Not '{prohibited}'", found ? prohibited : "Absent", "UnsupportedClaim"));
        }

        return checks.Count == 0
            ? [new EvaluationCheckResult("Scenario completed", response is not null, "A chat response", response is null ? "No response" : "Response returned", "InfrastructureFailure")]
            : checks;
    }

    private static void AddReferenceCheck(List<EvaluationCheckResult> checks, string name, string? expected, string? observed, string category)
    {
        if (string.IsNullOrWhiteSpace(expected))
        {
            return;
        }

        checks.Add(new EvaluationCheckResult(name, string.Equals(expected, observed, StringComparison.Ordinal), expected, observed ?? "Unset", category));
    }

    private static void AddBooleanCheck(List<EvaluationCheckResult> checks, string name, bool? expected, bool actual, string category)
    {
        if (expected is not true)
        {
            return;
        }

        checks.Add(new EvaluationCheckResult(name, actual, "True", actual ? "True" : "False", category));
    }

    private static string ArtifactKind(ChatArtifact artifact) => artifact switch
    {
        NextBestActionArtifact => "next_best_action",
        EmailDraftArtifact => "email_draft",
        CallScriptArtifact => "call_script",
        ReminderProposalArtifact => "reminder_proposal",
        _ => "unknown"
    };
}
