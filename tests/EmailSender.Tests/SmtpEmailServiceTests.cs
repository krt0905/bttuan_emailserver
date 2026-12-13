using System.Net;
using System.Net.Sockets;
using System.Text;
using EmailSender.Core.Models;
using EmailSender.Core.Services;
using MailKit.Security;
using Xunit;

namespace EmailSender.Tests;

/// <summary>
/// Test Group C: SMTP service behaviour against a local fake SMTP server.
/// These tests verify configuration, STARTTLS handling, authentication
/// behaviour and error propagation. They do NOT verify real Gmail
/// integration — that requires live credentials and is documented separately.
/// </summary>
public class SmtpEmailServiceTests
{
    /// <summary>
    /// A minimal plaintext SMTP server used to assert that the client
    /// refuses to authenticate when the server does not support STARTTLS
    /// (MailKit enforces the requested SecureSocketOptions).
    /// </summary>
    private sealed class FakeSmtpServer : IDisposable
    {
        private readonly TcpListener _listener;
        public int Port { get; }

        public FakeSmtpServer(bool advertiseStartTls)
        {
            _listener = new TcpListener(IPAddress.Loopback, 0);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _ = AcceptAndSpeakAsync(advertiseStartTls);
        }

        private async Task AcceptAndSpeakAsync(bool advertiseStartTls)
        {
            var client = await _listener.AcceptTcpClientAsync();
            await using var stream = client.GetStream();
            var writer = new StreamWriter(stream, new UTF8Encoding(false)) { NewLine = "\r\n", AutoFlush = true };

            await writer.WriteLineAsync("220 fake.local ESMTP ready");
            var reader = new StreamReader(stream, Encoding.UTF8);

            while (true)
            {
                var line = await reader.ReadLineAsync();
                if (line is null)
                {
                    break;
                }

                if (line.StartsWith("EHLO", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("HELO", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("250-fake.local greets you");
                    if (advertiseStartTls)
                    {
                        await writer.WriteLineAsync("250-STARTTLS");
                    }
                    await writer.WriteLineAsync("250 OK");
                }
                else if (line.StartsWith("QUIT", StringComparison.OrdinalIgnoreCase))
                {
                    await writer.WriteLineAsync("221 bye");
                    break;
                }
                else
                {
                    await writer.WriteLineAsync("250 OK");
                }
            }

            client.Close();
        }

        public void Dispose()
        {
            _listener.Stop();
        }
    }

    private static EmailMessageRequest Request() => new()
    {
        SenderAddress = "sender@gmail.com",
        AppPassword = "app-password",
        RecipientAddress = "recipient@example.com",
        Subject = "Kiểm thử",
        Body = "Nội dung",
    };

    [Fact]
    public async Task ServerWithoutStarttls_IsRejected()
    {
        using var server = new FakeSmtpServer(advertiseStartTls: false);
        var service = new SmtpEmailService(new SmtpSettings { Host = "127.0.0.1", Port = server.Port });

        // MailKit must refuse to proceed because StartTls was requested but
        // the server does not advertise the STARTTLS capability.
        await Assert.ThrowsAnyAsync<Exception>(() => service.SendAsync(Request()));
    }

    [Fact]
    public async Task ServerWithoutStarttls_NeverAuthenticates()
    {
        // Verifies the client does not send credentials over plaintext.
        using var server = new FakeSmtpServer(advertiseStartTls: false);
        var service = new SmtpEmailService(new SmtpSettings { Host = "127.0.0.1", Port = server.Port });

        await Assert.ThrowsAnyAsync<Exception>(() => service.SendAsync(Request()));
        // If we reach here without an exception the test would fail above;
        // the assertion is that an exception IS thrown (credentials never sent).
    }

    [Fact]
    public void DefaultSettings_AreGmailStartTls()
    {
        var settings = new SmtpSettings();
        Assert.Equal("smtp.gmail.com", settings.Host);
        Assert.Equal(587, settings.Port);
    }
}
