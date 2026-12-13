using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentValidation;
using TutorPlatform.Application.Resources;

namespace TutorPlatform.Application.Classroom;

/// <summary>Giới hạn nét vẽ và tín hiệu (R10, R8) — dùng chung cho validator và tài liệu hợp đồng.</summary>
public static partial class WhiteboardLimits
{
    public const int StrokeIdMaxLength = 64;
    public const int MaxPointsPerStroke = 2000;
    public const int TextMaxLength = 500;
    public const double MinWidth = 1;
    public const double MaxWidth = 50;
    public const int SignalPayloadMaxBytes = 16 * 1024;

    public const string ToolText = "text";

    public static readonly IReadOnlySet<string> Tools = new HashSet<string>(
        ["pen", "highlighter", "eraser", "line", "rect", "ellipse", ToolText],
        StringComparer.Ordinal
    );

    /// <summary>
    /// Loại tín hiệu chuyển tiếp. <c>media</c> (Đợt 15, lớp nhóm): báo bật/tắt camera (<c>{"video": false}</c>) để bên nhận
    /// hiện ảnh đại diện + "Chưa bật camera" thay vì khung đen của track đã tắt.
    /// </summary>
    public static readonly IReadOnlySet<string> SignalTypes = new HashSet<string>(
        ["offer", "answer", "ice", "hangup", "media"],
        StringComparer.Ordinal
    );

    [GeneratedRegex("^#[0-9A-Fa-f]{6}$", RegexOptions.CultureInvariant)]
    public static partial Regex ColorPattern();

    [GeneratedRegex("^[A-Za-z0-9_.:-]{1,64}$", RegexOptions.CultureInvariant)]
    public static partial Regex StrokeIdPattern();

    /// <summary>Kích thước (byte UTF-8) của payload JSON; thiếu payload ⇒ 0.</summary>
    public static int PayloadBytes(JsonElement payload) =>
        payload.ValueKind == JsonValueKind.Undefined
            ? 0
            : Encoding.UTF8.GetByteCount(payload.GetRawText());

    public static bool IsValidStrokeId(string? id) =>
        id is not null && StrokeIdPattern().IsMatch(id);

    /// <summary>Số chữ số thập phân giữ lại của toạ độ (đủ chính xác cho khung 10 000 px, giảm dung lượng ảnh chụp).</summary>
    public const int CoordinateDecimals = 4;

    /// <summary>Tuỳ chọn JSON của ảnh chụp/nét (camelCase như hub).</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Số byte UTF-8 của nét trong JSON ảnh chụp (kèm dấu phẩy phân tách).</summary>
    public static int StrokeBytes(StrokeDto stroke) =>
        JsonSerializer.SerializeToUtf8Bytes(stroke, Json).Length + 1;

    /// <summary>Làm tròn toạ độ về <see cref="CoordinateDecimals"/> chữ số (nét đã kiểm hợp lệ: số trong [0, 1]).</summary>
    public static StrokeDto RoundCoordinates(StrokeDto stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        return stroke with
        {
            Points =
            [
                .. stroke.Points.Select(p =>
                    (IReadOnlyList<double>)
                        [
                            .. p.Select(v =>
                                Math.Round(v, CoordinateDecimals, MidpointRounding.AwayFromZero)
                            ),
                        ]
                ),
            ],
        };
    }
}

/// <summary>
/// Kiểm một nét vẽ: id <c>[A-Za-z0-9_.:-]{1,64}</c>; tool thuộc danh sách; màu <c>#RRGGBB</c>; độ dày 1–50; 1–2000 điểm, mỗi
/// điểm đúng 2 số hữu hạn trong [0, 1]; chữ (chỉ tool <c>text</c>, bắt buộc) ≤ 500 ký tự.
/// </summary>
public sealed class StrokeDtoValidator : AbstractValidator<StrokeDto>
{
    public StrokeDtoValidator()
    {
        RuleFor(x => x.Id)
            .Must(WhiteboardLimits.IsValidStrokeId)
            .WithMessage(Messages.ClassroomStrokeIdInvalid);
        RuleFor(x => x.Tool)
            .Must(t => t is not null && WhiteboardLimits.Tools.Contains(t))
            .WithMessage(Messages.ClassroomStrokeToolInvalid);
        RuleFor(x => x.Color)
            .Must(c => c is not null && WhiteboardLimits.ColorPattern().IsMatch(c))
            .WithMessage(Messages.ClassroomStrokeColorInvalid);
        RuleFor(x => x.Width)
            .Must(w =>
                double.IsFinite(w)
                && w >= WhiteboardLimits.MinWidth
                && w <= WhiteboardLimits.MaxWidth
            )
            .WithMessage(Messages.ClassroomStrokeWidthInvalid);
        RuleFor(x => x.Points)
            .Must(points =>
                points is { Count: > 0 and <= WhiteboardLimits.MaxPointsPerStroke }
                && points.All(p =>
                    p is { Count: 2 } && p.All(v => double.IsFinite(v) && v is >= 0 and <= 1)
                )
            )
            .WithMessage(Messages.ClassroomStrokePointsInvalid);
        RuleFor(x => x.Text)
            .Must(
                (stroke, text) =>
                    stroke.Tool == WhiteboardLimits.ToolText
                        ? !string.IsNullOrWhiteSpace(text)
                            && text.Length <= WhiteboardLimits.TextMaxLength
                        : text is null
            )
            .WithMessage(Messages.ClassroomStrokeTextInvalid);
    }
}

/// <summary>Kiểm tín hiệu WebRTC: loại thuộc <c>offer|answer|ice|hangup|media</c>, payload ≤ 16 KB (UTF-8).</summary>
public static class SignalRules
{
    public static IRuleBuilderOptions<T, string?> ValidSignalType<T>(
        this IRuleBuilder<T, string?> rule
    ) =>
        rule.Must(t => t is not null && WhiteboardLimits.SignalTypes.Contains(t))
            .WithMessage(Messages.ClassroomSignalTypeInvalid);

    public static IRuleBuilderOptions<T, JsonElement> ValidSignalPayload<T>(
        this IRuleBuilder<T, JsonElement> rule
    ) =>
        rule.Must(p => WhiteboardLimits.PayloadBytes(p) <= WhiteboardLimits.SignalPayloadMaxBytes)
            .WithMessage(
                Chat.ChatText.Format(
                    Messages.ClassroomSignalPayloadTooLarge,
                    WhiteboardLimits.SignalPayloadMaxBytes / 1024
                )
            );
}
