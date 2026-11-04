using TutorPlatform.Application.Admin.Users.ListUsers;
using TutorPlatform.Application.Auth.ConfirmEmail;
using TutorPlatform.Application.Auth.ForgotPassword;
using TutorPlatform.Application.Auth.GoogleLogin;
using TutorPlatform.Application.Auth.Login;
using TutorPlatform.Application.Auth.Logout;
using TutorPlatform.Application.Auth.RefreshToken;
using TutorPlatform.Application.Auth.Register;
using TutorPlatform.Application.Auth.ResendConfirmation;
using TutorPlatform.Application.Auth.ResetPassword;

namespace TutorPlatform.UnitTests.Application.Auth;

/// <summary>Giới hạn độ dài/nội dung đầu vào: chặn chuỗi cực dài trước khi băm/tra CSDL, và tên hiển thị chứa link.</summary>
public class InputLimitValidatorTests
{
    private static readonly string LongEmail = new string('a', 245) + "@example.com"; // 257 ký tự

    private static string Chars(int n) => new('a', n);

    [Fact]
    public void Email_Over256_FailsEverywhere()
    {
        LongEmail.Length.ShouldBe(257);
        new LoginCommandValidator()
            .Validate(new LoginCommand(LongEmail, "matkhau1"))
            .Errors.ShouldContain(e => e.PropertyName == "Email");
        new RegisterCommandValidator()
            .Validate(new RegisterCommand(LongEmail, "matkhau1", "Nguyễn Văn A", "Student"))
            .Errors.ShouldContain(e => e.PropertyName == "Email");
        new ForgotPasswordCommandValidator()
            .Validate(new ForgotPasswordCommand(LongEmail))
            .IsValid.ShouldBeFalse();
        new ResendConfirmationCommandValidator()
            .Validate(new ResendConfirmationCommand(LongEmail))
            .IsValid.ShouldBeFalse();
    }

    [Fact]
    public void Password_Over128_FailsForLoginAndConfirm()
    {
        var longPassword = Chars(128) + "1";
        new LoginCommandValidator()
            .Validate(new LoginCommand("a@example.com", longPassword))
            .Errors.ShouldContain(e => e.PropertyName == "Password");
        new ConfirmEmailCommandValidator()
            .Validate(new ConfirmEmailCommand(Guid.CreateVersion7(), "tok", longPassword))
            .Errors.ShouldContain(e => e.PropertyName == "Password");
        new LoginCommandValidator()
            .Validate(new LoginCommand("a@example.com", Chars(127) + "1"))
            .IsValid.ShouldBeTrue();
    }

    [Theory]
    [InlineData("A")] // < 2 ký tự
    [InlineData(" B ")] // sau khi trim còn 1 ký tự
    [InlineData("Nguyễn\u0000Văn A")] // ký tự điều khiển
    [InlineData("Nguyễn\nVăn A")]
    [InlineData("Nhận quà tại https://lua-dao.example")]
    [InlineData("Ghé WWW.lua-dao.example")]
    public void FullName_Invalid_Fails(string fullName) =>
        new RegisterCommandValidator()
            .Validate(new RegisterCommand("a@example.com", "matkhau1", fullName, "Student"))
            .Errors.ShouldContain(e => e.PropertyName == "FullName");

    [Fact]
    public void FullName_Over100_Fails() =>
        new RegisterCommandValidator()
            .Validate(new RegisterCommand("a@example.com", "matkhau1", Chars(101), "Student"))
            .Errors.ShouldContain(e => e.PropertyName == "FullName");

    [Theory]
    [InlineData("Lê Bá")]
    [InlineData("Nguyễn Thị Minh Khai")]
    public void FullName_Valid_Passes(string fullName) =>
        new RegisterCommandValidator()
            .Validate(new RegisterCommand("a@example.com", "matkhau1", fullName, "Student"))
            .IsValid.ShouldBeTrue();

    [Fact]
    public void FullName_Exactly100_Passes() =>
        new RegisterCommandValidator()
            .Validate(new RegisterCommand("a@example.com", "matkhau1", Chars(100), "Student"))
            .IsValid.ShouldBeTrue();

    [Fact]
    public void RefreshToken_Over128_Fails()
    {
        new RefreshTokenCommandValidator()
            .Validate(new RefreshTokenCommand(Chars(129)))
            .IsValid.ShouldBeFalse();
        new LogoutCommandValidator()
            .Validate(new LogoutCommand(Chars(129)))
            .IsValid.ShouldBeFalse();
        new RefreshTokenCommandValidator()
            .Validate(new RefreshTokenCommand(Chars(128)))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void ConfirmOrResetToken_Over2048_Fails()
    {
        new ConfirmEmailCommandValidator()
            .Validate(new ConfirmEmailCommand(Guid.CreateVersion7(), Chars(2049), "matkhau1"))
            .Errors.ShouldContain(e => e.PropertyName == "Token");
        new ResetPasswordCommandValidator()
            .Validate(new ResetPasswordCommand(Guid.CreateVersion7(), Chars(2049), "matkhau1"))
            .Errors.ShouldContain(e => e.PropertyName == "Token");
        new ResetPasswordCommandValidator()
            .Validate(new ResetPasswordCommand(Guid.CreateVersion7(), Chars(2048), "matkhau1"))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void GoogleIdToken_Over4096_Fails()
    {
        new GoogleLoginCommandValidator()
            .Validate(new GoogleLoginCommand(Chars(4097), null))
            .Errors.ShouldContain(e => e.PropertyName == "IdToken");
        new GoogleLoginCommandValidator()
            .Validate(new GoogleLoginCommand(Chars(4096), null))
            .IsValid.ShouldBeTrue();
    }

    [Fact]
    public void AdminSearch_Over100_Fails()
    {
        new ListUsersQueryValidator()
            .Validate(new ListUsersQuery(Search: Chars(101)))
            .Errors.ShouldContain(e => e.PropertyName == "Search");
        new ListUsersQueryValidator()
            .Validate(new ListUsersQuery(Search: Chars(100)))
            .IsValid.ShouldBeTrue();
    }
}
