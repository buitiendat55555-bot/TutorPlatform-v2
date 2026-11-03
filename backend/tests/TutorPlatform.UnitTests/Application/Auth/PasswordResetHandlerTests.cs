using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.ForgotPassword;
using TutorPlatform.Application.Auth.ResetPassword;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.UnitTests.Application.Auth;

public class ForgotPasswordCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly IEmailSender _email = Substitute.For<IEmailSender>();
    private readonly IEmailTemplates _templates = Substitute.For<IEmailTemplates>();

    public ForgotPasswordCommandHandlerTests()
    {
        _templates
            .PasswordReset(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<string>())
            .Returns(ci => new EmailMessage(
                ci.ArgAt<string>(0),
                ci.ArgAt<string>(1),
                "subject",
                "html " + ci.ArgAt<string>(3),
                "text " + ci.ArgAt<string>(3)
            ));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ForgotPasswordCommandHandler Handler =>
        new(_identity, _templates, _email, NullLogger<ForgotPasswordCommandHandler>.Instance);

    [Fact]
    public async Task ConfirmedUser_SendsResetMailWithToken()
    {
        var user = AuthTestData.User();
        _identity.FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _identity
            .GeneratePasswordResetTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns("reset-tok");

        var result = await Handler.Handle(new ForgotPasswordCommand(" a@example.com "), Ct);

        result.IsSuccess.ShouldBeTrue();
        _templates.Received(1).PasswordReset(user.Email, user.FullName, user.Id, "reset-tok");
        await _email
            .Received(1)
            .SendAsync(
                Arg.Is<EmailMessage>(m => m.To == user.Email && m.TextBody.Contains("reset-tok")),
                Arg.Any<CancellationToken>()
            );
    }

    [Theory]
    [InlineData(false)] // không tồn tại
    [InlineData(true)] // tồn tại nhưng chưa xác nhận email
    public async Task UnknownOrUnconfirmed_SucceedsWithoutMail(bool exists)
    {
        _identity
            .FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(exists ? AuthTestData.User(emailConfirmed: false) : null);

        var result = await Handler.Handle(new ForgotPasswordCommand("a@example.com"), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _identity.DidNotReceiveWithAnyArgs().GeneratePasswordResetTokenAsync(default, Ct);
        await _email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    [Fact]
    public async Task SendFailure_StillSucceeds()
    {
        var user = AuthTestData.User();
        _identity.FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(user);
        _identity
            .GeneratePasswordResetTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns("reset-tok");
        _email
            .SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        var result = await Handler.Handle(new ForgotPasswordCommand("a@example.com"), Ct);

        result.IsSuccess.ShouldBeTrue();
    }
}

public class ResetPasswordCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly PassThroughUnitOfWork _uow = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ResetPasswordCommandHandler Handler => new(_identity, _tokens, _uow);

    [Fact]
    public async Task ValidToken_ResetsPassword_AndRevokesAllRefreshTokens_InTransaction()
    {
        var userId = Guid.CreateVersion7();
        _identity
            .ResetPasswordAsync(userId, "tok", "matkhaumoi1", Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await Handler.Handle(
            new ResetPasswordCommand(userId, "tok", "matkhaumoi1"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        await _tokens.Received(1).RevokeAllRefreshTokensAsync(userId, Arg.Any<CancellationToken>());
        _uow.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task InvalidToken_Returns400_NoRevocation()
    {
        _identity
            .ResetPasswordAsync(
                Arg.Any<Guid>(),
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Result.Failure(AuthErrors.InvalidToken));

        var result = await Handler.Handle(
            new ResetPasswordCommand(Guid.CreateVersion7(), "sai", "matkhaumoi1"),
            Ct
        );

        result.Error.ShouldBe(AuthErrors.InvalidToken);
        result.Error!.Type.ShouldBe(ErrorType.Validation);
        await _tokens.DidNotReceiveWithAnyArgs().RevokeAllRefreshTokensAsync(default, Ct);
    }
}

public class PasswordResetValidatorTests
{
    private static readonly ForgotPasswordCommandValidator Forgot = new();
    private static readonly ResetPasswordCommandValidator Reset = new();

    [Theory]
    [InlineData("")]
    [InlineData("khong-email")]
    public void Forgot_BadEmail_Fails(string email) =>
        Forgot
            .Validate(new ForgotPasswordCommand(email))
            .Errors.ShouldContain(e => e.PropertyName == "Email");

    [Fact]
    public void Forgot_ValidEmail_Passes() =>
        Forgot.Validate(new ForgotPasswordCommand("a@example.com")).IsValid.ShouldBeTrue();

    [Fact]
    public void Reset_Valid_Passes() =>
        Reset
            .Validate(new ResetPasswordCommand(Guid.CreateVersion7(), "tok", "matkhau1"))
            .IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("abc1234")]
    [InlineData("abcdefgh")]
    [InlineData("12345678")]
    public void Reset_WeakPassword_Fails(string password) =>
        Reset
            .Validate(new ResetPasswordCommand(Guid.CreateVersion7(), "tok", password))
            .Errors.ShouldContain(e => e.PropertyName == "NewPassword");

    [Fact]
    public void Reset_MissingUserIdOrToken_Fails()
    {
        var errors = Reset.Validate(new ResetPasswordCommand(Guid.Empty, "", "matkhau1")).Errors;

        errors.ShouldContain(e => e.PropertyName == "UserId");
        errors.ShouldContain(e => e.PropertyName == "Token");
    }
}
