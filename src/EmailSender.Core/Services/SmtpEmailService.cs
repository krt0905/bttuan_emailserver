using EmailSender.Core.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EmailSender.Core.Services;

/// <summary>
/// Submits MIME messages to Gmail SMTP over STARTTLS using MailKit.
/// TLS is mandatory: SecureSocketOptions.StartTls is used and certificate
/// validation is never disabled. Credentials are never logged.
/// </summary>
public sealed class SmtpEmailService : IAsyncDisposable
{
    private readonly SmtpSettings _settings;

    public SmtpEmailService(SmtpSettings? settings = null)
    {
        _settings = settings ?? new SmtpSettings();
    }

    /// <summary>
    /// Connects, negotiates STARTTLS, authenticates and submits the message.
    /// Returns the server's final response text on success (e.g. "2.0.0 OK ...").
    /// </summary>
    /// <exception cref="SmtpException">SMTP protocol or authentication errors.</exception>
    /// <exception cref="AuthenticationException">Invalid credentials.</exception>
    /// <exception cref="SslHandshakeException">TLS handshake failure.</exception>
    public async Task<string> SendAsync(EmailMessageRequest request, CancellationToken cancellationToken = default)
    {
        using var client = new SmtpClient();

        // SecureSocketOptions.StartTls requires TLS before authentication;
        // MailKit will refuse to authenticate over a plaintext connection.
        await client.ConnectAsync(_settings.Host, _settings.Port, SecureSocketOptions.StartTls, cancellationToken);

        try
        {
            // XOAUTH2 is not used; the App Password is used with the PLAIN/LOGIN
            // mechanism over the TLS-protected channel.
            await client.AuthenticateAsync(request.SenderAddress, request.AppPassword, cancellationToken);

            var message = EmailMessageBuilder.Build(request);
            var result = await client.SendAsync(new MailKit.SendRequest(message), cancellationToken);
            var response = result.ResponseText;

            await client.DisconnectAsync(quit: true, cancellationToken);
            return response;
        }
        finally
        {
            if (client.IsConnected)
            {
                try
                {
                    await client.DisconnectAsync(quit: true, CancellationToken.None);
                }
                catch
                {
                    // Best-effort cleanup; the original exception must propagate.
                }
            }
        }
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
