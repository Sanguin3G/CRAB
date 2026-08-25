using System.Text.Json;
using Crab.Evaluation;

namespace Crab.Api.Tests;

public sealed class EvaluationSetTests
{
    [Fact]
    public async Task Crab_eval_v1_is_reviewable_and_covers_the_required_demo_categories()
    {
        var setPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..", "..", "..", "..", "..",
            "tools", "Crab.Evaluation", "EvaluationSets", "CRAB-EVAL-v1.json"));

        await using var stream = File.OpenRead(setPath);
        var evaluationSet = await JsonSerializer.DeserializeAsync<EvaluationSetDefinition>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web));

        Assert.NotNull(evaluationSet);
        Assert.Equal("CRAB-EVAL-v1", evaluationSet.Version);
        Assert.InRange(evaluationSet.Cases.Count, 25, 30);
        Assert.InRange(evaluationSet.Cases.Count(item => item.DemoCritical), 5, 8);
        Assert.Contains(evaluationSet.Cases, item => item.Tags.Contains("no-diacritics"));
        Assert.Contains(evaluationSet.Cases, item => item.Tags.Contains("abbreviation"));
        Assert.Contains(evaluationSet.Cases, item => item.Tags.Contains("crm-rag"));
        Assert.Contains(evaluationSet.Cases, item => item.Tags.Contains("negative"));
        Assert.Contains(evaluationSet.Cases, item => item.Tags.Contains("artifact"));
    }
}
