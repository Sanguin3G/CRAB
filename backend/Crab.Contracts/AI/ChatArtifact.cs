using System.Text.Json.Serialization;

namespace Crab.Contracts.AI;

/// <summary>One structured, non-consequential work product presented during a chat turn.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(NextBestActionArtifact), "next_best_action")]
[JsonDerivedType(typeof(EmailDraftArtifact), "email_draft")]
[JsonDerivedType(typeof(CallScriptArtifact), "call_script")]
[JsonDerivedType(typeof(ReminderProposalArtifact), "reminder_proposal")]
public abstract record ChatArtifact(Guid Id);

public sealed record NextBestActionArtifact(
    Guid Id,
    string Title,
    string Rationale,
    string? SuggestedChannel,
    IReadOnlyList<string> MissingFacts,
    string? EvidenceSummary) : ChatArtifact(Id);

public sealed record EmailDraftArtifact(
    Guid Id,
    string To,
    string Subject,
    string Body) : ChatArtifact(Id);

public sealed record CallScriptArtifact(
    Guid Id,
    string Objective,
    string Opening,
    IReadOnlyList<string> KeyQuestions,
    IReadOnlyList<string> TalkingPoints,
    IReadOnlyList<string> Guardrails,
    string Closing) : ChatArtifact(Id);

public sealed record ReminderProposalArtifact(
    Guid Id,
    string Title,
    DateTimeOffset DueAtUtc,
    string? Note) : ChatArtifact(Id);
