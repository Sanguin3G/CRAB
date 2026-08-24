using System.ComponentModel;
using Crab.Contracts.AI;
using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;

namespace Crab.Api.AI;

/// <summary>Non-consequential agent tools that return typed RM work products for the current turn.</summary>
public sealed class ProductivityPresentationTools(
    ChatArtifactCollector artifactCollector,
    TimeProvider timeProvider)
{
    public IList<AITool> CreateTools() =>
    [
        AIFunctionFactory.Create(
            PresentNextAction,
            name: "present_next_action",
            description: "Present a structured, grounded next-best-action work product when the RM explicitly asks what to do next. This does not execute an action."),
        AIFunctionFactory.Create(
            PresentEmailDraft,
            name: "present_email_draft",
            description: "Present an editable structured email draft. Use only for a drafting request. Do not send email, do not invent a recipient, and do not claim the email was sent."),
        AIFunctionFactory.Create(
            PresentCallScript,
            name: "present_call_script",
            description: "Present a structured RM call script. This prepares a script only and does not make a call."),
        AIFunctionFactory.Create(
            ProposeReminder,
            name: "propose_reminder",
            description: "Present a reminder proposal with an explicit future UTC due time. This does not create or persist a reminder; the RM must confirm it in the application.")
    ];

    [Description("Present a structured grounded next best action without executing it.")]
    public string PresentNextAction(
        string title,
        string rationale,
        string? suggestedChannel = null,
        IReadOnlyList<string>? missingFacts = null,
        string? evidenceSummary = null)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(rationale))
        {
            return "A next action needs both a title and rationale.";
        }

        artifactCollector.Record(
            new NextBestActionArtifact(
                Guid.NewGuid(),
                title.Trim(),
                rationale.Trim(),
                TrimOrNull(suggestedChannel),
                NormalizeItems(missingFacts),
                TrimOrNull(evidenceSummary)));
        return "The structured next-best-action artifact is ready for RM review.";
    }

    [Description("Present an editable email draft without sending it or inventing a recipient.")]
    public string PresentEmailDraft(string subject, string body)
    {
        if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(body))
        {
            return "An email draft needs both a subject and body.";
        }

        artifactCollector.Record(new EmailDraftArtifact(Guid.NewGuid(), string.Empty, subject.Trim(), body.Trim()));
        return "The editable email draft is ready. It has not been sent.";
    }

    [Description("Present a structured call script without making a call.")]
    public string PresentCallScript(
        string objective,
        string opening,
        IReadOnlyList<string>? keyQuestions,
        IReadOnlyList<string>? talkingPoints,
        IReadOnlyList<string>? guardrails,
        string closing)
    {
        if (string.IsNullOrWhiteSpace(objective)
            || string.IsNullOrWhiteSpace(opening)
            || string.IsNullOrWhiteSpace(closing))
        {
            return "A call script needs an objective, opening, and closing.";
        }

        artifactCollector.Record(
            new CallScriptArtifact(
                Guid.NewGuid(),
                objective.Trim(),
                opening.Trim(),
                NormalizeItems(keyQuestions),
                NormalizeItems(talkingPoints),
                NormalizeItems(guardrails),
                closing.Trim()));
        return "The structured call-script artifact is ready for RM review.";
    }

    [Description("Propose a future reminder with a precise UTC time; do not persist it.")]
    public string ProposeReminder(string title, DateTimeOffset dueAtUtc, string? note = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return "A reminder needs a title.";
        }

        if (dueAtUtc <= timeProvider.GetUtcNow())
        {
            return "A reminder proposal must use a future UTC due time.";
        }

        artifactCollector.Record(
            new ReminderProposalArtifact(Guid.NewGuid(), title.Trim(), dueAtUtc.ToUniversalTime(), TrimOrNull(note)));
        return "The reminder proposal is ready for RM confirmation. It has not been created.";
    }

    private static IReadOnlyList<string> NormalizeItems(IReadOnlyList<string>? values) =>
        values?
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(value => value.Trim())
            .ToArray() ?? [];

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
