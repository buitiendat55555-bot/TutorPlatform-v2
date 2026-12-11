using TutorPlatform.Application.Common.Results;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Ai;

/// <summary>Lỗi nghiệp vụ của trợ giảng AI (<c>ai.*</c>). Không phải chủ sở hữu ⇒ cùng lỗi "không tìm thấy" (chống IDOR).</summary>
public static class AiErrors
{
    /// <summary>Gợi ý thử lại (giây) khi máy chạy mô hình không tới được.</summary>
    public const int UnavailableRetryAfterSeconds = 30;

    /// <summary>Gợi ý thử lại (giây) khi hàng đợi sinh đầy.</summary>
    public const int BusyRetryAfterSeconds = 10;

    public static Error Disabled { get; } =
        Error.ServiceUnavailable("ai.disabled", Messages.AiDisabled);

    public static Error Unavailable { get; } =
        Error.ServiceUnavailable(
            "ai.unavailable",
            Messages.AiUnavailable,
            UnavailableRetryAfterSeconds
        );

    public static Error Busy { get; } =
        Error.ServiceUnavailable("ai.busy", Messages.AiBusy, BusyRetryAfterSeconds);

    public static Error GenerationInProgress { get; } =
        Error.Conflict("ai.generation_in_progress", Messages.AiGenerationInProgress);

    public static Error RateLimited { get; } =
        Error.TooManyRequests("ai.rate_limited", Messages.AiRateLimited);

    public static Error QuotaExceeded { get; } =
        Error.TooManyRequests("ai.quota_exceeded", Messages.AiQuotaExceeded);

    public static Error ContentBlocked { get; } =
        Error.Validation("ai.content_blocked", Messages.AiContentBlocked);

    public static Error ConversationNotFound { get; } =
        Error.NotFound("ai.conversation_not_found", Messages.AiConversationNotFound);

    public static Error SubjectNotFound { get; } =
        Error.Validation("ai.subject_not_found", Messages.AiSubjectNotFound);

    public static Error ConversationFull(int max) =>
        Error.Conflict("ai.conversation_full", AiText.Format(Messages.AiConversationFull, max));

    public static Error ConversationLimit(int max) =>
        Error.Conflict("ai.conversation_limit", AiText.Format(Messages.AiConversationLimit, max));

    public static Error DocumentNotFound { get; } =
        Error.NotFound("ai.document_not_found", Messages.AiDocumentNotFound);

    public static Error DocumentFileRequired { get; } =
        Error.Validation("ai.document_file_required", Messages.AiDocumentFileRequired);

    public static Error DocumentEmpty { get; } =
        Error.Validation("ai.document_empty", Messages.AiDocumentEmpty);

    public static Error DocumentTooLarge(long maxBytes) =>
        Error.Validation(
            "ai.document_too_large",
            AiText.Format(Messages.AiDocumentTooLarge, maxBytes / (1024 * 1024))
        );

    public static Error DocumentInvalidType { get; } =
        Error.Validation("ai.document_invalid_type", Messages.AiDocumentInvalidType);

    public static Error DocumentQuotaExceeded(long quotaBytes) =>
        Error.TooManyRequests(
            "ai.document_quota_exceeded",
            AiText.Format(Messages.AiDocumentQuotaExceeded, quotaBytes / (1024 * 1024))
        );

    public static Error DocumentFileMissing { get; } =
        Error.NotFound("ai.document_file_missing", Messages.AiDocumentFileMissing);

    public static Error DocumentTitleRequired { get; } =
        Error.Validation("ai.document_title_required", Messages.AiDocumentTitleRequired);

    public static Error Timeout { get; } =
        Error.ServiceUnavailable("ai.timeout", Messages.AiTimeout, UnavailableRetryAfterSeconds);

    /// <summary>AI sinh JSON sai schema sau mọi lần thử lại.</summary>
    public static Error InvalidOutput { get; } =
        Error.BadGateway("ai.invalid_output", Messages.AiInvalidOutput);

