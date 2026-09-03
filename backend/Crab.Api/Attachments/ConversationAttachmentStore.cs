using System.Collections.Concurrent;
using Crab.Api.AI;
using Crab.Contracts.AI;

namespace Crab.Api.Attachments;

/// <summary>Process-local, conversation-owned supplemental material. It never retains raw uploads.</summary>
public interface IConversationAttachmentStore
{
    ConversationAttachmentReference Add(string userId, Guid conversationId, AttachmentDraft draft);
    bool TryGet(string userId, Guid conversationId, Guid attachmentId, out StoredConversationAttachment? attachment);
    IReadOnlyList<StoredConversationAttachment> GetMany(string userId, Guid conversationId, IReadOnlyList<Guid> attachmentIds);
    bool Remove(string userId, Guid conversationId, Guid attachmentId);
    void RemoveConversation(Guid conversationId);
}

public sealed record AttachmentDraft(
    string FileName,
    ConversationAttachmentKind Kind,
    string MimeType,
    string NormalizedContent,
    bool IsTruncated,
    string? TranscriptionProvider = null);

public sealed record StoredConversationAttachment(
    ConversationAttachmentReference Reference,
    string OwnerId,
    Guid ConversationId,
    string NormalizedContent,
    DateTimeOffset CreatedAtUtc);

public sealed class ConversationAttachmentStore(TimeProvider timeProvider) : IConversationAttachmentStore
{
    public const int MaxAttachmentsPerConversation = 5;
    private readonly ConcurrentDictionary<Guid, ConcurrentDictionary<Guid, StoredConversationAttachment>> buckets = new();

    public ConversationAttachmentReference Add(string userId, Guid conversationId, AttachmentDraft draft)
    {
        var bucket = buckets.GetOrAdd(conversationId, _ => new ConcurrentDictionary<Guid, StoredConversationAttachment>());
        if (bucket.Count >= MaxAttachmentsPerConversation)
        {
            throw new AiRequestException($"A conversation can have at most {MaxAttachmentsPerConversation} temporary attachments.");
        }

        var reference = new ConversationAttachmentReference(Guid.NewGuid(), draft.FileName, draft.Kind, draft.MimeType, draft.IsTruncated, draft.TranscriptionProvider);
        var stored = new StoredConversationAttachment(reference, userId, conversationId, draft.NormalizedContent, timeProvider.GetUtcNow());
        if (!bucket.TryAdd(reference.AttachmentId, stored))
        {
            throw new AiRequestException("The attachment could not be stored.");
        }

        return reference;
    }

    public bool TryGet(string userId, Guid conversationId, Guid attachmentId, out StoredConversationAttachment? attachment)
    {
        attachment = null;
        return buckets.TryGetValue(conversationId, out var bucket)
               && bucket.TryGetValue(attachmentId, out var candidate)
               && string.Equals(candidate.OwnerId, userId, StringComparison.Ordinal)
               && candidate.ConversationId == conversationId
               && (attachment = candidate) is not null;
    }

    public IReadOnlyList<StoredConversationAttachment> GetMany(string userId, Guid conversationId, IReadOnlyList<Guid> attachmentIds)
    {
        var distinct = attachmentIds.Distinct().ToArray();
        var result = new List<StoredConversationAttachment>(distinct.Length);
        foreach (var id in distinct)
        {
            if (!TryGet(userId, conversationId, id, out var attachment) || attachment is null)
            {
                throw new AiRequestException("One or more temporary attachments are unavailable for this conversation.");
            }

            result.Add(attachment);
        }

        return result;
    }

    public bool Remove(string userId, Guid conversationId, Guid attachmentId) =>
        TryGet(userId, conversationId, attachmentId, out _) &&
        buckets.TryGetValue(conversationId, out var bucket) && bucket.TryRemove(attachmentId, out _);

    public void RemoveConversation(Guid conversationId) => buckets.TryRemove(conversationId, out _);
}
