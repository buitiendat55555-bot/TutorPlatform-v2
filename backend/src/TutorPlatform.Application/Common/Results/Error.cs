using System.Collections.ObjectModel;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Common.Results;

/// <summary>
/// Lỗi nghiệp vụ trả về trong <see cref="Result"/>. <see cref="Code"/> là mã máy đọc ổn định
/// (client dùng để dịch/hiển thị), <see cref="Description"/> là mô tả mặc định.
/// </summary>
public sealed record Error
{
    public const string ValidationCode = "validation_failed";

    private Error(
        string code,
        string description,
        ErrorType type,
        IReadOnlyDictionary<string, string[]>? validationErrors = null,
        int? retryAfterSeconds = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentNullException.ThrowIfNull(description);
        Code = code;
        Description = description;
        Type = type;
        ValidationErrors = validationErrors;
        RetryAfterSeconds = retryAfterSeconds;
    }

    public string Code { get; }

    public string Description { get; }

    public ErrorType Type { get; }

    /// <summary>Gợi ý thời gian thử lại (giây) cho 429/503; lớp Api đặt thành header <c>Retry-After</c>.</summary>
    public int? RetryAfterSeconds { get; }

    /// <summary>
    /// Lỗi theo từng trường (chỉ có khi <see cref="Type"/> là <see cref="ErrorType.Validation"/>). Khoá là đường dẫn
    /// trường camelCase giống body JSON (<c>email</c>, <c>items[0].name</c>).
    /// </summary>
    public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; }

    public static Error Validation(IDictionary<string, string[]> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var copy = errors
            .GroupBy(e => FieldPath.ToCamelCase(e.Key), StringComparer.Ordinal)
            .ToDictionary(
                g => g.Key,
                g => g.SelectMany(e => e.Value).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal
            );
        return new Error(
            ValidationCode,
            Messages.ValidationFailed,
            ErrorType.Validation,
            new ReadOnlyDictionary<string, string[]>(copy)
        );
    }

    /// <summary>Lỗi 400 không gắn với trường cụ thể (vd. token không hợp lệ), có mã riêng.</summary>
    public static Error Validation(string code, string description) =>
        new(code, description, ErrorType.Validation);

    public static Error NotFound(string code, string description) =>
        new(code, description, ErrorType.NotFound);

    public static Error Conflict(string code, string description) =>
        new(code, description, ErrorType.Conflict);

    public static Error Unauthorized(string code, string description) =>
        new(code, description, ErrorType.Unauthorized);

    public static Error Forbidden(string code, string description) =>
        new(code, description, ErrorType.Forbidden);

    public static Error Failure(string code, string description) =>
        new(code, description, ErrorType.Failure);

    public static Error TooManyRequests(
        string code,
        string description,
        int? retryAfterSeconds = null
    ) => new(code, description, ErrorType.TooManyRequests, null, retryAfterSeconds);

    public static Error BadGateway(string code, string description) =>
        new(code, description, ErrorType.BadGateway);

    public static Error ServiceUnavailable(
        string code,
        string description,
        int? retryAfterSeconds = null
    ) => new(code, description, ErrorType.ServiceUnavailable, null, retryAfterSeconds);
}
