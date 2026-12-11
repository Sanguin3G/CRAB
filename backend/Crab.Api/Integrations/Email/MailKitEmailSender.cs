using Crab.Api.Configuration;
using Crab.Integration.Configuration;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Crab.Api.Integrations.Email;

/// <summary>Low-volume SMTP sender; each approved message owns its short-lived connection.</summary>
public sealed class MailKitEmailSender(
    IOptions<EmailOptions> options,
    ILogger<MailKitEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions options = options.Value;

    public async Task SendAsync(ApprovedEmail email, CancellationToken cancellationToken = default)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(options.FromName ?? "CRAB", options.FromAddress!));
            message.To.Add(MailboxAddress.Parse(email.To));
            message.Subject = email.Subject;
            message.Body = new TextPart("plain") { Text = email.Body };

            using var client = new SmtpClient();
            try
            {
                await client.ConnectAsync(options.Host!, options.Port, ToSocketOptions(options.TlsMode), cancellationToken);

                if (!string.IsNullOrWhiteSpace(options.Username) && !string.IsNullOrWhiteSpace(options.Password))
                {
                    await client.AuthenticateAsync(options.Username, options.Password, cancellationToken);
                }

                await client.SendAsync(message, cancellationToken);
            }
            finally
            {
                if (client.IsConnected)
                {
                    await client.DisconnectAsync(quit: true, CancellationToken.None);
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Approved SMTP email delivery failed.");
            throw new EmailDeliveryException("The approved email could not be delivered.", exception);
        }
    }

    private static SecureSocketOptions ToSocketOptions(EmailTlsMode tlsMode) =>
        tlsMode switch
        {
            EmailTlsMode.None => SecureSocketOptions.None,
            EmailTlsMode.StartTls => SecureSocketOptions.StartTls,
            EmailTlsMode.SslOnConnect => SecureSocketOptions.SslOnConnect,
            _ => throw new ArgumentOutOfRangeException(nameof(tlsMode), tlsMode, "Unsupported SMTP TLS mode.")
        };
}

public sealed class EmailDeliveryException(string message, Exception? innerException = null)
    : Exception(message, innerException);
