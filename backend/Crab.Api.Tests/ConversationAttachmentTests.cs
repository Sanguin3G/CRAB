using System.Text;
using Crab.Api.AI;
using Crab.Api.Attachments;
using Crab.Contracts.AI;

namespace Crab.Api.Tests;

public sealed class ConversationAttachmentTests
{
    [Fact]
    public void Store_allows_only_the_owning_user_and_conversation()
    {
        var store = new ConversationAttachmentStore(TimeProvider.System);
        var conversation = Guid.NewGuid();
        var attachment = store.Add("rm-demo-01", conversation, new AttachmentDraft("note.txt", ConversationAttachmentKind.Document, "text/plain", "customer concern", false));

        Assert.Single(store.GetMany("rm-demo-01", conversation, [attachment.AttachmentId]));
        Assert.Throws<AiRequestException>(() => store.GetMany("intern-demo-01", conversation, [attachment.AttachmentId]));
        Assert.Throws<AiRequestException>(() => store.GetMany("rm-demo-01", Guid.NewGuid(), [attachment.AttachmentId]));

        store.RemoveConversation(conversation);
        Assert.Throws<AiRequestException>(() => store.GetMany("rm-demo-01", conversation, [attachment.AttachmentId]));
    }

    [Fact]
    public void Store_enforces_bounded_attachment_count()
    {
        var store = new ConversationAttachmentStore(TimeProvider.System);
        var conversation = Guid.NewGuid();
        for (var index = 0; index < ConversationAttachmentStore.MaxAttachmentsPerConversation; index++)
        {
            store.Add("rm-demo-01", conversation, new AttachmentDraft($"note-{index}.txt", ConversationAttachmentKind.Document, "text/plain", "text", false));
        }

        Assert.Throws<AiRequestException>(() => store.Add("rm-demo-01", conversation, new AttachmentDraft("extra.txt", ConversationAttachmentKind.Document, "text/plain", "text", false)));
    }

    [Fact]
    public void Extractor_reads_utf8_markdown_and_marks_truncation()
    {
        var extractor = new AttachmentContentExtractor();
        using var text = new MemoryStream(Encoding.UTF8.GetBytes("# Meeting\nCustomer needs liquidity clarity."));
        var attachment = extractor.ExtractDocument("meeting.md", "text/markdown", text);

        Assert.Equal(ConversationAttachmentKind.Document, attachment.Kind);
        Assert.Equal("text/markdown", attachment.MimeType);
        Assert.Contains("Customer needs liquidity", attachment.NormalizedContent);
        Assert.False(attachment.IsTruncated);
    }

    [Fact]
    public void Extractor_rejects_empty_and_unsupported_documents()
    {
        var extractor = new AttachmentContentExtractor();
        using var empty = new MemoryStream();
        Assert.Throws<AiRequestException>(() => extractor.ExtractDocument("empty.txt", "text/plain", empty));
        using var unsupported = new MemoryStream(Encoding.UTF8.GetBytes("data"));
        Assert.Throws<AiRequestException>(() => extractor.ExtractDocument("sheet.xlsx", "application/octet-stream", unsupported));
    }
}
