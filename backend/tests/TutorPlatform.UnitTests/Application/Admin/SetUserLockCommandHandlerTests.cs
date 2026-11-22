using NSubstitute;
using TutorPlatform.Application.Admin;
using TutorPlatform.Application.Admin.Users.SetUserLock;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.UnitTests.Application.Auth;

namespace TutorPlatform.UnitTests.Application.Admin;

public class SetUserLockCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly IAccessTokenInvalidator _accessTokens =
        Substitute.For<IAccessTokenInvalidator>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly PassThroughUnitOfWork _unitOfWork = new();
    private readonly Guid _adminId = Guid.CreateVersion7();

    public SetUserLockCommandHandlerTests()
    {
        _currentUser.UserId.Returns(_adminId);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private SetUserLockCommandHandler Handler =>
        new(_identity, _tokens, _accessTokens, _currentUser, _unitOfWork);

    [Fact]
    public void Validator_EmptyUserId_Fails() =>
        new SetUserLockCommandValidator()
            .Validate(new SetUserLockCommand(Guid.Empty, Lock: true))
            .Errors.ShouldContain(e => e.PropertyName == nameof(SetUserLockCommand.UserId));

    [Fact]
    public async Task Lock_Student_LocksAndRevokesAllRefreshTokens_InTransaction()
    {
        var user = UserFound("Student");
        _identity
            .When(i => i.LockUntilUnlockedAsync(user.Id, Arg.Any<CancellationToken>()))
            .Do(_ => _unitOfWork.Observe("Lock"));
        _tokens
            .When(t => t.RevokeAllRefreshTokensAsync(user.Id, Arg.Any<CancellationToken>()))
            .Do(_ => _unitOfWork.Observe("RevokeAll"));

        var result = await Handler.Handle(new SetUserLockCommand(user.Id, Lock: true), Ct);

        result.IsSuccess.ShouldBeTrue();
        _unitOfWork.Calls.ShouldBe(1);
        await _identity.Received(1).LockUntilUnlockedAsync(user.Id, Arg.Any<CancellationToken>());
        await _tokens
            .Received(1)
            .RevokeAllRefreshTokensAsync(user.Id, Arg.Any<CancellationToken>());
        _unitOfWork.ShouldHaveRunInTransaction("Lock", "RevokeAll");
        _accessTokens.Received(1).Invalidate(user.Id);
    }

    [Fact]
    public async Task Lock_Self_ReturnsCannotLockSelf()
    {
        var result = await Handler.Handle(new SetUserLockCommand(_adminId, Lock: true), Ct);

        result.Error.ShouldBe(AdminErrors.CannotLockSelf);
        await _identity.DidNotReceiveWithAnyArgs().LockUntilUnlockedAsync(default, Ct);
    }

    [Fact]
    public async Task Lock_OtherAdmin_ReturnsCannotLockAdmin()
    {
        var other = UserFound("Admin");

        var result = await Handler.Handle(new SetUserLockCommand(other.Id, Lock: true), Ct);

        result.Error.ShouldBe(AdminErrors.CannotLockAdmin);
        await _identity.DidNotReceiveWithAnyArgs().LockUntilUnlockedAsync(default, Ct);
        await _tokens.DidNotReceiveWithAnyArgs().RevokeAllRefreshTokensAsync(default, Ct);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task UnknownUser_ReturnsUserNotFound(bool lockUser)
    {
        var result = await Handler.Handle(
            new SetUserLockCommand(Guid.CreateVersion7(), lockUser),
            Ct
        );

        result.Error.ShouldBe(AdminErrors.UserNotFound);
    }

    [Fact]
    public async Task Unlock_UnlocksWithoutRevokingTokens()
    {
        var user = UserFound("Tutor", lockedOut: true);

        var result = await Handler.Handle(new SetUserLockCommand(user.Id, Lock: false), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _identity.Received(1).UnlockAsync(user.Id, Arg.Any<CancellationToken>());
        await _tokens.DidNotReceiveWithAnyArgs().RevokeAllRefreshTokensAsync(default, Ct);
        _accessTokens.Received(1).Invalidate(user.Id);
    }

    [Fact]
    public async Task Unlock_OtherAdmin_IsAllowed()
    {
        var other = UserFound("Admin", lockedOut: true);

        var result = await Handler.Handle(new SetUserLockCommand(other.Id, Lock: false), Ct);

        result.IsSuccess.ShouldBeTrue();
        await _identity.Received(1).UnlockAsync(other.Id, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Unauthenticated_ReturnsUnauthenticated()
    {
        _currentUser.UserId.Returns((Guid?)null);

        var result = await Handler.Handle(new SetUserLockCommand(Guid.CreateVersion7(), true), Ct);

        result.Error.ShouldBe(AuthErrors.Unauthenticated);
    }

    private UserAccount UserFound(string role, bool lockedOut = false)
    {
        var user = AuthTestData.User(role, lockedOut: lockedOut);
        _identity.FindByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        return user;
    }
}
