namespace Crab.Api.AI;

public sealed record AiAuditEvent(
    Guid ConversationId,
    string EventType,
    DateTimeOffset OccurredAtUtc,
    string? Provider = null,
    string? ModelProfile = null,
    string? ModelId = null,
    string? ToolName = null,
    long? DurationMs = null,
    bool Success = true,
    string? ErrorType = null,
    int? InputTokens = null,
    int? OutputTokens = null,
    string? ReferenceId = null);
