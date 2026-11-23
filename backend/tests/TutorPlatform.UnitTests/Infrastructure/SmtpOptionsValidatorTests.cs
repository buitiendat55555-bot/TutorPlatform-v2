using TutorPlatform.Infrastructure.Email;

namespace TutorPlatform.UnitTests.Infrastructure;

public class SmtpOptionsValidatorTests
{
    private static readonly SmtpOptionsValidator Validator = new();

    private static SmtpOptions Brevo() =>
        new()
        {
            Host = "smtp-relay.brevo.com",
            Port = 587,
            User = "me@example.com",
            Password = "xsmtpsib-secret-value",
            From = "no-reply@tutorplatform.example.com",
        };

    [Theory]
    [InlineData("localhost")]
    [InlineData("mailpit")]
    [InlineData("127.0.0.1")]
    [InlineData("::1")]
    [InlineData("host.docker.internal")]
    public void LocalHost_WithDefaults_IsValid(string host)
    {
        var options = new SmtpOptions { Host = host };

        options.IsLocalHost.ShouldBeTrue();
        Validator.Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Brevo_FullyConfigured_IsValid()
    {
        var options = Brevo();

        options.IsLocalHost.ShouldBeFalse();
        Validator.Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Fact]
    public void Brevo_ImplicitTlsPort465_IsValid()
    {
        var options = Brevo();
        options.Port = 465;
        options.UseSsl = true;

        Validator.Validate(null, options).Succeeded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("User")]
    [InlineData("Password")]
    [InlineData("From")]
    public void Remote_MissingRequiredField_Fails(string field)
    {
        var options = Brevo();
        switch (field)
        {
            case "User":
                options.User = null;
                break;
            case "Password":
                options.Password = " ";
                break;
            default:
                options.From = SmtpOptions.DefaultFrom;
                break;
        }

        var result = Validator.Validate(null, options);

        result.Failed.ShouldBeTrue();
        result.FailureMessage.ShouldContain($"Smtp:{field}");
    }

    [Fact]
    public void Remote_Port25_Fails()
    {
        var options = Brevo();
        options.Port = 25;

        Validator.Validate(null, options).Failed.ShouldBeTrue();
    }

    [Fact]
    public void FailureMessage_NeverContainsPassword()
    {
        var options = Brevo();
        options.User = null;

        Validator.Validate(null, options).FailureMessage!.ShouldNotContain(options.Password!);
    }
}
