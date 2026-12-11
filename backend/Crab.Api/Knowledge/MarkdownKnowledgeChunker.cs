using System.Text.RegularExpressions;
using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using Microsoft.Extensions.Options;

namespace Crab.Api.Knowledge;

public sealed record KnowledgeChunkDraft(
    int ChunkIndex,
    string? Heading,
    string Content);

public sealed class MarkdownKnowledgeChunker(
    IOptions<AiOptions.KnowledgeOptions> options)
{
    private static readonly Regex HeadingPattern = new(
        "^\\s{0,3}#{1,6}\\s+(.+?)\\s*$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly AiOptions.KnowledgeOptions options = options.Value;

    public IReadOnlyList<KnowledgeChunkDraft> Chunk(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var sections = ParseSections(markdown);
        var chunks = new List<KnowledgeChunkDraft>();

        foreach (var section in sections)
        {
            AddSectionChunks(section.Heading, section.Paragraphs, chunks);
        }

        return chunks
            .Select((chunk, index) => chunk with { ChunkIndex = index })
            .ToArray();
    }

    private void AddSectionChunks(
        string? heading,
        IReadOnlyList<string> paragraphs,
        ICollection<KnowledgeChunkDraft> chunks)
    {
        if (paragraphs.Count == 0)
        {
            return;
        }

        var headingPrefix = string.IsNullOrWhiteSpace(heading) ? string.Empty : $"{heading}\n\n";
        var contentBudget = Math.Max(1, options.ChunkMaximumCharacters - headingPrefix.Length);
        var targetBudget = Math.Max(1, options.ChunkTargetCharacters - headingPrefix.Length);
        var currentParagraphs = new List<string>();

        foreach (var paragraph in paragraphs)
        {
            if (paragraph.Length > contentBudget)
            {
                AddParagraphGroup(heading, currentParagraphs, chunks);
                currentParagraphs.Clear();
                AddLongParagraphChunks(heading, paragraph, contentBudget, chunks);
                continue;
            }

            var candidate = JoinParagraphs(currentParagraphs.Append(paragraph));
            if (candidate.Length <= targetBudget || currentParagraphs.Count == 0)
            {
                currentParagraphs.Add(paragraph);
                continue;
            }

            AddParagraphGroup(heading, currentParagraphs, chunks);
            currentParagraphs.Clear();
            currentParagraphs.Add(paragraph);
        }

        AddParagraphGroup(heading, currentParagraphs, chunks);
    }

    private void AddParagraphGroup(
        string? heading,
        IReadOnlyList<string> paragraphs,
        ICollection<KnowledgeChunkDraft> chunks)
    {
        if (paragraphs.Count == 0)
        {
            return;
        }

        var body = JoinParagraphs(paragraphs);
        chunks.Add(new KnowledgeChunkDraft(0, heading, AddHeading(heading, body)));
    }

    private void AddLongParagraphChunks(
        string? heading,
        string paragraph,
        int contentBudget,
        ICollection<KnowledgeChunkDraft> chunks)
    {
        var start = 0;

        while (start < paragraph.Length)
        {
            var remaining = paragraph.Length - start;
            if (remaining <= contentBudget)
            {
                chunks.Add(new KnowledgeChunkDraft(0, heading, AddHeading(heading, paragraph[start..].Trim())));
                break;
            }

            var proposedEnd = Math.Min(paragraph.Length, start + contentBudget);
            var splitAt = FindWhitespaceSplit(paragraph, start, proposedEnd);
            var piece = paragraph[start..splitAt].Trim();

            if (piece.Length == 0)
            {
                splitAt = proposedEnd;
                piece = paragraph[start..splitAt].Trim();
            }

            chunks.Add(new KnowledgeChunkDraft(0, heading, AddHeading(heading, piece)));

            var nextStart = Math.Max(start + 1, splitAt - options.ChunkOverlapCharacters);
            while (nextStart < splitAt && !char.IsWhiteSpace(paragraph[nextStart]))
            {
                nextStart++;
            }

            start = nextStart;
        }
    }

    private static int FindWhitespaceSplit(string value, int start, int proposedEnd)
    {
        for (var index = proposedEnd; index > start; index--)
        {
            if (char.IsWhiteSpace(value[index - 1]))
            {
                return index - 1;
            }
        }

        return proposedEnd;
    }

    private static string JoinParagraphs(IEnumerable<string> paragraphs) =>
        string.Join("\n\n", paragraphs);

    private static string AddHeading(string? heading, string body) =>
        string.IsNullOrWhiteSpace(heading) ? body : $"{heading}\n\n{body}";

    private static IReadOnlyList<MarkdownSection> ParseSections(string markdown)
    {
        var sections = new List<MarkdownSection>();
        var currentHeading = (string?)null;
        var currentParagraphLines = new List<string>();

        void FlushParagraph()
        {
            var paragraph = string.Join(" ", currentParagraphLines)
                .Trim();
            currentParagraphLines.Clear();

            if (!string.IsNullOrWhiteSpace(paragraph))
            {
                if (sections.Count == 0 || sections[^1].Heading != currentHeading)
                {
                    sections.Add(new MarkdownSection(currentHeading, []));
                }

                sections[^1].Paragraphs.Add(paragraph);
            }
        }

        foreach (var line in markdown.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var headingMatch = HeadingPattern.Match(line);
            if (headingMatch.Success)
            {
                FlushParagraph();
                currentHeading = headingMatch.Groups[1].Value.Trim();
                continue;
            }

            if (string.IsNullOrWhiteSpace(line))
            {
                FlushParagraph();
                continue;
            }

            currentParagraphLines.Add(line.Trim());
        }

        FlushParagraph();
        return sections;
    }

    private sealed class MarkdownSection(string? heading, List<string> paragraphs)
    {
        public string? Heading { get; } = heading;

        public List<string> Paragraphs { get; } = paragraphs;
    }
}
