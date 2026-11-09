namespace TutorPlatform.Application.Ai.Safety;

public enum InputVerdict
{
    Allowed,
    Blocked,
    SelfHarm,
}

/// <summary>Kết quả kiểm đầu vào: <paramref name="Clean"/> để lưu, <paramref name="Masked"/> (đã che thông tin cá nhân) để gửi model.</summary>
public sealed record InputCheck(InputVerdict Verdict, string Clean, string Masked);

/// <summary>Kiểm duyệt câu hỏi: chuẩn hoá, tự hại thì trả câu mẫu (không qua model), danh sách chặn thì từ chối, che PII.</summary>
public sealed class AiInputGuard(IModerationData moderation)
{
    public InputCheck Check(string raw)
    {
        ArgumentNullException.ThrowIfNull(raw);
        var clean = TextFolding.Clean(raw);
        var verdict = InputVerdict.Allowed;
        if (moderation.SelfHarm.Contains(clean))
        {
            verdict = InputVerdict.SelfHarm;
        }
        else if (moderation.Blocked.Contains(clean))
        {
            verdict = InputVerdict.Blocked;
        }

        return new InputCheck(verdict, clean, PiiMasker.Mask(clean));
    }
}
