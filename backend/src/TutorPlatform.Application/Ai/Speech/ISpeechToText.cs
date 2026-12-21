using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Speech;

/// <summary>
/// Chuyển giọng nói thành chữ chạy cục bộ (Whisper, A16). Application không biết Whisper hay thư viện native: chỉ nhận PCM
/// 16-bit, 16 kHz, mono đã được <see cref="WavHeader"/> kiểm. Không lưu âm thanh ở đâu cả.
/// </summary>
public interface ISpeechToText
{
    /// <summary>
    /// Dùng được ngay: tính năng bật, có model và thư viện native chưa từng nạp lỗi. <c>false</c> thì endpoint trả 503
    /// <c>ai.speech_unavailable</c>, phần còn lại của trợ giảng vẫn chạy.
    /// </summary>
    bool IsAvailable { get; }

    /// <summary>
    /// Chuyển <paramref name="pcm16"/> (little-endian, 16 kHz, mono) thành văn bản. <paramref name="prompt"/> là câu mồi chính tả
    /// (<see cref="WhisperPrompts"/>, Đợt 15), <c>null</c> nếu không có. Lỗi: <c>ai.speech_unavailable</c> (không nạp được
    /// model/thư viện), <c>ai.busy</c> (hàng đợi đầy), <c>ai.timeout</c>; client huỷ thì ném <see cref="OperationCanceledException"/>.
    /// </summary>
    Task<Result<string>> TranscribeAsync(
        ReadOnlyMemory<byte> pcm16,
        string? prompt,
        CancellationToken cancellationToken
    );
}
