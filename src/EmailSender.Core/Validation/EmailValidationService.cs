using System.Net.Mail;
using EmailSender.Core.Models;

namespace EmailSender.Core.Validation;

/// <summary>
/// Validates user input before any network connection is attempted.
/// Returns a list of human-readable error messages (empty when valid).
/// </summary>
public static class EmailValidationService
{
    public static IReadOnlyList<string> Validate(EmailMessageRequest request)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(request.SenderAddress))
        {
            errors.Add("Địa chỉ Gmail người gửi không được để trống. / Sender address is required.");
        }
        else if (!IsValidEmailAddress(request.SenderAddress))
        {
            errors.Add($"Địa chỉ người gửi không hợp lệ: '{Redact(request.SenderAddress)}'. / Invalid sender address.");
        }

        if (string.IsNullOrWhiteSpace(request.AppPassword))
        {
            errors.Add("Mật khẩu ứng dụng (App Password) không được để trống. / App Password is required.");
        }

        if (string.IsNullOrWhiteSpace(request.RecipientAddress))
        {
            errors.Add("Địa chỉ người nhận không được để trống. / Recipient address is required.");
        }
        else if (!IsValidEmailAddress(request.RecipientAddress))
        {
            errors.Add($"Địa chỉ người nhận không hợp lệ: '{Redact(request.RecipientAddress)}'. / Invalid recipient address.");
        }

        if (string.IsNullOrWhiteSpace(request.Subject))
        {
            errors.Add("Tiêu đề email không được để trống. / Subject is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Body))
        {
            errors.Add("Nội dung email không được để trống. / Body is required.");
        }

        foreach (var path in request.AttachmentPaths)
        {
            var attachmentError = ValidateAttachment(path);
            if (attachmentError is not null)
            {
                errors.Add(attachmentError);
            }
        }

        return errors;
    }

    /// <summary>Validates a single attachment path. Returns an error message or null when valid.</summary>
    public static string? ValidateAttachment(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "Đường dẫn tệp đính kèm trống. / Attachment path is empty.";
        }

        if (!File.Exists(path))
        {
            return $"Tệp đính kèm không tồn tại: '{path}'. / Attachment file does not exist.";
        }

        try
        {
            using var stream = File.OpenRead(path);
            // Touch the stream to confirm the file is readable.
            _ = stream.ReadByte();
        }
        catch (UnauthorizedAccessException)
        {
            return $"Không có quyền đọc tệp: '{path}'. / Access to the attachment is denied.";
        }
        catch (IOException ex)
        {
            return $"Không thể đọc tệp đính kèm: '{path}' ({ex.Message}). / Attachment read error.";
        }

        return null;
    }

    public static bool IsValidEmailAddress(string address)
    {
        if (string.IsNullOrWhiteSpace(address) || address.Length > 254)
        {
            return false;
        }

        try
        {
            _ = new MailAddress(address);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// Redacts most of an email address so error messages never reveal the full address.
    /// Keeps the domain part for diagnostics.
    /// </summary>
    public static string Redact(string address)
    {
        var atIndex = address.IndexOf('@');
        if (atIndex <= 0)
        {
            return "***";
        }

        var local = address[..atIndex];
        var prefix = local.Length <= 2 ? "*" : $"{local[..2]}***";
        return $"{prefix}{address[atIndex..]}";
    }
}
