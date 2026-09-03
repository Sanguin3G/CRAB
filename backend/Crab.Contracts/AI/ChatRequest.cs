using System.ComponentModel.DataAnnotations;

namespace Crab.Contracts.AI;

public sealed class ChatRequest
{
    public Guid? ConversationId { get; init; }

    [Required]
    [MaxLength(2000)]
    public string Message { get; init; } = string.Empty;

    public CrabModelProfile ModelProfile { get; init; } = CrabModelProfile.Economy;

    public ReasoningPreference Reasoning { get; init; } = ReasoningPreference.Automatic;

    /// <summary>Opaque, temporary attachment references owned by this conversation.</summary>
    public IReadOnlyList<Guid> AttachmentIds { get; init; } = [];
}
