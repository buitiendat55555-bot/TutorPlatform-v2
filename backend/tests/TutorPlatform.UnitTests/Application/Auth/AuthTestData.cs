using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using TutorPlatform.Application.Auth.Abstractions;
using TutorPlatform.Application.Auth.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.UnitTests.Application.Auth;

internal static class AuthTestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 3, 8, 0, 0, TimeSpan.Zero);

    public static UserAccount User(
        string role = "Student",
        bool emailConfirmed = true,
        bool lockedOut = false
    ) =>
        new(
            Guid.CreateVersion7(),
            "a@example.com",
            "Nguyễn Văn A",
            [role],
            emailConfirmed,
            lockedOut,
            Now
        );

    public static AccessToken Access { get; } = new("access-jwt", Now.AddMinutes(15));

    public static IssuedRefreshToken Refresh { get; } = new("refresh-raw", Now.AddDays(7));

    public static EmailConfirmationSender ConfirmationSender(
        IIdentityService identity,
        IEmailSender emailSender,
        IEmailTemplates? templates = null
    )
    {
        if (templates is null)
        {
            templates = Substitute.For<IEmailTemplates>();
            templates
                .EmailConfirmation(
                    Arg.Any<string>(),
                    Arg.Any<string>(),
                    Arg.Any<Guid>(),
                    Arg.Any<string>()
                )
                .Returns(ci => new EmailMessage(
                    ci.ArgAt<string>(0),
                    ci.ArgAt<string>(1),
                    "subject",
                    "html " + ci.ArgAt<string>(3),
                    "text " + ci.ArgAt<string>(3)
                ));
        }

        return new EmailConfirmationSender(
            identity,
            templates,
            emailSender,
            NullLogger<EmailConfirmationSender>.Instance
        );
    }
}

/// <summary>Chạy thẳng thao tác, ghi lại kết quả để kiểm tra handler có dùng giao dịch.</summary>
internal sealed class PassThroughUnitOfWork : IUnitOfWork
{
    public int Calls { get; private set; }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default
    )
        where TResult : IResultBase
    {
        Calls++;
        return await operation(cancellationToken);
    }
}