    public static Error StudyItemNotFound { get; } =
        Error.NotFound("ai.study_item_not_found", Messages.AiStudyItemNotFound);

    /// <summary>Không có nguồn nào để sinh (không tài liệu, không ghi chú, không chủ đề).</summary>
    public static Error StudyNoSource { get; } =
        Error.Validation("ai.study_no_source", Messages.AiStudyNoSource);

    /// <summary>Đợt 7: tạo bài ôn khi buổi học chưa hết giờ.</summary>
    public static Error ReviewNotEnded { get; } =
        Error.Conflict("ai.review_not_ended", Messages.AiReviewNotEnded);

    /// <summary>Đợt 7: buổi chưa có lời giảng chép lại lẫn bản tóm tắt.</summary>
    public static Error ReviewNoLecture { get; } =
        Error.Validation("ai.review_no_lecture", Messages.AiReviewNoLecture);

    /// <summary>Đợt 8: việc soạn bài ôn không có (của người khác hoặc đã hết hạn giữ).</summary>
    public static Error ReviewJobNotFound { get; } =
        Error.NotFound("ai.review_job_not_found", Messages.AiReviewJobNotFound);

    /// <summary>Đợt 10: không có tiến trình gợi ý bài tập này (của người khác hoặc đã hết hạn giữ).</summary>
    public static Error HomeworkProgressNotFound { get; } =
        Error.NotFound("ai.homework_progress_not_found", Messages.AiHomeworkProgressNotFound);

    public static Error StudyShareNotAllowed { get; } =
        Error.Forbidden("ai.study_share_not_allowed", Messages.AiStudyShareNotAllowed);

    public static Error StudyNotAQuiz { get; } =
        Error.Validation("ai.study_not_a_quiz", Messages.AiStudyNotAQuiz);

    public static Error QuizAnswersInvalid { get; } =
        Error.Validation("ai.quiz_answers_invalid", Messages.AiQuizAnswersInvalid);

    /// <summary>Không có model Whisper hoặc không nạp được thư viện native: chỉ tính năng giọng nói tắt, trợ giảng vẫn chạy.</summary>
    public static Error SpeechUnavailable { get; } =
        Error.ServiceUnavailable("ai.speech_unavailable", Messages.AiSpeechUnavailable);

    public static Error AudioInvalidFormat { get; } =
        Error.Validation("ai.audio_invalid_format", Messages.AiAudioInvalidFormat);

    public static Error AudioTooLong(int maxSeconds) =>
        Error.Validation("ai.audio_too_long", AiText.Format(Messages.AiAudioTooLong, maxSeconds));

    public static Error ImageInvalid(int maxMb) =>
        Error.Validation("ai.image_invalid", AiText.Format(Messages.AiImageInvalid, maxMb));

    /// <summary>Không có model đọc ảnh (vd. chưa <c>ollama pull</c>): client chuyển sang cho người dùng gõ đề.</summary>
    public static Error VisionUnavailable { get; } =
        Error.ServiceUnavailable("ai.vision_unavailable", Messages.AiVisionUnavailable);

    public static Error HomeworkNoProblem { get; } =
        Error.Validation("ai.homework_no_problem", Messages.AiHomeworkNoProblem);

    public static Error HomeworkProblemInvalid(int min, int max) =>
        Error.Validation(
            "ai.homework_problem_invalid",
            AiText.Format(Messages.AiHomeworkProblemInvalid, min, max)
        );

    /// <summary>
    /// Lỗi do máy chạy mô hình (mất kết nối, quá hạn, bận, thiếu model giọng nói): người dùng không có lỗi nên được hoàn lượt
    /// hạn mức. Client tự huỷ hoặc dữ liệu sai thì KHÔNG hoàn (tài nguyên đã tiêu tốn).
    /// </summary>
    public static bool IsMachineFault(Error error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return error.Code
            is "ai.unavailable"
                or "ai.timeout"
                or "ai.busy"
                or "ai.speech_unavailable"
                or "ai.vision_unavailable";
    }
}
