using System.Buffers.Binary;
using System.Reflection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TutorPlatform.Application.Ai;
using TutorPlatform.Application.Ai.Speech;
using TutorPlatform.Application.Ai.Usage;
using TutorPlatform.Application.Bookings.Common;
using TutorPlatform.Application.Common.Abstractions;
using TutorPlatform.Application.Common.Results;
using TutorPlatform.Infrastructure.Ai;
using TutorPlatform.Infrastructure.Ai.Speech;

namespace TutorPlatform.UnitTests.Application.Ai;

/// <summary>Chuyển giọng nói (A16): kiểm tiêu đề WAV, thứ tự kiểm tra của handler, không lưu âm thanh, Whisper tắt mềm.</summary>
public class SpeechTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private const int MaxSeconds = 60;
    private const long MaxBytes = 2_500_000;

    // ---------- Dựng WAV ----------

    public static byte[] Wav(
        int seconds = 1,
        ushort format = 1,
        ushort channels = 1,
        uint rate = 16_000,
        ushort bits = 16,
        int? dataBytes = null,
        uint? declaredData = null,
        byte[]? chunkBeforeData = null,
        byte[]? chunkAfterData = null
    )
    {
        var length = dataBytes ?? (seconds * 16_000 * 2);
        var data = new byte[length];
        using var ms = new MemoryStream();
        using var w = new BinaryWriter(ms);
        w.Write("RIFF"u8);
        w.Write(36 + length);
        w.Write("WAVE"u8);
        w.Write("fmt "u8);
        w.Write(16);
        w.Write(format);
        w.Write(channels);
        w.Write(rate);
        w.Write(rate * channels * bits / 8);
        w.Write((ushort)(channels * bits / 8));
        w.Write(bits);
        if (chunkBeforeData is not null)
        {
            w.Write("LIST"u8);
            w.Write(chunkBeforeData.Length);
            w.Write(chunkBeforeData);
        }

        w.Write("data"u8);
        w.Write(declaredData ?? (uint)length);
        w.Write(data);
        if (chunkAfterData is not null)
        {
            w.Write("LIST"u8);
            w.Write(chunkAfterData.Length);
            w.Write(chunkAfterData);
        }

        return ms.ToArray();
    }

    private static Result<WavInfo> Parse(byte[] wav) => WavHeader.Parse(wav, MaxSeconds, MaxBytes);

    // ---------- WavHeader ----------

    [Fact]
    public void Valid16kMonoPcm16_IsAccepted_WithDurationAndOffset()
    {
        var result = Parse(Wav(seconds: 3));

        result.IsSuccess.ShouldBeTrue();
        result.Value.DataOffset.ShouldBe(44);
        result.Value.DataLength.ShouldBe(96_000);
        result.Value.DurationMs.ShouldBe(3000);
    }

    [Fact]
    public void ExtraChunksBeforeAndAfterData_AreSkipped()
    {
        var result = Parse(Wav(chunkBeforeData: [1, 2, 3, 4], chunkAfterData: [9, 9]));

        result.IsSuccess.ShouldBeTrue();
        result.Value.DataOffset.ShouldBe(44 + 8 + 4);
        result.Value.DataLength.ShouldBe(32_000);
    }

    [Fact]
    public void SixtySeconds_IsAllowed_SixtyOneIsTooLong()
    {
        Parse(Wav(seconds: 60)).IsSuccess.ShouldBeTrue();

        var tooLong = WavHeader.Parse(Wav(seconds: 61), MaxSeconds, maxBytes: 10_000_000);

        tooLong.IsFailure.ShouldBeTrue();
        tooLong.Error!.Code.ShouldBe("ai.audio_too_long");
    }

    [Fact]
    public void MoreThanMaxBytes_IsTooLong()
    {
        var result = Parse(Wav(dataBytes: 2_600_000));

        result.Error!.Code.ShouldBe("ai.audio_too_long");
    }

    [Theory]
    [InlineData(44_100u, (ushort)1, (ushort)16, (ushort)1)] // 44,1 kHz
    [InlineData(16_000u, (ushort)2, (ushort)16, (ushort)1)] // stereo
    [InlineData(16_000u, (ushort)1, (ushort)8, (ushort)1)] // 8 bit
    [InlineData(16_000u, (ushort)1, (ushort)32, (ushort)3)] // float 32 bit
    [InlineData(16_000u, (ushort)1, (ushort)16, (ushort)0xFFFE)] // WAVE_FORMAT_EXTENSIBLE
    public void WrongFormat_IsInvalid(uint rate, ushort channels, ushort bits, ushort format)
    {
        var result = Parse(Wav(format: format, channels: channels, rate: rate, bits: bits));

        result.IsFailure.ShouldBeTrue();
        result.Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    [Fact]
    public void NotRiff_IsInvalid()
    {
        Parse("không phải wav, chỉ là chữ"u8.ToArray())
            .Error!.Code.ShouldBe("ai.audio_invalid_format");
        Parse([]).Error!.Code.ShouldBe("ai.audio_invalid_format");
        Parse(new byte[11]).Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    [Fact]
    public void RiffWithoutWaveTag_IsInvalid()
    {
        var wav = Wav();
        "AVI "u8.CopyTo(wav.AsSpan(8, 4));

        Parse(wav).Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    [Fact]
    public void DataDeclaredLongerThanActualBytes_IsInvalid()
    {
        // Khai 1 MB nhưng chỉ có 32 000 byte: không được tin vào khai báo.
        Parse(Wav(declaredData: 1_000_000)).Error!.Code.ShouldBe("ai.audio_invalid_format");
        // Kiểu streaming (độ dài 0xFFFFFFFF) cũng bị từ chối.
        Parse(Wav(declaredData: uint.MaxValue)).Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    [Fact]
    public void EmptyOrOddDataLength_IsInvalid()
    {
        Parse(Wav(dataBytes: 0)).Error!.Code.ShouldBe("ai.audio_invalid_format");
        Parse(Wav(dataBytes: 1001)).Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    [Fact]
    public void DataBeforeFmt_OrNoDataChunk_IsInvalid()
    {
        var noData = Wav();
        // Đổi nhãn "data" thành "junk": không có khối data nào.
        "junk"u8.CopyTo(noData.AsSpan(36, 4));
        Parse(noData).Error!.Code.ShouldBe("ai.audio_invalid_format");

        // "fmt " bị đổi nhãn: data xuất hiện khi chưa có định dạng.
        var noFmt = Wav();
        "junk"u8.CopyTo(noFmt.AsSpan(12, 4));
        Parse(noFmt).Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    [Fact]
    public void ChunkSizeBeyondBuffer_IsInvalid_NotAnException()
    {
        var wav = Wav(chunkBeforeData: [1, 2, 3, 4]);
        BinaryPrimitives.WriteUInt32LittleEndian(wav.AsSpan(40, 4), 0xFFFFFFF0);

        Parse(wav).Error!.Code.ShouldBe("ai.audio_invalid_format");
    }

    // ---------- TranscribeAudioCommandHandler ----------

    private sealed class Fixture
    {
        public ICurrentUser User { get; } = Substitute.For<ICurrentUser>();

        public ISpeechToText Speech { get; } = Substitute.For<ISpeechToText>();

        public IAiUsageStore Store { get; } = Substitute.For<IAiUsageStore>();

        public AiSettings Settings { get; } = new() { Provider = AiProviderKind.Fake };

        public TranscribeAudioCommandHandler Handler { get; }

        public Fixture()
        {
            User.UserId.Returns(Guid.NewGuid());
            Speech.IsAvailable.Returns(true);
            Store
                .TryReserveTranscribeAsync(
                    Arg.Any<Guid>(),
                    Arg.Any<DateOnly>(),
                    Arg.Any<int>(),
                    Arg.Any<CancellationToken>()
                )
                .Returns(true);
            Speech
                .TranscribeAsync(
                    Arg.Any<ReadOnlyMemory<byte>>(),
                    Arg.Any<string?>(),
                    Arg.Any<CancellationToken>()
                )
                .Returns(Result<string>.Success("xin chào"));
            Handler = new TranscribeAudioCommandHandler(
                User,
                Speech,
                new AiQuotaService(
                    Store,
                    Settings,
                    new FakeTimeProvider(),
                    BookingSettings.CreateDefault()
                ),
                Settings
            );
        }

        public Task<Result<TranscriptionDto>> RunAsync(byte[] wav) =>
            Handler.Handle(new TranscribeAudioCommand(wav), Ct).AsTask();
    }

    [Fact]
    public async Task Handler_SpeechUnavailable_Returns503_WithoutChargingQuota()
    {
        var f = new Fixture();
        f.Speech.IsAvailable.Returns(false);

        var result = await f.RunAsync(Wav());

        result.Error!.Code.ShouldBe("ai.speech_unavailable");
        result.Error!.Type.ShouldBe(ErrorType.ServiceUnavailable);
        await f.Speech.DidNotReceiveWithAnyArgs().TranscribeAsync(default, default, Ct);
        await f
            .Store.DidNotReceiveWithAnyArgs()
            .TryReserveTranscribeAsync(default, default, default, Ct);
    }

    [Fact]
    public async Task Handler_InvalidAudio_DoesNotChargeQuota()
    {
        var f = new Fixture();

        var result = await f.RunAsync(Wav(channels: 2));

        result.Error!.Code.ShouldBe("ai.audio_invalid_format");
        await f
            .Store.DidNotReceiveWithAnyArgs()
            .TryReserveTranscribeAsync(default, default, default, Ct);
    }

    [Fact]
    public async Task Handler_QuotaExhausted_Returns429_AndDoesNotTranscribe()
    {
        var f = new Fixture();
        f.Store.TryReserveTranscribeAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(false);

        var result = await f.RunAsync(Wav());

        result.Error!.Code.ShouldBe("ai.quota_exceeded");
        await f.Speech.DidNotReceiveWithAnyArgs().TranscribeAsync(default, default, Ct);
    }

    [Fact]
    public async Task Handler_EngineFailure_RefundsQuota()
    {
        var f = new Fixture();
        f.Speech.TranscribeAsync(
                Arg.Any<ReadOnlyMemory<byte>>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Result<string>.Failure(AiErrors.Timeout));

        var result = await f.RunAsync(Wav());

        result.Error!.Code.ShouldBe("ai.timeout");
        await f
            .Store.Received(1)
            .RefundTranscribeAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handler_Cancelled_DoesNotRefundQuota_AndRethrows()
    {
        var f = new Fixture();
        f.Speech.TranscribeAsync(
                Arg.Any<ReadOnlyMemory<byte>>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns<Task<Result<string>>>(_ => throw new OperationCanceledException());

        await Should.ThrowAsync<OperationCanceledException>(() => f.RunAsync(Wav()));

        await f.Store.DidNotReceiveWithAnyArgs().RefundTranscribeAsync(default, default, Ct);
    }

    [Fact]
    public async Task Handler_NonMachineFailure_DoesNotRefundQuota()
    {
        var f = new Fixture();
        f.Speech.TranscribeAsync(
                Arg.Any<ReadOnlyMemory<byte>>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Result<string>.Failure(AiErrors.AudioInvalidFormat));

        var result = await f.RunAsync(Wav());

        result.Error!.Code.ShouldBe("ai.audio_invalid_format");
        await f.Store.DidNotReceiveWithAnyArgs().RefundTranscribeAsync(default, default, Ct);
    }

    [Fact]
    public async Task Handler_Busy_RefundsQuota()
    {
        var f = new Fixture();
        f.Speech.TranscribeAsync(
                Arg.Any<ReadOnlyMemory<byte>>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>()
            )
            .Returns(Result<string>.Failure(AiErrors.Busy));

        await f.RunAsync(Wav());

        await f
            .Store.Received(1)
            .RefundTranscribeAsync(
                Arg.Any<Guid>(),
                Arg.Any<DateOnly>(),
                Arg.Any<CancellationToken>()
            );
    }

    [Fact]
    public async Task Handler_Anonymous_IsUnauthenticated()
    {
        var f = new Fixture();
        f.User.UserId.Returns((Guid?)null);

        var result = await f.RunAsync(Wav());

        result.IsFailure.ShouldBeTrue();
        result.Error!.Type.ShouldBe(ErrorType.Unauthorized);
    }

    [Fact]
    public void Handler_HasNoFileStorageDependency_SoAudioIsNeverSaved()
    {
        var parameters = typeof(TranscribeAudioCommandHandler)
            .GetConstructors()
            .Single()
            .GetParameters()
            .Select(p => p.ParameterType);

        parameters.ShouldNotContain(typeof(IFileStorage));
        parameters.ShouldNotContain(typeof(IAppDbContext));
    }

    // ---------- WhisperSpeechToText (không cần model thật) ----------

    private static WhisperSpeechToText Whisper(
        string modelPath,
        bool enabled = true,
        AiProviderKind provider = AiProviderKind.Ollama
    ) =>
        new(
            Options.Create(
                new AiOptions
                {
                    Speech = new AiSpeechOptions { Enabled = enabled, ModelPath = modelPath },
                }
            ),
            new AiSettings { Provider = provider },
            NullLogger<WhisperSpeechToText>.Instance
        );

    [Fact]
    public async Task Whisper_MissingModel_IsUnavailable_AndReturnsErrorWithoutThrowing()
    {
        using var whisper = Whisper(Path.Combine(Path.GetTempPath(), "khong-co-model.bin"));

        whisper.IsAvailable.ShouldBeFalse();
        var result = await whisper.TranscribeAsync(new byte[3200], null, Ct);
        result.Error!.Code.ShouldBe("ai.speech_unavailable");
    }

    [Fact]
    public void Whisper_DisabledByConfigOrProvider_IsUnavailable()
    {
        var model = Path.GetTempFileName();
        try
        {
            using var off = Whisper(model, enabled: false);
            using var disabled = Whisper(model, provider: AiProviderKind.Disabled);
            using var on = Whisper(model);

            off.IsAvailable.ShouldBeFalse();
            disabled.IsAvailable.ShouldBeFalse();
            on.IsAvailable.ShouldBeTrue(); // có tệp: chỉ biết chắc sau lần nạp đầu (lười)
        }
        finally
        {
            File.Delete(model);
        }
    }

    [Fact]
    public async Task Whisper_CorruptModel_FailsSoftly_ThenReportsUnavailable()
    {
        var model = Path.GetTempFileName();
        await File.WriteAllBytesAsync(model, new byte[4096], Ct);
        try
        {
            using var whisper = Whisper(model);
            // Đợt 10: âm thanh có tiếng (không phải toàn 0) để không bị bộ lọc im lặng trả rỗng trước khi chạm model.
            var tone = new byte[3200];
            for (var i = 0; i < tone.Length; i += 2)
            {
                var sample = (short)((i / 2 % 32) < 16 ? 12000 : -12000);
                tone[i] = (byte)(sample & 0xFF);
                tone[i + 1] = (byte)((sample >> 8) & 0xFF);
            }

            var first = await whisper.TranscribeAsync(tone, null, Ct);

            first.Error!.Code.ShouldBe("ai.speech_unavailable");
            whisper.IsAvailable.ShouldBeFalse();
        }
        finally
        {
            File.Delete(model);
        }
    }

    [Fact]
    public void ToFloatSamples_ConvertsLittleEndianPcm16()
    {
        // 0, 16384 (0,5), -32768 (-1), 32767.
        byte[] pcm = [0x00, 0x00, 0x00, 0x40, 0x00, 0x80, 0xFF, 0x7F];

        var samples = WhisperSpeechToText.ToFloatSamples(pcm);

        samples.Length.ShouldBe(4);
        samples[0].ShouldBe(0f);
        samples[1].ShouldBe(0.5f);
        samples[2].ShouldBe(-1f);
        samples[3].ShouldBe(32767f / 32768f);
    }

    [Theory]
    [InlineData(" [BLANK_AUDIO] ", "")]
    [InlineData("(âm nhạc)", "")]
    [InlineData("*tiếng ồn*", "")]
    [InlineData("  Xin chào các bạn.  ", "Xin chào các bạn.")]
    [InlineData(null, "")]
    public void CleanSegment_DropsNonSpeechMarkers(string? raw, string expected) =>
        WhisperSpeechToText.CleanSegment(raw).ShouldBe(expected);
}
