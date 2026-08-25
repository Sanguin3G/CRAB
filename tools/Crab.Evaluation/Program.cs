using Crab.Evaluation;
using Crab.Contracts.Evaluation;

var arguments = EvaluationCommandLine.Parse(args);
EvaluationReport report;

if (arguments.AttachMeasurements)
{
    if (string.IsNullOrWhiteSpace(arguments.MeasurementsPath))
    {
        throw new ArgumentException("--attach-measurements requires --measurements <path>.");
    }

    var latest = await EvaluationReportWriter.ReadLatestAsync(arguments.OutputDirectory)
        ?? throw new InvalidOperationException("No completed evaluation report is available to augment.");
    var draftingProductivity = await EvaluationRunner.LoadProductivityAsync(arguments.MeasurementsPath, CancellationToken.None)
        ?? throw new InvalidDataException("The drafting measurement file contains no completed measurements.");

    report = latest with { DraftingProductivity = draftingProductivity };
    Console.WriteLine($"Attached {draftingProductivity.MeasurementSetVersion} to {latest.EvaluationSetVersion} without running live evaluation cases.");
}
else
{
    var evaluationSet = await EvaluationSetLoader.LoadAsync(arguments.SetPath);
    var runner = new EvaluationRunner(arguments.ApiBaseUrl, minimumTurnInterval: arguments.MinimumTurnInterval);
    report = await runner.RunAsync(evaluationSet, arguments.Profile, arguments.MeasurementsPath);
}

await EvaluationReportWriter.PublishAsync(report, arguments.OutputDirectory);

Console.WriteLine($"CRAB evaluation complete: {report.Summary.Accuracy.Passed}/{report.Summary.Accuracy.Total} passed ({report.Summary.Accuracy.Percentage:0.0}%).");
Console.WriteLine($"Published: {Path.GetFullPath(arguments.OutputDirectory)}");

return report.Summary.Accuracy.Total > 0 && report.Summary.Accuracy.Percentage >= 85m ? 0 : 2;
