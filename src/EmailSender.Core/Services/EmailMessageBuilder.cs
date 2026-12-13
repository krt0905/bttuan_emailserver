using EmailSender.Core.Models;
using MimeKit;

namespace EmailSender.Core.Services;

/// <summary>
/// Builds a standards-compliant MIME message using MimeKit.
/// Vietnamese (Unicode) subject, body and attachment filenames are handled
/// by MimeKit's built-in RFC 2047 / RFC 2231 encoding — no manual Base64
/// encoding of the whole message is performed.
/// </summary>
public static class EmailMessageBuilder
{
    /// <summary>
    /// Gmail's documented sending limit for a message (including attachments).
    /// Used to warn the user before attempting an oversized submission.
    /// </summary>
    public const long GmailMaxMessageSizeBytes = 25L * 1024 * 1024;

    public static MimeMessage Build(EmailMessageRequest request)
    {
        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(request.SenderAddress, request.SenderAddress));
        message.To.Add(new MailboxAddress(request.RecipientAddress, request.RecipientAddress));

        // MimeKit encodes non-ASCII subjects as RFC 2047 encoded-words (UTF-8).
        message.Subject = request.Subject;

        var body = new BodyBuilder
        {
            // TextBody is sent as UTF-8 (charset=utf-8) with quoted-printable
            // transfer encoding, preserving Vietnamese diacritics end-to-end.
            TextBody = request.Body,
        };

        foreach (var path in request.AttachmentPaths)
        {
            // MimeKit preserves the original filename (RFC 2231 encoded for
            // non-ASCII names such as Vietnamese filenames).
            body.Attachments.Add(path);
        }

        message.Body = body.ToMessageBody();
        return message;
    }

    /// <summary>
    /// Estimates the encoded message size to warn about Gmail's 25 MB limit.
    /// Returns null if any attachment cannot be read.
    /// </summary>
    public static long? EstimateSize(EmailMessageRequest request)
    {
        try
        {
            long total = 0;
            foreach (var path in request.AttachmentPaths)
            {
                total += new FileInfo(path).Length;
            }

            // Body + MIME overhead estimate (base64 inflates ~4/3).
            total += (request.Body.Length + request.Subject.Length) * 2 + 2048;
            return total;
        }
        catch (IOException)
        {
            return null;
        }
    }
}
