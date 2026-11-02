namespace TutorPlatform.Domain.Common;

/// <summary>
/// Vi phạm bất biến của miền. Use case nên kiểm tra trước (validator / điều kiện nghiệp vụ trả <c>Result</c>);
/// exception này là chốt chặn cuối để entity không bao giờ rơi vào trạng thái sai.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    public DomainException() { }

    public DomainException(string message)
        : base(message) { }

    public DomainException(string message, Exception innerException)
        : base(message, innerException) { }

    /// <summary>Mã lỗi máy đọc, dạng <c>module.ten_loi</c>.</summary>
    public string Code { get; } = "domain.error";
}
