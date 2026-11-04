using Microsoft.AspNetCore.Identity;
using TutorPlatform.Application.Auth;
using TutorPlatform.Infrastructure.Identity;

namespace TutorPlatform.UnitTests.Infrastructure;

public class IdentityErrorMapperTests
{
    private static readonly VietnameseIdentityErrorDescriber Describer = new();

    [Fact]
    public void PasswordAndEmailErrors_MapToCamelCaseFields_NeverEmptyKey()
    {
        var error = IdentityErrorMapper.ToError(
            [
                Describer.PasswordTooShort(8),
                Describer.PasswordRequiresDigit(),
                Describer.InvalidEmail("x"),
                Describer.InvalidUserName("x"),
                new IdentityError { Code = "SomethingCustom", Description = "Lạ." },
            ],
            IdentityErrorMapper.PasswordField
        );

        error.ValidationErrors.ShouldNotBeNull();
        error.ValidationErrors.Keys.ShouldBe(["password", "email"], ignoreOrder: true);
        error.ValidationErrors["password"].ShouldContain("Lạ.");
        error.ValidationErrors["email"].ShouldBe(["Email không hợp lệ."]);
    }

    [Fact]
    public void ResetPassword_UsesNewPasswordField()
    {
        var error = IdentityErrorMapper.ToError(
            [Describer.PasswordRequiresDigit()],
            IdentityErrorMapper.NewPasswordField
        );

        error.ValidationErrors!.Keys.ShouldBe(["newPassword"]);
    }

    [Fact]
    public void DuplicateEmail_MapsToEmailTaken()
    {
        IdentityErrorMapper
            .ToError([Describer.DuplicateUserName("a")], IdentityErrorMapper.PasswordField)
            .ShouldBe(AuthErrors.EmailTaken);
    }
}
