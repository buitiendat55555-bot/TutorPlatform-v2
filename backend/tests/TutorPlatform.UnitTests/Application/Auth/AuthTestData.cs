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
        bool lockedOut = false,
        bool adminLocked = false
    ) =>
        new(
            Guid.CreateVersion7(),
            "a@example.com",
            "Nguyễn Văn A",
            [role],
            emailConfirmed,
            lockedOut || adminLocked,
            Now,
            IsLockedByAdmin: adminLocked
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
                .EmailConfirmation(Arg.Any<string>(), Arg.Any<Guid>(), Arg.Any<string>())
                .Returns(ci => new EmailMessage(
                    ci.ArgAt<string>(0),
                    null,
                    "subject",
                    "html " + ci.ArgAt<string>(2),
                    "text " + ci.ArgAt<string>(2)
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

/// <summary>
/// Chạy thẳng thao tác như một giao dịch giả: <see cref="InTransaction"/> bật trong lúc delegate chạy. Test gắn
/// <see cref="Observe"/> vào callback của mock (<c>When(...).Do(...)</c>, <c>Returns(ci => ...)</c>) để chứng minh
/// lời gọi ghi dữ liệu thực sự nằm TRONG giao dịch, không chỉ là handler có gọi UoW.
/// </summary>
internal sealed class PassThroughUnitOfWork : IUnitOfWork
{
    private readonly List<(string Call, bool InTransaction)> _observed = [];

    public int Calls { get; private set; }

    public bool InTransaction { get; private set; }

    /// <summary>Ghi lại lời gọi <paramref name="call"/> cùng trạng thái giao dịch lúc đó.</summary>
    public void Observe(string call) => _observed.Add((call, InTransaction));

    /// <summary>Mỗi lời gọi đã được quan sát ít nhất một lần, và mọi lần đều trong giao dịch.</summary>
    public void ShouldHaveRunInTransaction(params string[] calls)
    {
        foreach (var call in calls)
        {
            var seen = _observed.Where(o => o.Call == call).ToList();
            seen.ShouldNotBeEmpty($"{call} không được gọi");
            seen.ShouldAllBe(o => o.InTransaction, $"{call} chạy ngoài giao dịch");
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken = default
    )
        where TResult : IResultBase
    {
        ArgumentNullException.ThrowIfNull(operation);
        Calls++;
        InTransaction = true;
        try
        {
            return await operation(cancellationToken);
        }
        finally
        {
            InTransaction = false;
        }
    }
}
