using Crab.Evaluation;

var arguments = EvaluationCommandLine.Parse(args);
var evaluationSet = await EvaluationSetLoader.LoadAsync(arguments.SetPath);
var runner = new EvaluationRunner(arguments.ApiBaseUrl, minimumTurnInterval: arguments.MinimumTurnInterval);
var report = await runner.RunAsync(evaluationSet, arguments.Profile, arguments.MeasurementsPath);

await EvaluationReportWriter.PublishAsync(report, arguments.OutputDirectory);

Console.WriteLine($"CRAB evaluation complete: {report.Summary.Accuracy.Passed}/{report.Summary.Accuracy.Total} passed ({report.Summary.Accuracy.Percentage:0.0}%).");
Console.WriteLine($"Published: {Path.GetFullPath(arguments.OutputDirectory)}");

return report.Summary.Accuracy.Total > 0 && report.Summary.Accuracy.Percentage >= 85m ? 0 : 2;
