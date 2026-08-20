namespace Crab.Api.Knowledge;

public sealed class KnowledgePathResolver(IHostEnvironment environment)
{
    public string ResolveManifestPath(string configuredPath)
    {
        if (Path.IsPathRooted(configuredPath) && File.Exists(configuredPath))
        {
            return Path.GetFullPath(configuredPath);
        }

        foreach (var root in CandidateRoots())
        {
            var candidate = Path.GetFullPath(Path.Combine(root, configuredPath));
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        throw new FileNotFoundException(
            $"Knowledge manifest '{configuredPath}' was not found from the application or repository roots.",
            configuredPath);
    }

    public static string ResolveSourcePath(string manifestPath, string relativeSourcePath)
    {
        var knowledgeRoot = Path.GetDirectoryName(manifestPath)
            ?? throw new InvalidOperationException("The knowledge manifest has no parent directory.");
        var fullRoot = Path.GetFullPath(knowledgeRoot);
        var fullPath = Path.GetFullPath(Path.Combine(fullRoot, relativeSourcePath));

        if (!fullPath.StartsWith(fullRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Knowledge source path '{relativeSourcePath}' escapes the manifest directory.");
        }

        return fullPath;
    }

    private IEnumerable<string> CandidateRoots()
    {
        foreach (var root in Ancestors(environment.ContentRootPath))
        {
            yield return root;
        }

        foreach (var root in Ancestors(Directory.GetCurrentDirectory()))
        {
            yield return root;
        }
    }

    private static IEnumerable<string> Ancestors(string path)
    {
        var current = new DirectoryInfo(path);
        while (current is not null)
        {
            yield return current.FullName;
            current = current.Parent;
        }
    }
}
