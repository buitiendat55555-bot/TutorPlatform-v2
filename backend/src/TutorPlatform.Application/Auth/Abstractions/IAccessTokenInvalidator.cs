namespace TutorPlatform.Application.Auth.Abstractions;

/// <summary>
/// Xoá trạng thái đệm dùng để kiểm tra access token của một người dùng, để việc thu hồi (khoá tài khoản, đặt lại mật
/// khẩu...) có hiệu lực NGAY trên instance hiện tại. Gọi SAU khi giao dịch đổi security stamp đã commit — gọi trước,
/// một request song song có thể đọc lại giá trị cũ chưa commit và đệm nó tới hết hạn đệm.
/// </summary>
public interface IAccessTokenInvalidator
{
    void Invalidate(Guid userId);
}
