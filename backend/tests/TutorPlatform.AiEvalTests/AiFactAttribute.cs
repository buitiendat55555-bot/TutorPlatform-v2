namespace TutorPlatform.AiEvalTests;

/// <summary>
/// Test cần Ollama thật. Mặc định <b>bỏ qua</b> để <c>dotnet test backend/TutorPlatform.slnx</c> trên máy dev không chạy nhầm
/// (chậm, cần model đã tải, kết quả không tất định). Bật bằng biến môi trường <c>RUN_AI_TESTS=1</c> (kèm
/// <c>--filter "Category=AI"</c>); endpoint/model lấy từ <c>AI__Endpoint</c>, <c>AI__ChatModel</c>… như ứng dụng. CI lọc
/// <c>Category!=AI</c> nên không chạy.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class AiFactAttribute : FactAttribute
{
    public const string EnableVariable = "RUN_AI_TESTS";

    public AiFactAttribute(
        [System.Runtime.CompilerServices.CallerFilePath] string? sourceFilePath = null,
        [System.Runtime.CompilerServices.CallerLineNumber] int sourceLineNumber = -1
    )
        : base(sourceFilePath, sourceLineNumber)
    {
        if (Environment.GetEnvironmentVariable(EnableVariable) != "1")
        {
            Skip = $"Cần Ollama thật. Đặt {EnableVariable}=1 và chạy --filter \"Category=AI\".";
        }
    }
}
