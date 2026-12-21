using Mediator;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Auth;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;

namespace TutorPlatform.Application.Ai.Speech;

/// <summary>Kết quả chuyển giọng nói: văn bản để người dùng sửa rồi mới gửi (không tự gửi), và thời lượng âm thanh.</summary>
public sealed record TranscriptionDto(string Text, long DurationMs);

/// <summary>
/// Chuyển một đoạn WAV (PCM 16-bit, 16 kHz, mono, tối đa <c>AI:Speech:MaxSeconds</c>) thành chữ. Thứ tự: máy chuyển giọng sẵn
/// sàng (503 <c>ai.speech_unavailable</c>) rồi kiểm tiêu đề WAV (400, không tính hạn mức) rồi hạn mức <c>transcribe</c> (429) rồi
/// chạy. Lỗi do máy (không nạp được model, quá hạn, bận) hoàn lượt hạn mức. Âm thanh chỉ nằm trong bộ nhớ: không lưu file, không log.
/// </summary>
public sealed record TranscribeAudioCommand(ReadOnlyMemory<byte> Audio)
    : ICommand<Result<TranscriptionDto>>;

public sealed class TranscribeAudioCommandHandler(
    ICurrentUser currentUser,
    ISpeechToText speech,
    AiQuotaService quota,
    AiSettings settings
) : ICommandHandler<TranscribeAudioCommand, Result<TranscriptionDto>>
{
    public async ValueTask<Result<TranscriptionDto>> Handle(
        TranscribeAudioCommand command,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(command);
        if (currentUser.UserId is not { } userId)
        {
            return AuthErrors.Unauthenticated;
        }

        if (settings.Provider == AiProviderKind.Disabled || !speech.IsAvailable)
        {
            return AiErrors.SpeechUnavailable;
        }

        var wav = WavHeader.Parse(
            command.Audio.Span,
            settings.Speech.MaxSeconds,
            settings.Speech.MaxBytes
        );
        if (wav.IsFailure)
        {
            return wav.Error;
        }

        if (await quota.TryReserveTranscribeAsync(userId, cancellationToken) is { } exceeded)
        {
            return exceeded;
        }

        // Client huỷ (OperationCanceledException) không được hoàn lượt; chỉ lỗi do máy (model, quá hạn, bận) mới hoàn.
        var text = await speech.TranscribeAsync(
            command.Audio.Slice(wav.Value.DataOffset, wav.Value.DataLength),
            WhisperPrompts.ForQuestion(),
            cancellationToken
        );
        if (text.IsFailure)
        {
            if (AiErrors.IsMachineFault(text.Error))
            {
                await quota.RefundTranscribeAsync(userId, CancellationToken.None);
            }

            return text.Error;
        }

        return new TranscriptionDto(text.Value, wav.Value.DurationMs);
    }
}
