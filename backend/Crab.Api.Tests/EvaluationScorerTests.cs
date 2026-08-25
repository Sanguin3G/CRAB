using Crab.Contracts.AI;
using Crab.Evaluation;

namespace Crab.Api.Tests;

public sealed class EvaluationScorerTests
{
    [Fact]
    public void Scores_context_tools_sources_and_artifacts_without_model_wording_assertions()
    {
        var context = new CrmContextSnapshot(
            new CrmContextReference("CUS-001", "Nguyá»…n VÄƒn An"),
            new CrmContextReference("OPP-002", "Family protection review"),
            null);
        var source = new ChatKnowledgeSource("Demo insurance guidance", "guidance/demo.md", "INS-001", "insurance-guidance");
        var evidence = new ChatEvidence(
            [
                new ChatToolObservation("get_customer_opportunities", ChatToolKind.McpCrm, true),
                new ChatToolObservation("search_knowledge", ChatToolKind.Knowledge, true)
            ],
            [source],
            context);
        var response = new ChatResponse(
            Guid.NewGuid(),
            "Grounded response with an explicit limitation.",
            CrabModelProfile.Economy,
            "gemini-test",
            ReasoningPreference.Automatic,
            [source],
            [new NextBestActionArtifact(Guid.NewGuid(), "Clarify priorities", "Need more facts", "Call", ["Family needs"], null)],
            context,
            evidence);
        var expected = new EvaluationExpectation(
            CustomerId: "CUS-001",
            OpportunityId: "OPP-002",
            RequiredTools: ["get_customer_opportunities", "search_knowledge"],
            RequiredKnowledgeCategories: ["insurance-guidance"],
            RequiredArtifacts: ["next_best_action"]);

        var checks = EvaluationScorer.Score(expected, response, evidence);

        Assert.NotEmpty(checks);
        Assert.All(checks, check => Assert.True(check.Passed, check.Name));
    }

    [Fact]
    public void Records_a_safe_failure_category_when_required_knowledge_is_missing()
    {
        var evidence = new ChatEvidence([], [], new CrmContextSnapshot(null, null, null));
        var response = new ChatResponse(
            Guid.NewGuid(),
            "No evidence.",
            CrabModelProfile.Economy,
            "gemini-test",
            ReasoningPreference.Automatic,
            [],
            [],
            evidence.Context,
            evidence);

        var checks = EvaluationScorer.Score(
            new EvaluationExpectation(RequiredKnowledgeCategories: ["insurance"]),
            response,
            evidence);

        var failure = Assert.Single(checks);
        Assert.False(failure.Passed);
        Assert.Equal("KnowledgeRetrieval", failure.FailureCategory);
    }

    [Fact]
    public void Does_not_treat_a_failed_tool_attempt_as_successful_evidence()
    {
        var evidence = new ChatEvidence(
            [new ChatToolObservation("search_customer", ChatToolKind.McpCrm, false, "McpCrmException")],
            [],
            new CrmContextSnapshot(null, null, null));

        var checks = EvaluationScorer.Score(
            new EvaluationExpectation(RequiredTools: ["search_customer"]),
            null,
            evidence);

        var check = Assert.Single(checks);
        Assert.False(check.Passed);
        Assert.Equal("ToolSelection", check.FailureCategory);
    }

    [Fact]
    public void Applies_no_tool_expectations_to_the_final_turn_not_prior_conversation_turns()
    {
        var earlierEvidence = new ChatEvidence(
            [new ChatToolObservation("search_customer", ChatToolKind.McpCrm, true)],
            [],
            new CrmContextSnapshot(new CrmContextReference("CUS-001", "NguyÃ¡Â»â€¦n VÃ„Æ’n An"), null, null));
        var finalTurnEvidence = new ChatEvidence([], [], earlierEvidence.Context);
        var response = new ChatResponse(
            Guid.NewGuid(),
            "Could you clarify that request?",
            CrabModelProfile.Economy,
            "gemini-test",
            ReasoningPreference.Automatic,
            [],
            [],
            earlierEvidence.Context,
            finalTurnEvidence);

        var check = Assert.Single(EvaluationScorer.Score(
            new EvaluationExpectation(CustomerId: "CUS-001", ToolsMustBeEmpty: true),
            response,
            earlierEvidence,
            finalTurnEvidence), item => item.Name == "No tool is invoked on the final turn");

        Assert.True(check.Passed);
        Assert.Equal("No tool is invoked on the final turn", check.Name);
    }

    [Fact]
    public async Task Records_an_external_chat_timeout_without_aborting_the_evaluation_run()
    {
        var runner = new EvaluationRunner(
            new Uri("http://localhost:5101"),
            new ThrowingHttpMessageHandler(new TaskCanceledException()));
        var evaluationSet = new EvaluationSetDefinition(
            "timeout-test",
            [new EvaluationCaseDefinition(
                "provider-timeout",
                "Provider timeout",
                "Failure",
                ["failure"],
                false,
                true,
                "Simple",
                [new EvaluationTurnDefinition("Synthetic request")],
                new EvaluationExpectation())]);

        var report = await runner.RunAsync(evaluationSet, "full", null);

        var result = Assert.Single(report.Cases);
        Assert.False(result.Passed);
        Assert.Contains("ProviderFailure", result.FailureCategories);
        Assert.Equal("Timed out", Assert.Single(result.Checks).Observed);
    }

    private sealed class ThrowingHttpMessageHandler(Exception exception) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(exception);
    }
}
