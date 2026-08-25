namespace Crab.Evaluation;

internal sealed record EvaluationCommandLine(
    Uri ApiBaseUrl,
    string SetPath,
    string Profile,
    string OutputDirectory,
    string? MeasurementsPath,
    TimeSpan MinimumTurnInterval,
    bool AttachMeasurements)
{
    public static EvaluationCommandLine Parse(string[] args)
    {
        var profile = GetOption(args, "--profile") ?? "full";
        if (profile is not ("full" or "demo-critical"))
        {
            throw new ArgumentException("--profile must be 'full' or 'demo-critical'.");
        }

        var baseUrl = GetOption(args, "--api") ?? "http://localhost:5101";
        if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out var apiBaseUrl))
        {
            throw new ArgumentException("--api must be an absolute URL.");
        }

        var minimumTurnIntervalSeconds = int.TryParse(GetOption(args, "--minimum-turn-interval-seconds"), out var parsedInterval)
            ? parsedInterval
            : 12;
        if (minimumTurnIntervalSeconds < 0)
        {
            throw new ArgumentException("--minimum-turn-interval-seconds must not be negative.");
        }

        return new EvaluationCommandLine(
            apiBaseUrl,
            GetOption(args, "--set") ?? Path.Combine(AppContext.BaseDirectory, "EvaluationSets", "CRAB-EVAL-v1.json"),
            profile,
            GetOption(args, "--output") ?? Path.Combine("artifacts", "evaluation"),
            GetOption(args, "--measurements"),
            TimeSpan.FromSeconds(minimumTurnIntervalSeconds),
            HasFlag(args, "--attach-measurements"));
    }

    private static string? GetOption(IReadOnlyList<string> args, string name)
    {
        for (var index = 0; index < args.Count - 1; index++)
        {
            if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[index + 1];
            }
        }

        return null;
    }

    private static bool HasFlag(IReadOnlyList<string> args, string name) =>
        args.Any(argument => string.Equals(argument, name, StringComparison.OrdinalIgnoreCase));
}
