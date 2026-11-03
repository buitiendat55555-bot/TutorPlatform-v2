using FluentValidation;
using Mediator;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Domain.Students;
using TutorPlatform.Domain.Users;

namespace TutorPlatform.Application.Auth.Register;

/// <summary>Đăng ký tài khoản bằng email + mật khẩu, tự chọn vai trò <c>Student</c> hoặc <c>Tutor</c>.</summary>
public sealed record RegisterCommand(string Email, string Password, string FullName, string Role)
    : ICommand<Result<RegisteredUserDto>>;

/// <summary>Tài khoản vừa tạo (chưa xác nhận email, không kèm token).</summary>
public sealed record RegisteredUserDto(
    Guid Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    bool EmailConfirmed
);

public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    /// <summary>Khớp độ dài cột <c>users.full_name</c>.</summary>
    public const int FullNameMaxLength = 200;

    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email).ValidEmail();
        RuleFor(x => x.Password).StrongPassword();
        RuleFor(x => x.FullName)
            .Cascade(CascadeMode.Stop)
            .Must(n => !string.IsNullOrWhiteSpace(n))
            .WithMessage("Họ tên là bắt buộc.")
            .Must(n => n.Trim().Length <= FullNameMaxLength)
            .WithMessage($"Họ tên tối đa {FullNameMaxLength} ký tự.");
        RuleFor(x => x.Role)
            .Must(r => RegisterCommandHandler.NormalizeRole(r) is not null)
            .WithMessage("Vai trò phải là Student hoặc Tutor.");
    }
}

public sealed class RegisterCommandHandler(
    IIdentityService identityService,
    IAppDbContext dbContext,
    IUnitOfWork unitOfWork,
    EmailConfirmationSender confirmationSender
) : ICommandHandler<RegisterCommand, Result<RegisteredUserDto>>
{
    public async ValueTask<Result<RegisteredUserDto>> Handle(
        RegisterCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);

        var role =
            NormalizeRole(command.Role)
            ?? throw new InvalidOperationException("Vai trò phải được kiểm tra bởi validator.");
        var newUser = new NewUserAccount(
            command.Email.Trim(),
            command.Password,
            command.FullName.Trim(),
            role
        );

        // Tài khoản + hồ sơ học viên trong cùng giao dịch: không để lại tài khoản thiếu hồ sơ.
        // Gia sư chỉ được gán vai trò; hồ sơ gia sư (học phí, môn...) tạo ở giai đoạn 2 khi hoàn thiện hồ sơ.
        var created = await unitOfWork.ExecuteInTransactionAsync(
            async ct =>
            {
                var result = await identityService.CreateUserAsync(newUser, ct);
                if (result.IsSuccess && role == Roles.Student)
                {
                    dbContext.Add(StudentProfile.Create(result.Value.Id));
                    await dbContext.SaveChangesAsync(ct);
                }

                return result;
            },
            cancellationToken
        );

        if (created.IsFailure)
        {
            return created.Error;
        }

        var user = created.Value;
        await confirmationSender.SendAsync(user, cancellationToken);

        return new RegisteredUserDto(
            user.Id,
            user.Email,
            user.FullName,
            user.Roles,
            user.EmailConfirmed
        );
    }

    /// <summary>Tên vai trò chuẩn nếu là vai trò tự đăng ký được (không phân biệt hoa thường), ngược lại <c>null</c>.</summary>
    public static string? NormalizeRole(string? role) =>
        Roles.SelfRegistrable.FirstOrDefault(r =>
            string.Equals(r, role?.Trim(), StringComparison.OrdinalIgnoreCase)
        );
}
