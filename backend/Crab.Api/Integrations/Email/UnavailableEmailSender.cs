namespace Crab.Api.Integrations.Email;

public sealed class UnavailableEmailSender : IEmailSender
{
    public Task SendAsync(ApprovedEmail email, CancellationToken cancellationToken = default) =>
        Task.FromException(new EmailDeliveryException("Email delivery is not configured."));
}
