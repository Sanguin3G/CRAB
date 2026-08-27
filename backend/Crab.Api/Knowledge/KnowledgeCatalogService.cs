using Crab.Api.Persistence;
using Crab.Contracts.Knowledge;
using Microsoft.EntityFrameworkCore;

namespace Crab.Api.Knowledge;

public interface IKnowledgeCatalog
{
    Task<IReadOnlyList<KnowledgeDocumentCatalogItem>> ListAsync(
        string? query = null,
        string? category = null,
        CancellationToken cancellationToken = default);

    Task<KnowledgeDocumentCatalogItem?> GetAsync(
        Guid documentId,
        CancellationToken cancellationToken = default);
}

public sealed class KnowledgeCatalogService(IDbContextFactory<CrabAiDbContext> dbContextFactory) : IKnowledgeCatalog
{
    public async Task<IReadOnlyList<KnowledgeDocumentCatalogItem>> ListAsync(
        string? query = null,
        string? category = null,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var documents = await dbContext.KnowledgeDocuments
            .AsNoTracking()
            .Include(document => document.Chunks)
            .OrderBy(document => document.Title)
            .ToListAsync(cancellationToken);

        return documents
            .Select(ToCatalogItem)
            .Where(item => Matches(item, query, category))
            .ToArray();
    }

    public async Task<KnowledgeDocumentCatalogItem?> GetAsync(
        Guid documentId,
        CancellationToken cancellationToken = default)
    {
        await using var dbContext = await dbContextFactory.CreateDbContextAsync(cancellationToken);
        var document = await dbContext.KnowledgeDocuments
            .AsNoTracking()
            .Include(item => item.Chunks)
            .SingleOrDefaultAsync(item => item.Id == documentId, cancellationToken);
        return document is null ? null : ToCatalogItem(document);
    }

    private static KnowledgeDocumentCatalogItem ToCatalogItem(KnowledgeDocumentEntity document)
    {
        var preview = BuildPreview(document);
        if (preview.Length > 900)
        {
            preview = $"{preview[..897]}...";
        }

        return new KnowledgeDocumentCatalogItem(
            document.Id,
            document.SourceKey,
            document.Title,
            document.Category,
            document.ProductCode,
            document.Version,
            document.SourceReference,
            preview,
            document.Chunks.Count,
            document.UpdatedAtUtc);
    }

    private static string BuildPreview(KnowledgeDocumentEntity document)
    {
        const int maximumLength = 900;
        var title = document.Title.Trim();
        foreach (var chunk in document.Chunks.OrderBy(chunk => chunk.ChunkIndex))
        {
            foreach (var paragraph in chunk.Content.Split(
                         ["\r\n\r\n", "\n\n"],
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var substantiveLines = paragraph
                    .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(line => !line.StartsWith('#') &&
                                   !line.StartsWith('>') &&
                                   !string.Equals(line, title, StringComparison.OrdinalIgnoreCase) &&
                                   !string.Equals(line, "Purpose", StringComparison.OrdinalIgnoreCase) &&
                                   !string.Equals(line, "Boundary", StringComparison.OrdinalIgnoreCase) &&
                                   !string.Equals(line, "Boundary of this guidance", StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                var candidate = string.Join(' ', substantiveLines);
                if (string.IsNullOrWhiteSpace(candidate) ||
                    string.Equals(candidate, chunk.Heading, StringComparison.OrdinalIgnoreCase) ||
                    (candidate.StartsWith(title, StringComparison.OrdinalIgnoreCase) && candidate.Length <= title.Length + 20) ||
                    IsDisclaimer(candidate))
                {
                    continue;
                }

                return candidate.Length <= maximumLength ? candidate : $"{candidate[..(maximumLength - 3)]}...";
            }
        }

        return string.Join(
                " ",
                document.Chunks
                    .OrderBy(chunk => chunk.ChunkIndex)
                    .Take(2)
                    .Select(chunk => chunk.Content.Trim()))
            .Trim();
    }

    private static bool IsDisclaimer(string candidate) =>
        candidate.Contains("Synthetic demo", StringComparison.OrdinalIgnoreCase) ||
        candidate.Contains("Synthetic demonstration", StringComparison.OrdinalIgnoreCase) ||
        candidate.Contains("not real Bank A", StringComparison.OrdinalIgnoreCase) ||
        candidate.Contains("not a real Bank A", StringComparison.OrdinalIgnoreCase) ||
        candidate.Contains("not a policy", StringComparison.OrdinalIgnoreCase) ||
        candidate.Contains("not lending policy", StringComparison.OrdinalIgnoreCase);

    private static bool Matches(KnowledgeDocumentCatalogItem item, string? query, string? category)
    {
        if (!string.IsNullOrWhiteSpace(category) && !string.Equals(item.Category, category.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return string.IsNullOrWhiteSpace(query) ||
               string.Join(' ', item.Title, item.Category, item.ProductCode, item.Preview)
                   .Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}

public sealed class UnavailableKnowledgeCatalog : IKnowledgeCatalog
{
    public Task<IReadOnlyList<KnowledgeDocumentCatalogItem>> ListAsync(
        string? query = null,
        string? category = null,
        CancellationToken cancellationToken = default) =>
        Task.FromException<IReadOnlyList<KnowledgeDocumentCatalogItem>>(
            new KnowledgeCatalogUnavailableException("The approved knowledge catalog is not configured."));

    public Task<KnowledgeDocumentCatalogItem?> GetAsync(
        Guid documentId,
        CancellationToken cancellationToken = default) =>
        Task.FromException<KnowledgeDocumentCatalogItem?>(
            new KnowledgeCatalogUnavailableException("The approved knowledge catalog is not configured."));
}

public sealed class KnowledgeCatalogUnavailableException(string message) : Exception(message);
