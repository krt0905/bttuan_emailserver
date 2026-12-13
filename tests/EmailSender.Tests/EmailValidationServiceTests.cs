using EmailSender.Core.Models;
using EmailSender.Core.Validation;
using Xunit;

namespace EmailSender.Tests;

/// <summary>Test Group A: input validation.</summary>
public class EmailValidationServiceTests
{
    private static EmailMessageRequest ValidRequest() => new()
    {
        SenderAddress = "sender@gmail.com",
        AppPassword = "abcd efgh ijkl mnop",
        RecipientAddress = "recipient@example.com",
        Subject = "Báo cáo bài tập",
        Body = "Xin chào, đây là nội dung kiểm thử.",
    };

    [Fact]
    public void EmptyRecipient_IsRejected()
    {
        var request = ValidRequest() with { RecipientAddress = "" };
        Assert.Contains(request.RecipientAddress, string.Empty);
        Assert.NotEmpty(EmailValidationService.Validate(request));
    }

    [Fact]
    public void InvalidRecipient_IsRejected()
    {
        var request = ValidRequest() with { RecipientAddress = "not-an-email" };
        Assert.NotEmpty(EmailValidationService.Validate(request));
    }

    [Fact]
    public void EmptySender_IsRejected()
    {
        var request = ValidRequest() with { SenderAddress = "" };
        Assert.NotEmpty(EmailValidationService.Validate(request));
    }

    [Fact]
    public void InvalidSender_IsRejected()
    {
        var request = ValidRequest() with { SenderAddress = "sender@@gmail" };
        Assert.NotEmpty(EmailValidationService.Validate(request));
    }

    [Fact]
    public void MissingAppPassword_IsRejected()
    {
        var request = ValidRequest() with { AppPassword = "" };
        Assert.NotEmpty(EmailValidationService.Validate(request));
    }

    [Fact]
    public void ValidInput_Passes()
    {
        Assert.Empty(EmailValidationService.Validate(ValidRequest()));
    }

    [Theory]
    [InlineData("user@gmail.com", true)]
    [InlineData("nguyen.van.a@uit.edu.vn", true)]
    [InlineData("plainaddress", false)]
    [InlineData("a@b", true)]
    [InlineData("", false)]
    public void IsValidEmailAddress_BehavesAsExpected(string address, bool expected)
    {
        Assert.Equal(expected, EmailValidationService.IsValidEmailAddress(address));
    }

    [Fact]
    public void Redact_HidesLocalPart()
    {
        var redacted = EmailValidationService.Redact("someuser@gmail.com");
        Assert.DoesNotContain("someuser", redacted);
        Assert.Contains("@gmail.com", redacted);
    }
}
