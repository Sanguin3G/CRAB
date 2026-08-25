using Crab.Evaluation;
using Crab.Contracts.Evaluation;
using System.Net.Http.Json;

var arguments = EvaluationCommandLine.Parse(args);

if (arguments.AttachMeasurements)
{
    if (string.IsNullOrWhiteSpace(arguments.MeasurementsPath))
    {
        throw new ArgumentException("--attach-measurements requires --measurements <path>.");
    }

    var measurementSet = await EvaluationRunner.LoadMeasurementSetAsync(arguments.MeasurementsPath, CancellationToken.None)
        ?? throw new InvalidDataException("The drafting measurement file contains no completed measurements.");

    using var client = new HttpClient { BaseAddress = new Uri(arguments.ApiBaseUrl, "/") };
    using var response = await client.PostAsJsonAsync("api/evaluation/drafting/import-and-publish", measurementSet);
    response.EnsureSuccessStatusCode();
    var draftingProductivity = await response.Content.ReadFromJsonAsync<DraftingProductivitySummary>()
        ?? throw new InvalidDataException("Crab.Api returned an empty drafting productivity summary.");
    Console.WriteLine($"Attached {draftingProductivity.MeasurementSetVersion} through Crab.Api without running live evaluation cases.");
    return 0;
}

var evaluationSet = await EvaluationSetLoader.LoadAsync(arguments.SetPath);
var runner = new EvaluationRunner(arguments.ApiBaseUrl, minimumTurnInterval: arguments.MinimumTurnInterval);
var report = await runner.RunAsync(evaluationSet, arguments.Profile, arguments.MeasurementsPath);

await EvaluationReportWriter.PublishAsync(report, arguments.OutputDirectory);

Console.WriteLine($"CRAB evaluation complete: {report.Summary.Accuracy.Passed}/{report.Summary.Accuracy.Total} passed ({report.Summary.Accuracy.Percentage:0.0}%).");
Console.WriteLine($"Published: {Path.GetFullPath(arguments.OutputDirectory)}");

return report.Summary.Accuracy.Total > 0 && report.Summary.Accuracy.Percentage >= 85m ? 0 : 2;
