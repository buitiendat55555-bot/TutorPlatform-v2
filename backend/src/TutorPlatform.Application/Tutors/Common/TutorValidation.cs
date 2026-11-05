using System.Globalization;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Tutors.Common;

/// <summary>Tiện ích dùng chung cho validator/handler của module gia sư.</summary>
internal static class TutorValidation
{
    // Định dạng VND cố định (10.000.000) — không phụ thuộc culture của máy chủ.
    private static readonly NumberFormatInfo VndFormat = NumberFormatInfo.ReadOnly(
        new NumberFormatInfo
        {
            NumberGroupSeparator = ".",
            NumberDecimalSeparator = ",",
            NumberDecimalDigits = 0,
        }
    );

    public static string Format(string template, params object?[] args) =>
        string.Format(CultureInfo.InvariantCulture, template, args);

    public static string Vnd(decimal amount) => amount.ToString("N0", VndFormat);

    /// <summary>Sửa hồ sơ bị từ chối ⇒ nộp lại chờ duyệt (D12); trạng thái khác giữ nguyên.</summary>
    public static void ResubmitIfRejected(TutorProfile profile)
    {
        if (profile.Status == TutorStatus.Rejected)
        {
            profile.Resubmit();
        }
    }
}
