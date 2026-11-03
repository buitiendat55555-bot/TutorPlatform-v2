using TutorPlatform.Application.Auth.ConfirmEmail;
using TutorPlatform.Application.Auth.Login;
using TutorPlatform.Application.Auth.Logout;
using TutorPlatform.Application.Auth.RefreshToken;
using TutorPlatform.Application.Auth.Register;
using TutorPlatform.Application.Auth.ResendConfirmation;

namespace TutorPlatform.UnitTests.Application.Auth;

public class AuthValidatorTests
{
    private static readonly RegisterCommandValidator Register = new();

    [Fact]
    public void Register_Valid_Passes() =>
        Register
            .Validate(new RegisterCommand("a@example.com", "matkhau1", "Nguyễn Văn A", "Tutor"))
            .IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("", "Email")]
    [InlineData("khong-email", "Email")]
    public void Register_BadEmail_Fails(string email, string property) =>
        Register
            .Validate(new RegisterCommand(email, "matkhau1", "A", "Student"))
            .Errors.ShouldContain(e => e.PropertyName == property);

    [Theory]
    [InlineData("")]
    [InlineData("abc1234")] // 7 ký tự
    [InlineData("abcdefgh")] // không có số
    [InlineData("12345678")] // không có chữ
    public void Register_WeakPassword_Fails(string password) =>
        Register
            .Validate(new RegisterCommand("a@example.com", password, "A", "Student"))
            .Errors.ShouldContain(e => e.PropertyName == "Password");

    [Fact]
    public void Register_PasswordWithoutUppercaseOrSymbol_Passes() =>
        Register
            .Validate(new RegisterCommand("a@example.com", "abcdefg1", "Nguyễn Văn A", "Student"))
            .IsValid.ShouldBeTrue();

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Register_EmptyFullName_Fails(string fullName) =>
        Register
            .Validate(new RegisterCommand("a@example.com", "matkhau1", fullName, "Student"))
            .Errors.ShouldContain(e => e.PropertyName == "FullName");

    [Fact]
    public void Register_TooLongFullName_Fails() =>
        Register
            .Validate(
                new RegisterCommand("a@example.com", "matkhau1", new string('a', 201), "Student")
            )
            .Errors.ShouldContain(e => e.PropertyName == "FullName");

    [Theory]
    [InlineData("Admin")]
    [InlineData("")]
    [InlineData("Root")]
    public void Register_NotSelfRegistrableRole_Fails(string role) =>
        Register
            .Validate(new RegisterCommand("a@example.com", "matkhau1", "A", role))
            .Errors.ShouldContain(e => e.PropertyName == "Role");

    [Fact]
    public void Login_Empty_Fails()
    {
        var errors = new LoginCommandValidator().Validate(new LoginCommand("", "")).Errors;
        errors.Select(e => e.PropertyName).ShouldBe(["Email", "Password"], ignoreOrder: true);
    }

    [Fact]
    public void ConfirmEmail_Empty_Fails()
    {
        var errors = new ConfirmEmailCommandValidator()
            .Validate(new ConfirmEmailCommand(Guid.Empty, "", ""))
            .Errors;
        errors
            .Select(e => e.PropertyName)
            .ShouldBe(["UserId", "Token", "Password"], ignoreOrder: true);
    }

    [Fact]
    public void Resend_BadEmail_Fails() =>
        new ResendConfirmationCommandValidator()
            .Validate(new ResendConfirmationCommand("x"))
            .IsValid.ShouldBeFalse();

    [Fact]
    public void Refresh_Empty_Fails() =>
        new RefreshTokenCommandValidator()
            .Validate(new RefreshTokenCommand(""))
            .IsValid.ShouldBeFalse();

    [Fact]
    public void Logout_Empty_Fails() =>
        new LogoutCommandValidator().Validate(new LogoutCommand("")).IsValid.ShouldBeFalse();
}
