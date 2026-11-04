using System.Diagnostics.CodeAnalysis;

namespace TutorPlatform.Application.Common.Results;

/// <summary>Giao diện chung của <see cref="Result"/> và <see cref="Result{T}"/> (lớp Api dùng để ánh xạ lỗi).</summary>
public interface IResultBase
{
    bool IsSuccess { get; }

    bool IsFailure { get; }

    Error? Error { get; }
}

/// <summary>
/// Cho phép code generic (vd. <c>ValidationBehavior</c>) tạo một kết quả lỗi kiểu <typeparamref name="TSelf"/>
/// mà không cần reflection: dùng static abstract member (C# 11) nên được kiểm tra lúc biên dịch.
/// </summary>
public interface IFailureFactory<TSelf>
    where TSelf : IFailureFactory<TSelf>
{
    static abstract TSelf Failure(Error error);
}

/// <summary>Kết quả không mang giá trị của một use case: thành công hoặc lỗi nghiệp vụ.</summary>
public sealed class Result : IResultBase, IFailureFactory<Result>
{
    private static readonly Result SuccessInstance = new(null);

    private Result(Error? error) => Error = error;

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => Error is not null;

    public Error? Error { get; }

    public static Result Success() => SuccessInstance;

    public static Result Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result(error);
    }

    public static implicit operator Result(Error error) => Failure(error);
}

/// <summary>Kết quả mang giá trị <typeparamref name="T"/> khi thành công, hoặc lỗi nghiệp vụ.</summary>
[SuppressMessage(
    "Design",
    "CA1000:Do not declare static members on generic types",
    Justification = "Factory Success/Failure là API chủ ý; Failure cài static abstract của IFailureFactory."
)]
public sealed class Result<T> : IResultBase, IFailureFactory<Result<T>>
{
    private readonly T? _value;

    private Result(T value)
    {
        _value = value;
    }

    private Result(Error error)
    {
        Error = error;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    [MemberNotNullWhen(true, nameof(Error))]
    public bool IsFailure => Error is not null;

    public Error? Error { get; }

    /// <summary>Giá trị khi thành công; truy cập khi thất bại sẽ ném <see cref="InvalidOperationException"/>.</summary>
    public T Value =>
        IsSuccess
            ? _value!
            : throw new InvalidOperationException(
                $"Không thể lấy Value của Result thất bại ({Error.Code})."
            );

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new Result<T>(error);
    }

    public static implicit operator Result<T>(T value) => Success(value);

    public static implicit operator Result<T>(Error error) => Failure(error);
}
