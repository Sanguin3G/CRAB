using System.Text.Json;
using System.Text.Json.Serialization;

namespace Crab.Evaluation;

internal static class EvaluationSetLoader
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static async Task<EvaluationSetDefinition> LoadAsync(string path)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<EvaluationSetDefinition>(stream, SerializerOptions)
            ?? throw new InvalidOperationException($"Evaluation set '{path}' is empty or invalid.");
    }
}
