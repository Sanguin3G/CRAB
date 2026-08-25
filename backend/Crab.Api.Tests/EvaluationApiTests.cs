using System.Net;
using System.Net.Http.Json;
using Crab.Api.Evaluation;
using Crab.Contracts.Evaluation;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crab.Api.Tests;

public sealed class EvaluationApiTests
{
    [Fact]
    public async Task Latest_report_returns_not_found_when_no_completed_snapshot_exists()
    {
        using var factory = CreateFactory(null);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/evaluation/report");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Latest_report_returns_the_safe_published_contract()
    {
        var report = new EvaluationReport(
            "CRAB-EVAL-v1",
            new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2030, 1, 1, 0, 1, 0, TimeSpan.Zero),
            "Gemini",
            "gemini-test",
            new EvaluationSummary(
                new EvaluationMetric("Accuracy", 1, 1, ">= 85%"),
                new EvaluationMetric("Context continuity", 1, 1, "100%"),
                new EvaluationMetric("Vietnamese robustness", 1, 1, "Informational"),
                new EvaluationLatencySummary(
                    new EvaluationLatencyMetric(1, 1200, 1200, "<= 5s"),
                    new EvaluationLatencyMetric(0, null, null, "<= 15s"))),
            []);
        using var factory = CreateFactory(report);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/api/evaluation/report");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<EvaluationReport>();
        Assert.NotNull(body);
        Assert.Equal("CRAB-EVAL-v1", body.EvaluationSetVersion);
        Assert.Equal(1, body.Summary.Accuracy.Passed);
    }

    private static WebApplicationFactory<Program> CreateFactory(EvaluationReport? report) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IEvaluationReportReader>();
                services.AddSingleton<IEvaluationReportReader>(new StubEvaluationReportReader(report));
            }));

    private sealed class StubEvaluationReportReader(EvaluationReport? report) : IEvaluationReportReader
    {
        public Task<EvaluationReport?> GetLatestAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(report);
    }
}
