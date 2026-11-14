using NSubstitute;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.ConfirmEmail;
using TutorPlatform.Application.Auth.Login;
using TutorPlatform.Application.Auth.Logout;
using TutorPlatform.Application.Auth.RefreshToken;
using TutorPlatform.Application.Auth.ResendConfirmation;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Users.GetMe;

namespace TutorPlatform.UnitTests.Application.Auth;

public class LoginCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private LoginCommandHandler Handler => new(_identity, _tokens);

    private void PasswordCheckReturns(PasswordCheckResult result) =>
        _identity
            .CheckPasswordAsync(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(result);

    [Fact]
    public async Task ConfirmedUser_ReturnsTokenPair()
    {
        var user = AuthTestData.User();
        PasswordCheckReturns(PasswordCheckResult.Success(user));
        _tokens.CreateAccessToken(user).Returns(AuthTestData.Access);
        _tokens
            .IssueRefreshTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(AuthTestData.Refresh);

        var result = await Handler.Handle(new LoginCommand(" a@example.com ", "matkhau123"), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.AccessToken.ShouldBe("access-jwt");
        result.Value.RefreshToken.ShouldBe("refresh-raw");
        result.Value.User.Id.ShouldBe(user.Id);
        await _identity
            .Received(1)
            .CheckPasswordAsync("a@example.com", "matkhau123", Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task InvalidCredentials_Returns401_NoTokens()
    {
        PasswordCheckReturns(PasswordCheckResult.Invalid);

        var result = await Handler.Handle(new LoginCommand("a@example.com", "x"), Ct);

        result.Error.ShouldBe(AuthErrors.InvalidCredentials);
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
        _tokens.DidNotReceiveWithAnyArgs().CreateAccessToken(default!);
    }

    [Fact]
    public async Task LockedOut_Returns403LockedOut()
    {
        PasswordCheckReturns(PasswordCheckResult.LockedOut);

        var result = await Handler.Handle(new LoginCommand("a@example.com", "x"), Ct);

        result.Error.ShouldBe(AuthErrors.LockedOut);
        result.Error!.Type.ShouldBe(ErrorType.Forbidden);
    }

    [Fact]
    public async Task UnconfirmedEmail_CorrectPassword_Returns403EmailNotConfirmed_NoTokens()
    {
        PasswordCheckReturns(PasswordCheckResult.Success(AuthTestData.User(emailConfirmed: false)));

        var result = await Handler.Handle(new LoginCommand("a@example.com", "matkhau123"), Ct);

        result.Error.ShouldBe(AuthErrors.EmailNotConfirmed);
        await _tokens.DidNotReceiveWithAnyArgs().IssueRefreshTokenAsync(default, Ct);
    }
}

public class RefreshTokenCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private RefreshTokenCommandHandler Handler => new(_tokens, _identity);

    [Fact]
    public async Task ValidToken_ReturnsRotatedPair()
    {
        var user = AuthTestData.User();
        var family = Guid.CreateVersion7();
        _tokens
            .RotateRefreshTokenAsync("old", Arg.Any<CancellationToken>())
            .Returns(new RotatedRefreshToken(user.Id, family, AuthTestData.Refresh));
        _identity.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _tokens.CreateAccessToken(user).Returns(AuthTestData.Access);

        var result = await Handler.Handle(new RefreshTokenCommand("old"), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.RefreshToken.ShouldBe("refresh-raw");
        await _tokens.DidNotReceiveWithAnyArgs().RevokeFamilyAsync(default, Ct);
    }

    [Fact]
    public async Task TempLockedUser_StillRefreshes()
    {
        // Khoá tạm do người khác đoán sai mật khẩu không được cắt phiên đang có của chủ tài khoản.
        var user = AuthTestData.User(lockedOut: true);
        _tokens
            .RotateRefreshTokenAsync("old", Arg.Any<CancellationToken>())
            .Returns(new RotatedRefreshToken(user.Id, Guid.CreateVersion7(), AuthTestData.Refresh));
        _identity.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        _tokens.CreateAccessToken(user).Returns(AuthTestData.Access);

        var result = await Handler.Handle(new RefreshTokenCommand("old"), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _tokens.DidNotReceiveWithAnyArgs().RevokeFamilyAsync(default, Ct);
    }

    [Fact]
    public async Task RotationFails_Returns401()
    {
        _tokens
            .RotateRefreshTokenAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Result<RotatedRefreshToken>.Failure(AuthErrors.InvalidRefreshToken));

        var result = await Handler.Handle(new RefreshTokenCommand("x"), Ct);

        result.Error.ShouldBe(AuthErrors.InvalidRefreshToken);
    }

    [Theory]
    [InlineData(false, false)] // tài khoản bị xoá
    [InlineData(true, true)] // tài khoản bị admin khoá
    public async Task UnusableUser_RevokesFamily_Returns401(bool exists, bool adminLocked)
    {
        var user = AuthTestData.User(adminLocked: adminLocked);
        var family = Guid.CreateVersion7();
        _tokens
            .RotateRefreshTokenAsync("old", Arg.Any<CancellationToken>())
            .Returns(new RotatedRefreshToken(user.Id, family, AuthTestData.Refresh));
        _identity
            .FindByIdAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns(exists ? user : null);

        var result = await Handler.Handle(new RefreshTokenCommand("old"), Ct);

        result.Error.ShouldBe(AuthErrors.InvalidRefreshToken);
        await _tokens.Received(1).RevokeFamilyAsync(family, Arg.Any<CancellationToken>());
        _tokens.DidNotReceiveWithAnyArgs().CreateAccessToken(default!);
    }
}

public class LogoutCommandHandlerTests
{
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task RevokesOnlyForCurrentUser()
    {
        var userId = Guid.CreateVersion7();
        _currentUser.UserId.Returns(userId);

        var result = await new LogoutCommandHandler(_tokens, _currentUser).Handle(
            new LogoutCommand("rt"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        await _tokens
            .Received(1)
            .RevokeRefreshTokenAsync("rt", userId, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task TokenOfOtherUser_StillSucceeds()
    {
        _currentUser.UserId.Returns(Guid.CreateVersion7());
        _tokens
            .RevokeRefreshTokenAsync(
                Arg.Any<string>(),
                Arg.Any<Guid>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(false);

        var result = await new LogoutCommandHandler(_tokens, _currentUser).Handle(
            new LogoutCommand("rt-cua-nguoi-khac"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task NotAuthenticated_Returns401()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await new LogoutCommandHandler(_tokens, _currentUser).Handle(
            new LogoutCommand("rt"),
            Ct
        );

        result.Error.ShouldBe(AuthErrors.Unauthenticated);
        await _tokens.DidNotReceiveWithAnyArgs().RevokeRefreshTokenAsync(default!, default, Ct);
    }
}

public class EmailConfirmationHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly IEmailSender _email = Substitute.For<IEmailSender>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Confirm_PassesThroughIdentityResult()
    {
        var userId = Guid.CreateVersion7();
        _identity
            .ConfirmEmailAsync(userId, "tok", "matkhau123", Arg.Any<CancellationToken>())
            .Returns(Result.Success());
        _identity
            .ConfirmEmailAsync(userId, "sai", "matkhau123", Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AuthErrors.InvalidToken));
        var handler = new ConfirmEmailCommandHandler(_identity);

        (
            await handler.Handle(new ConfirmEmailCommand(userId, "tok", "matkhau123"), Ct)
        ).IsSuccess.ShouldBeTrue();
        (
            await handler.Handle(new ConfirmEmailCommand(userId, "sai", "matkhau123"), Ct)
        ).Error.ShouldBe(AuthErrors.InvalidToken);
    }

    [Fact]
    public async Task Resend_UnconfirmedUser_SendsMail()
    {
        var user = AuthTestData.User(emailConfirmed: false);
        _identity.FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _identity
            .GenerateEmailConfirmationTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns("tok");

        var result = await new ResendConfirmationCommandHandler(
            _identity,
            AuthTestData.ConfirmationSender(_identity, _email)
        ).Handle(new ResendConfirmationCommand("a@example.com"), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _email.Received(1).SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Resend_UnknownOrConfirmed_SucceedsWithoutMail(bool exists)
    {
        _identity
            .FindByEmailAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(exists ? AuthTestData.User(emailConfirmed: true) : null);

        var result = await new ResendConfirmationCommandHandler(
            _identity,
            AuthTestData.ConfirmationSender(_identity, _email)
        ).Handle(new ResendConfirmationCommand("a@example.com"), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }
}

public class GetMeQueryHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReturnsUserFromSubClaim()
    {
        var user = AuthTestData.User("Tutor");
        _currentUser.UserId.Returns(user.Id);
        _identity.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);

        var result = await new GetMeQueryHandler(
            _identity,
            _currentUser,
            Substitute.For<TutorPlatform.Application.Users.Avatar.IUserAvatars>()
        ).Handle(new GetMeQuery(), Ct);

        result.Value.ShouldBe(
            new CurrentUserDto(user.Id, user.Email, user.FullName, user.Roles, true, user.CreatedAt)
        );
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task NoUser_Returns401(bool authenticated)
    {
        _currentUser.UserId.Returns(authenticated ? Guid.CreateVersion7() : null);
        _identity
            .FindByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns((UserAccount?)null);

        var result = await new GetMeQueryHandler(
            _identity,
            _currentUser,
            Substitute.For<TutorPlatform.Application.Users.Avatar.IUserAvatars>()
        ).Handle(new GetMeQuery(), Ct);

        result.Error.ShouldBe(AuthErrors.Unauthenticated);
    }
}
