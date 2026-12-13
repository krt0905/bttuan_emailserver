namespace EmailSender.Core.Models;

/// <summary>
/// Gmail SMTP connection settings. STARTTLS on port 587 is mandatory;
/// the application never downgrades to plaintext.
/// </summary>
public sealed class SmtpSettings
{
    public const string DefaultHost = "smtp.gmail.com";
    public const int DefaultPort = 587;

    public string Host { get; init; } = DefaultHost;

    public int Port { get; init; } = DefaultPort;
}
