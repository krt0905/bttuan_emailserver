using EmailSender.Core.Models;
using EmailSender.Core.Services;
using MimeKit;
using Xunit;

namespace EmailSender.Tests;

/// <summary>Test Group B: MIME construction with Vietnamese Unicode content.</summary>
public class EmailMessageBuilderTests : IDisposable
{
    private readonly string _tempDir;

    public EmailMessageBuilderTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "emailsender-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    private static EmailMessageRequest BaseRequest() => new()
    {
        SenderAddress = "sender@gmail.com",
        AppPassword = "app-password",
        RecipientAddress = "recipient@example.com",
        Subject = "Báo cáo bài tập truyền thông Email Server",
        Body = "Xin chào,\n\nĐây là email kiểm thử chức năng gửi thư\ncó dấu tiếng Việt.\n\nTrân trọng.",
    };

    [Fact]
    public void VietnameseSubject_IsPreserved()
    {
        var message = EmailMessageBuilder.Build(BaseRequest());
        Assert.Equal("Báo cáo bài tập truyền thông Email Server", message.Subject);
    }

    [Fact]
    public void VietnameseBody_IsUtf8Encoded()
    {
        var request = BaseRequest();
        var message = EmailMessageBuilder.Build(request);

        var text = (TextPart)message.Body;
        Assert.Equal("utf-8", text.ContentType.Charset, ignoreCase: true);
        Assert.Equal(request.Body.Replace("\n", "\r\n"), text.Text);
    }

    [Fact]
    public void SenderAndRecipient_AreSet()
    {
        var message = EmailMessageBuilder.Build(BaseRequest());
        Assert.Contains("sender@gmail.com", message.From[0].ToString());
        Assert.Contains("recipient@example.com", message.To[0].ToString());
    }

    [Fact]
    public void Attachment_IsIncluded()
    {
        var path = Path.Combine(_tempDir, "tailieu.pdf");
        File.WriteAllBytes(path, new byte[] { 0x25, 0x50, 0x44, 0x46, 0x2D }); // "%PDF-"

        var request = BaseRequest() with { AttachmentPaths = new[] { path } };
        var message = EmailMessageBuilder.Build(request);

        var attachment = message.Attachments.OfType<MimePart>().Single();
        Assert.Equal("tailieu.pdf", attachment.FileName);
    }

    [Fact]
    public void VietnameseAttachmentFilename_IsPreserved()
    {
        var path = Path.Combine(_tempDir, "báocáo_tiếngViệt.txt");
        File.WriteAllText(path, "nội dung tiếng Việt", System.Text.Encoding.UTF8);

        var request = BaseRequest() with { AttachmentPaths = new[] { path } };
        var message = EmailMessageBuilder.Build(request);

        var attachment = message.Attachments.OfType<MimePart>().Single();
        Assert.Equal("báocáo_tiếngViệt.txt", attachment.FileName);
    }

    [Fact]
    public void MultipleAttachments_AreAllIncluded()
    {
        var p1 = Path.Combine(_tempDir, "a.txt");
        var p2 = Path.Combine(_tempDir, "b.png");
        File.WriteAllText(p1, "hello");
        File.WriteAllBytes(p2, new byte[] { 0x89, 0x50, 0x4E, 0x47 });

        var request = BaseRequest() with { AttachmentPaths = new[] { p1, p2 } };
        var message = EmailMessageBuilder.Build(request);

        Assert.Equal(2, message.Attachments.Count());
    }

    [Fact]
    public void MissingAttachmentFile_Throws()
    {
        var request = BaseRequest() with
        {
            AttachmentPaths = new[] { Path.Combine(_tempDir, "khong-ton-tai.txt") },
        };

        Assert.Throws<FileNotFoundException>(() => EmailMessageBuilder.Build(request));
    }

    [Fact]
    public void EstimateSize_IncludesAttachmentSize()
    {
        var path = Path.Combine(_tempDir, "data.bin");
        File.WriteAllBytes(path, new byte[10_000]);

        var request = BaseRequest() with { AttachmentPaths = new[] { path } };
        var estimate = EmailMessageBuilder.EstimateSize(request);

        Assert.NotNull(estimate);
        Assert.True(estimate >= 10_000);
    }
}
