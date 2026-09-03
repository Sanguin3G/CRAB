using System.Text;
using Crab.Api.AI;
using Crab.Contracts.AI;
using UglyToad.PdfPig;

namespace Crab.Api.Attachments;

public interface IAttachmentContentExtractor
{
    AttachmentDraft ExtractDocument(string fileName, string mimeType, Stream input);
}

public sealed class AttachmentContentExtractor : IAttachmentContentExtractor
{
    public const long MaxDocumentBytes = 5 * 1024 * 1024;
    public const int MaxNormalizedCharacters = 30_000;

    public AttachmentDraft ExtractDocument(string fileName, string mimeType, Stream input)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        using var memory = ReadBounded(input);
        var text = extension switch
        {
            ".txt" or ".md" => ExtractUtf8(memory),
            ".pdf" => ExtractPdf(memory),
            _ => throw new AiRequestException("Only PDF, TXT, and Markdown documents are supported.")
        };

        var normalized = Normalize(text);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new AiRequestException(extension == ".pdf"
                ? "No readable text was found in this PDF. Scanned-image OCR is not supported in this demo."
                : "The document is empty or does not contain readable UTF-8 text.");
        }

        var truncated = normalized.Length > MaxNormalizedCharacters;
        if (truncated) normalized = normalized[..MaxNormalizedCharacters];
        return new AttachmentDraft(Path.GetFileName(fileName), ConversationAttachmentKind.Document, NormalizeMime(extension, mimeType), normalized, truncated);
    }

    private static MemoryStream ReadBounded(Stream input)
    {
        var memory = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        long total = 0;
        while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
        {
            total += read;
            if (total > MaxDocumentBytes) throw new AiRequestException("Documents must be 5 MB or smaller.");
            memory.Write(buffer, 0, read);
        }
        memory.Position = 0;
        return memory;
    }

    private static string ExtractUtf8(Stream stream)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true, leaveOpen: true);
        try { return reader.ReadToEnd(); }
        catch (DecoderFallbackException) { throw new AiRequestException("The document must be valid UTF-8 text."); }
    }

    private static string ExtractPdf(Stream stream)
    {
        try
        {
            using var document = PdfDocument.Open(stream);
            var pages = document.GetPages().Select((page, index) => $"[Page {index + 1}]\n{page.Text}");
            return string.Join("\n\n", pages);
        }
        catch (AiRequestException) { throw; }
        catch (Exception) { throw new AiRequestException("This PDF could not be read."); }
    }

    private static string Normalize(string text) => string.Join('\n', text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n').Select(line => line.TrimEnd())).Trim();
    private static string NormalizeMime(string extension, string mimeType) => extension switch
    {
        ".pdf" => "application/pdf",
        ".md" => "text/markdown",
        _ => "text/plain"
    };
}
