using Crab.Contracts.Evaluation;

namespace Crab.Api.Evaluation;

/// <summary>Atomically augments the latest complete evaluation snapshot without running Gemini again.</summary>
public interface IEvaluationReportPublisher
{
    Task PublishDraftingProductivityAsync(DraftingProductivitySummary productivity, CancellationToken cancellationToken = default);

    Task PublishDraftingSyntheticBaselineAsync(DraftingSyntheticBaseline baseline, CancellationToken cancellationToken = default);
}
