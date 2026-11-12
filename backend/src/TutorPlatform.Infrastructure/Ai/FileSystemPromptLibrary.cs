using System.Globalization;
using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai.Abstractions;

namespace TutorPlatform.Infrastructure.Ai;

/// <summary>
/// Nạp prompt từ <c>ai/prompts/*.md</c> một lần (front-matter <c>id</c>, <c>version</c>, <c>updated</c>). Thiếu thư mục, thiếu
/// prompt bắt buộc hoặc front-matter sai ⇒ ném lỗi (app dừng khi khởi động, xem <see cref="AiStartupCheck"/>).
/// </summary>
public sealed class FileSystemPromptLibrary : IPromptLibrary
{
    private readonly Dictionary<string, AiPrompt> _prompts;

    public FileSystemPromptLibrary(IOptions<AiOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var directory = AiPaths.Resolve(options.Value.PromptsPath);
        _prompts = LoadDirectory(directory);
        foreach (var id in PromptIds.Required)
        {
            if (!_prompts.ContainsKey(id))
            {
                throw new InvalidOperationException(
                    $"Thiếu prompt bắt buộc '{id}' trong thư mục prompt '{directory}'."
                );
            }
        }
    }

    public AiPrompt Get(string id) =>
        _prompts.TryGetValue(id, out var prompt)
            ? prompt
            : throw new KeyNotFoundException($"Không có prompt '{id}'.");

    /// <summary>Đọc mọi file <c>*.md</c> trong thư mục.</summary>
    public static Dictionary<string, AiPrompt> LoadDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"Không tìm thấy thư mục prompt '{directory}'.");
        }

        var result = new Dictionary<string, AiPrompt>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(directory, "*.md"))
        {
            var prompt = Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllText(file));
            result[prompt.Id] = prompt;
        }

        return result;
    }

    /// <summary>Tách front-matter (<c>---</c> … <c>---</c>) và nội dung; <c>id</c> phải trùng tên file.</summary>
    public static AiPrompt Parse(string fileName, string text)
    {
        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).TrimStart('﻿');
        if (!normalized.StartsWith("---\n", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Prompt '{fileName}' thiếu front-matter.");
        }

        var end = normalized.IndexOf("\n---", 4, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new InvalidOperationException($"Prompt '{fileName}' có front-matter không đóng.");
        }

        var header = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in normalized[4..end].Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var colon = line.IndexOf(':', StringComparison.Ordinal);
            if (colon > 0)
            {
                header[line[..colon].Trim()] = line[(colon + 1)..].Trim();
            }
        }

        if (!header.TryGetValue("id", out var id) || id != fileName)
        {
            throw new InvalidOperationException($"Prompt '{fileName}': id phải trùng tên file.");
        }

        if (
            !header.TryGetValue("version", out var versionText)
            || !int.TryParse(
                versionText,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var version
            )
            || version < 1
        )
        {
            throw new InvalidOperationException(
                $"Prompt '{fileName}': version phải là số nguyên ≥ 1."
            );
        }

        var body = normalized[(end + 4)..].Trim();
        if (body.Length == 0)
        {
            throw new InvalidOperationException($"Prompt '{fileName}' không có nội dung.");
        }

        return new AiPrompt(id, version, body);
    }
}

/// <summary>Tìm thư mục dữ liệu AI (<c>ai/prompts</c>, <c>ai/moderation</c>) cạnh ứng dụng hoặc ở gốc repo (dev).</summary>
public static class AiPaths
{
    public static string Resolve(string configured)
    {
        if (Path.IsPathRooted(configured))
        {
            return configured;
        }

        for (
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            dir is not null;
            dir = dir.Parent
        )
        {
            var candidate = Path.Combine(dir.FullName, configured);
            if (Directory.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(AppContext.BaseDirectory, configured);
    }

    /// <summary>Như <see cref="Resolve"/> nhưng cho một tệp (vd. model Whisper): trả đường dẫn đầu tiên tồn tại, không có thì đường dẫn cạnh ứng dụng.</summary>
    public static string ResolveFile(string configured)
    {
        if (Path.IsPathRooted(configured))
        {
            return configured;
        }

        for (
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            dir is not null;
            dir = dir.Parent
        )
        {
            var candidate = Path.Combine(dir.FullName, configured);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(AppContext.BaseDirectory, configured);
    }
}
