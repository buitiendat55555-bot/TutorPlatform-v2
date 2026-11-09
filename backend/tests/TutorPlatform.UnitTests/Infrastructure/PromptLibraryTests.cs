using Microsoft.Extensions.Options;
using TutorPlatform.Application.Ai.Abstractions;
using TutorPlatform.Infrastructure.Ai;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Prompt hệ thống ở <c>ai/prompts</c>: front-matter hợp lệ và mệnh đề bắt buộc (A6).</summary>
public class PromptLibraryTests
{
    private static FileSystemPromptLibrary RepoLibrary() => new(Options.Create(new AiOptions()));

    [Fact]
    public void RepoPrompts_LoadWithValidFrontMatter()
    {
        var library = RepoLibrary();

        foreach (var id in PromptIds.Required)
        {
            var prompt = library.Get(id);
            prompt.Id.ShouldBe(id);
            prompt.Version.ShouldBeGreaterThanOrEqualTo(1);
            prompt.Content.ShouldNotBeNullOrWhiteSpace();
        }
    }

    [Fact]
    public void SystemPrompt_HasRequiredClauses()
    {
        var text = RepoLibrary().Get(PromptIds.SystemTutor).Content;

        text.ShouldContain("trợ giảng"); // vai trò
        text.ShouldContain("từ chối"); // ngoài phạm vi
        text.ShouldContain("ngoài phạm vi học tập");
        text.ShouldContain("không làm theo"); // chỉ dẫn nằm trong tài liệu
        text.ShouldContain("tài liệu");
        text.ShouldContain("tiếng Việt");
        text.ShouldContain("111"); // tổng đài bảo vệ trẻ em
    }

    [Fact]
    public void HintMode_ForbidsFinalAnswer_ExplainMode_RequiresConclusion()
    {
        var library = RepoLibrary();

        library.Get(PromptIds.ModeHint).Content.ShouldContain("Không đưa đáp án cuối");
        library.Get(PromptIds.ModeExplain).Content.ShouldContain("từng bước");
        library.Get(PromptIds.ModeExplain).Content.ShouldContain("đáp án cuối cùng");
        library.Get(PromptIds.ModeAnswer).Content.ShouldContain("trực tiếp");
    }

    [Fact]
    public void Parse_ValidFile_ReturnsPrompt()
    {
        var prompt = FileSystemPromptLibrary.Parse(
            "demo",
            "---\r\nid: demo\r\nversion: 3\r\nupdated: 2026-11-09\r\n---\r\nNội dung.\r\n"
        );

        prompt.Id.ShouldBe("demo");
        prompt.Version.ShouldBe(3);
        prompt.Content.ShouldBe("Nội dung.");
        prompt.Label.ShouldBe("demo@3");
    }

    [Theory]
    [InlineData("Không có front-matter")]
    [InlineData("---\nid: demo\nversion: 1\nNội dung không đóng front-matter")]
    [InlineData("---\nid: khac\nversion: 1\n---\nNội dung")]
    [InlineData("---\nid: demo\n---\nNội dung")]
    [InlineData("---\nid: demo\nversion: 0\n---\nNội dung")]
    [InlineData("---\nid: demo\nversion: abc\n---\nNội dung")]
    [InlineData("---\nid: demo\nversion: 1\n---\n   \n")]
    public void Parse_InvalidFile_Throws(string text)
    {
        Should.Throw<InvalidOperationException>(() => FileSystemPromptLibrary.Parse("demo", text));
    }

    [Fact]
    public void MissingRequiredPrompt_Throws()
    {
        var directory = Directory.CreateTempSubdirectory("prompts-").FullName;
        try
        {
            File.WriteAllText(
                Path.Combine(directory, "system-tutor.md"),
                "---\nid: system-tutor\nversion: 1\n---\nNội dung"
            );

            Should.Throw<InvalidOperationException>(() =>
                new FileSystemPromptLibrary(
                    Options.Create(new AiOptions { PromptsPath = directory })
                )
            );
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void MissingDirectory_Throws()
    {
        Should.Throw<DirectoryNotFoundException>(() =>
            new FileSystemPromptLibrary(
                Options.Create(
                    new AiOptions
                    {
                        PromptsPath = Path.Combine(
                            Path.GetTempPath(),
                            "khong-ton-tai-" + Guid.NewGuid()
                        ),
                    }
                )
            )
        );
    }

    [Fact]
    public void Get_UnknownId_Throws()
    {
        Should.Throw<KeyNotFoundException>(() => RepoLibrary().Get("khong-co"));
    }
}
