namespace EmailSender.Core.Models;

/// <summary>
/// Represents a request to send an email, collected from the UI.
/// Contains no credentials — credentials are supplied separately at send time.
/// </summary>
public sealed record EmailMessageRequest
{
    public string SenderAddress { get; init; } = string.Empty;

    public string AppPassword { get; init; } = string.Empty;

    public string RecipientAddress { get; init; } = string.Empty;

    public string Subject { get; init; } = string.Empty;

    public string Body { get; init; } = string.Empty;

    /// <summary>Full paths of files to attach. May be empty.</summary>
    public IReadOnlyList<string> AttachmentPaths { get; init; } = Array.Empty<string>();
}
