using Crab.Contracts.Evaluation;

namespace Crab.Api.Evaluation;

public interface IEvaluationReportReader
{
    Task<EvaluationReport?> GetLatestAsync(CancellationToken cancellationToken = default);
}
