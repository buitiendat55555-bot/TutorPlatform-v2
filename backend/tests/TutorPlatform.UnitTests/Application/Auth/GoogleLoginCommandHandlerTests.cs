using NSubstitute;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.GoogleLogin;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Students;

namespace TutorPlatform.UnitTests.Application.Auth;

public class GoogleLoginCommandHandlerTests
{
    private const string IdToken = "id-token";

    private static readonly GoogleUserInfo Google = new(
        "sub-1",
        "a@example.com",
        true,
        "Nguyễn Văn Google"
    );

    private readonly IGoogleTokenVerifier _verifier = Substitute.For<IGoogleTokenVerifier>();
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly IAccessTokenInvalidator _invalidator =
        Substitute.For<IAccessTokenInvalidator>();
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly PassThroughUnitOfWork _uow = new();

    public GoogleLoginCommandHandlerTests()
    {
        _verifier.IsEnabled.Returns(true);
        _verifier.VerifyAsync(IdToken, Arg.Any<CancellationToken>()).Returns(Google);
        _tokens.CreateAccessToken(Arg.Any<UserAccount>()).Returns(AuthTestData.Access);
        _tokens
            .IssueRefreshTokenAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(AuthTestData.Refresh);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private GoogleLoginCommandHandler Handler =>
        new(_verifier, _identity, _tokens, _invalidator, _db, _uow);

    private static ExternalLogin ExpectedLogin => new("Google", "sub-1", "Google");

    [Fact]
    public async Task Disabled_ReturnsGoogleDisabled_WithoutVerifying()
    {
        _verifier.IsEnabled.Returns(false);

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.Error.ShouldBe(AuthErrors.GoogleDisabled);
        result.Error!.Type.ShouldBe(ErrorType.NotFound);
        await _verifier.DidNotReceiveWithAnyArgs().VerifyAsync(default!, Ct);
    }

    [Fact]
    public async Task InvalidToken_Returns401()
    {
        _verifier
            .VerifyAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns((GoogleUserInfo?)null);

        var result = await Handler.Handle(new GoogleLoginCommand("x", null), Ct);

        result.Error.ShouldBe(AuthErrors.InvalidGoogleToken);
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public async Task EmailNotVerified_Returns401_WithoutTouchingAccounts()
    {
        _verifier
            .VerifyAsync(IdToken, Arg.Any<CancellationToken>())
            .Returns(Google with { EmailVerified = false });

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.Error.ShouldBe(AuthErrors.InvalidGoogleToken);
        await _identity.DidNotReceiveWithAnyArgs().FindByLoginAsync(default!, default!, Ct);
        await _identity.DidNotReceiveWithAnyArgs().FindByEmailAsync(default!, Ct);
    }

    [Fact]
    public async Task ExistingLogin_SignsIn_WithoutCreatingOrLinking()
    {
        var user = AuthTestData.User();
        _identity.FindByLoginAsync("Google", "sub-1", Arg.Any<CancellationToken>()).Returns(user);

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, "Tutor"), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.User.Id.ShouldBe(user.Id);
        result.Value.AccessToken.ShouldBe("access-jwt");
        await _identity
            .DidNotReceiveWithAnyArgs()
            .CreateExternalUserAsync(default!, Arg.Any<CancellationToken>());
        await _identity
            .DidNotReceiveWithAnyArgs()
            .AddLoginAsync(default, default!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExistingLogin_TempLockedByWrongPasswords_StillSignsIn()
    {
        // Khoá tạm do nhập sai mật khẩu (ai biết email cũng gây ra được) không được chặn người dùng Google.
        _identity
            .FindByLoginAsync("Google", "sub-1", Arg.Any<CancellationToken>())
            .Returns(AuthTestData.User(lockedOut: true));

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task ExistingLogin_LockedByAdmin_Returns403_NoTokens()
    {
        _identity
            .FindByLoginAsync("Google", "sub-1", Arg.Any<CancellationToken>())
            .Returns(AuthTestData.User(adminLocked: true));

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.Error.ShouldBe(AuthErrors.LockedOut);
        _tokens.DidNotReceiveWithAnyArgs().CreateAccessToken(default!);
    }

    [Fact]
    public async Task ConfirmedUserWithSameEmail_LinksLogin_AndSignsIn()
    {
        var user = AuthTestData.User();
        _identity.FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _identity
            .AddLoginAsync(user.Id, ExpectedLogin, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.User.Id.ShouldBe(user.Id);
        await _identity
            .Received(1)
            .AddLoginAsync(user.Id, ExpectedLogin, Arg.Any<CancellationToken>());
        await _identity
            .DidNotReceiveWithAnyArgs()
            .ConfirmEmailAndRemovePasswordAsync(default, Arg.Any<CancellationToken>());
        _uow.Calls.ShouldBe(1);
    }

    [Fact]
    public async Task UnconfirmedUserWithSameEmail_ConfirmsAndRemovesPassword_ThenLinks()
    {
        var unconfirmed = AuthTestData.User(emailConfirmed: false);
        var confirmed = unconfirmed with { EmailConfirmed = true };
        _identity
            .FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>())
            .Returns(unconfirmed);
        _identity
            .ConfirmEmailAndRemovePasswordAsync(unconfirmed.Id, Arg.Any<CancellationToken>())
            .Returns(confirmed);
        _identity
            .AddLoginAsync(unconfirmed.Id, ExpectedLogin, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _identity
            .Received(1)
            .ConfirmEmailAndRemovePasswordAsync(unconfirmed.Id, Arg.Any<CancellationToken>());
        await _identity
            .Received(1)
            .AddLoginAsync(unconfirmed.Id, ExpectedLogin, Arg.Any<CancellationToken>());
        _tokens.Received(1).CreateAccessToken(confirmed);
        // Stamp đã đổi khi xoá mật khẩu: xoá đệm kiểm tra thu hồi để token cũ/mới đúng ngay.
        _invalidator.Received(1).Invalidate(unconfirmed.Id);
    }

    [Fact]
    public async Task TempLockedUserWithSameEmail_LinksAndSignsIn()
    {
        var user = AuthTestData.User(lockedOut: true);
        _identity.FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _identity
            .AddLoginAsync(user.Id, ExpectedLogin, Arg.Any<CancellationToken>())
            .Returns(Result.Success());

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public async Task AdminLockedUserWithSameEmail_Returns403_WithoutLinking()
    {
        _identity
            .FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>())
            .Returns(AuthTestData.User(adminLocked: true));

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.Error.ShouldBe(AuthErrors.LockedOut);
        await _identity
            .DidNotReceiveWithAnyArgs()
            .AddLoginAsync(default, default!, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task LinkFails_ReturnsError_NoTokens()
    {
        var user = AuthTestData.User();
        _identity.FindByEmailAsync("a@example.com", Arg.Any<CancellationToken>()).Returns(user);
        _identity
            .AddLoginAsync(user.Id, ExpectedLogin, Arg.Any<CancellationToken>())
            .Returns(Result.Failure(AuthErrors.ExternalLoginConflict));

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        result.Error.ShouldBe(AuthErrors.ExternalLoginConflict);
        _tokens.DidNotReceiveWithAnyArgs().CreateAccessToken(default!);
    }

    [Theory]
    [InlineData(null, "Student")]
    [InlineData("", "Student")]
    [InlineData("student", "Student")]
    [InlineData("Tutor", "Tutor")]
    public async Task NewUser_CreatedWithRole_InTransaction(string? role, string expectedRole)
    {
        var created = AuthTestData.User(expectedRole);
        _identity
            .CreateExternalUserAsync(
                Arg.Any<NewExternalUserAccount>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(created);
        _identity
            .When(i =>
                i.CreateExternalUserAsync(
                    Arg.Any<NewExternalUserAccount>(),
                    Arg.Any<CancellationToken>()
                )
            )
            .Do(_ => _uow.Observe("CreateUser"));
        _db.When(d => d.Add(Arg.Any<StudentProfile>())).Do(_ => _uow.Observe("Add"));
        _db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                _uow.Observe("SaveChanges");
                return 1;
            });

        var result = await Handler.Handle(new GoogleLoginCommand(IdToken, role), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _identity
            .Received(1)
            .CreateExternalUserAsync(
                new NewExternalUserAccount(
                    "a@example.com",
                    "Nguyễn Văn Google",
                    expectedRole,
                    ExpectedLogin
                ),
                Arg.Any<CancellationToken>()
            );
        _uow.Calls.ShouldBe(1);
        if (expectedRole == "Student")
        {
            _db.Received(1).Add(Arg.Is<StudentProfile>(p => p.UserId == created.Id));
            await _db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
            _uow.ShouldHaveRunInTransaction("CreateUser", "Add", "SaveChanges");
        }
        else
        {
            _db.DidNotReceive().Add(Arg.Any<StudentProfile>());
            await _db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
            _uow.ShouldHaveRunInTransaction("CreateUser");
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task NewUser_WithoutGoogleName_UsesEmailLocalPart(string? name)
    {
        _verifier
            .VerifyAsync(IdToken, Arg.Any<CancellationToken>())
            .Returns(Google with { Name = name });
        _identity
            .CreateExternalUserAsync(
                Arg.Any<NewExternalUserAccount>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(AuthTestData.User());

        await Handler.Handle(new GoogleLoginCommand(IdToken, null), Ct);

        await _identity
            .Received(1)
            .CreateExternalUserAsync(
                Arg.Is<NewExternalUserAccount>(u => u.FullName == "a"),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public void Validator_RejectsAdminRole_AndEmptyToken()
    {
        var validator = new GoogleLoginCommandValidator();

        validator
            .Validate(new GoogleLoginCommand(IdToken, "Admin"))
            .Errors.ShouldContain(e => e.PropertyName == "Role");
        validator
            .Validate(new GoogleLoginCommand("", null))
            .Errors.ShouldContain(e => e.PropertyName == "IdToken");
        validator
            .Validate(new GoogleLoginCommand(new string('a', 10_000), null))
            .Errors.ShouldContain(e => e.PropertyName == "IdToken");
        validator.Validate(new GoogleLoginCommand(IdToken, null)).IsValid.ShouldBeTrue();
        validator.Validate(new GoogleLoginCommand(IdToken, "tutor")).IsValid.ShouldBeTrue();
    }
}
