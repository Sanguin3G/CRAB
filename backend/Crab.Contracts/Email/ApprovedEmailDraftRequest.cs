using System.ComponentModel.DataAnnotations;

namespace Crab.Contracts.Email;

/// <summary>Exact email content explicitly approved by the relationship manager.</summary>
public sealed class ApprovedEmailDraftRequest
{
    public Guid ConversationId { get; init; }

    public Guid ArtifactId { get; init; }

    [Required]
    [EmailAddress]
    [MaxLength(320)]
    public string To { get; init; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Subject { get; init; } = string.Empty;

    [Required]
    [MaxLength(10000)]
    public string Body { get; init; } = string.Empty;
}

public sealed record ApprovedEmailDraftResult(DateTimeOffset SentAtUtc);
