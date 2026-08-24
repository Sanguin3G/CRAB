namespace Crab.Api.Integrations.Email;

public interface IEmailSender
{
    Task SendAsync(ApprovedEmail email, CancellationToken cancellationToken = default);
}

public sealed record ApprovedEmail(string To, string Subject, string Body);
