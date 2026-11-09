namespace TutorPlatform.Domain.Ai;

/// <summary>Loại tài liệu học dùng làm nguồn RAG. Tệp <c>.md</c>/<c>.txt</c> được lưu như ghi chú (<see cref="Note"/>).</summary>
public enum DocumentKind
{
    Pdf = 0,
    Docx = 1,
    Note = 2,
}

/// <summary>Trạng thái xử lý nền của tài liệu: trích văn bản, chia đoạn, embedding.</summary>
public enum DocumentStatus
{
    /// <summary>Chờ worker nhận (hoặc chờ thử lại, hoặc chờ máy chạy mô hình bật).</summary>
    Pending = 0,

    /// <summary>Worker đang xử lý.</summary>
    Processing = 1,

    /// <summary>Đã có đoạn + embedding, dùng được cho RAG.</summary>
    Ready = 2,

    /// <summary>Không xử lý được (xem <see cref="LearningDocument.ErrorCode"/>).</summary>
    Failed = 3,
}
