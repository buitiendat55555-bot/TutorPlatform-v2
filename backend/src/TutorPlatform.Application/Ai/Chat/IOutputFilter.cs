namespace TutorPlatform.Application.Ai.Chat;

/// <summary>
/// Bộ lọc đầu ra theo luồng (cửa sổ trượt): nhận từng đoạn văn bản model sinh, trả phần đã an toàn để gửi đi; gặp nội dung
/// bị chặn thì báo dừng sinh. Mỗi lượt sinh dùng một thể hiện riêng (có trạng thái).
/// </summary>
public interface IOutputFilter
{
    /// <summary>Câu thay thế gửi cho client khi đầu ra bị chặn.</summary>
    string Replacement { get; }

    /// <summary>Thêm đoạn mới; <c>false</c> = bị chặn (dừng sinh). <paramref name="safeText"/> là phần đã xả được.</summary>
    bool TryAppend(string text, out string safeText);

    /// <summary>Xả phần đệm còn lại cuối luồng; <paramref name="blocked"/> = true nếu phần đệm vi phạm.</summary>
    string Flush(out bool blocked);
}
