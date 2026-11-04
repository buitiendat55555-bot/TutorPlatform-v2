using NSubstitute;
using NSubstitute.ExceptionExtensions;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Register;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Students;

namespace TutorPlatform.UnitTests.Application.Auth;

public class RegisterCommandHandlerTests
{
    private readonly IIdentityService _identity = Substitute.For<IIdentityService>();
    private readonly IAppDbContext _db = Substitute.For<IAppDbContext>();
    private readonly IEmailSender _email = Substitute.For<IEmailSender>();
    private readonly PassThroughUnitOfWork _uow = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private RegisterCommandHandler Handler =>
        new(_identity, _db, _uow, AuthTestData.ConfirmationSender(_identity, _email));

    [Fact]
    public async Task Student_CreatesUserAndProfile_InTransaction_AndSendsConfirmation()
    {
        var user = AuthTestData.User("Student", emailConfirmed: false);
        _identity
            .CreateUserAsync(Arg.Any<NewUserAccount>(), Arg.Any<CancellationToken>())
            .Returns(user);
        _identity
            .GenerateEmailConfirmationTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns("tok");
        _identity
            .When(i => i.CreateUserAsync(Arg.Any<NewUserAccount>(), Arg.Any<CancellationToken>()))
            .Do(_ => _uow.Observe("CreateUser"));
        _db.When(d => d.Add(Arg.Any<StudentProfile>())).Do(_ => _uow.Observe("Add"));
        _db.SaveChangesAsync(Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                _uow.Observe("SaveChanges");
                return 1;
            });

        var result = await Handler.Handle(
            new RegisterCommand(" a@example.com ", "matkhau123", "  Nguyễn Văn A ", "student"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        result.Value.Id.ShouldBe(user.Id);
        result.Value.EmailConfirmed.ShouldBeFalse();
        await _identity
            .Received(1)
            .CreateUserAsync(
                new NewUserAccount("a@example.com", "matkhau123", "Nguyễn Văn A", "Student"),
                Arg.Any<CancellationToken>()
            );
        _db.Received(1).Add(Arg.Is<StudentProfile>(p => p.UserId == user.Id));
        await _db.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
        _uow.Calls.ShouldBe(1);
        _uow.ShouldHaveRunInTransaction("CreateUser", "Add", "SaveChanges");
        await _email
            .Received(1)
            .SendAsync(
                Arg.Is<EmailMessage>(m => m.To == user.Email && m.TextBody.Contains("tok")),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Tutor_AssignsRoleOnly_NoProfileCreated()
    {
        var user = AuthTestData.User("Tutor", emailConfirmed: false);
        _identity
            .CreateUserAsync(Arg.Any<NewUserAccount>(), Arg.Any<CancellationToken>())
            .Returns(user);
        _identity
            .GenerateEmailConfirmationTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns("tok");

        var result = await Handler.Handle(
            new RegisterCommand("a@example.com", "matkhau123", "A", "Tutor"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
        _db.DidNotReceive().Add(Arg.Any<StudentProfile>());
        await _db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task EmailTaken_ReturnsConflict_NoProfile_NoEmail()
    {
        _identity
            .CreateUserAsync(Arg.Any<NewUserAccount>(), Arg.Any<CancellationToken>())
            .Returns(Result<UserAccount>.Failure(AuthErrors.EmailTaken));

        var result = await Handler.Handle(
            new RegisterCommand("a@example.com", "matkhau123", "A", "Student"),
            Ct
        );

        result.Error.ShouldBe(AuthErrors.EmailTaken);
        _db.DidNotReceive().Add(Arg.Any<StudentProfile>());
        await _db.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
        await _email.DidNotReceiveWithAnyArgs().SendAsync(default!, Ct);
    }

    [Fact]
    public async Task EmailSendFailure_DoesNotFailRegistration()
    {
        var user = AuthTestData.User("Student", emailConfirmed: false);
        _identity
            .CreateUserAsync(Arg.Any<NewUserAccount>(), Arg.Any<CancellationToken>())
            .Returns(user);
        _identity
            .GenerateEmailConfirmationTokenAsync(user.Id, Arg.Any<CancellationToken>())
            .Returns("tok");
        _email
            .SendAsync(Arg.Any<EmailMessage>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("smtp down"));

        var result = await Handler.Handle(
            new RegisterCommand("a@example.com", "matkhau123", "A", "Student"),
            Ct
        );

        result.IsSuccess.ShouldBeTrue();
    }

    [Theory]
    [InlineData("Student", "Student")]
    [InlineData("tutor", "Tutor")]
    [InlineData(" STUDENT ", "Student")]
    [InlineData("Admin", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void NormalizeRole_OnlySelfRegistrableRoles(string? input, string? expected) =>
        RegisterCommandHandler.NormalizeRole(input).ShouldBe(expected);
}
