using Crab.Integration.Configuration;
namespace Crab.Api.Configuration;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; init; }

    public string? Host { get; init; }

    public int Port { get; init; } = 1025;

    public EmailTlsMode TlsMode { get; init; } = EmailTlsMode.None;

    public string? FromAddress { get; init; }

    public string? FromName { get; init; }

    public string? Username { get; init; }

    public string? Password { get; init; }
}

public enum EmailTlsMode
{
    None,
    StartTls,
    SslOnConnect
}
