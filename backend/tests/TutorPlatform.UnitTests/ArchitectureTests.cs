using System.Reflection;
using NetArchTest.Rules;

namespace TutorPlatform.UnitTests;

public class ArchitectureTests
{
    private const string ApplicationNamespace = "TutorPlatform.Application";
    private const string InfrastructureNamespace = "TutorPlatform.Infrastructure";
    private const string ApiNamespace = "TutorPlatform.Api";
    private const string EfCoreNamespace = "Microsoft.EntityFrameworkCore";
    private const string AspNetCoreNamespace = "Microsoft.AspNetCore";

    private static readonly Assembly DomainAssembly =
        typeof(global::TutorPlatform.Domain.AssemblyReference).Assembly;
    private static readonly Assembly ApplicationAssembly =
        typeof(global::TutorPlatform.Application.AssemblyReference).Assembly;
    private static readonly Assembly InfrastructureAssembly =
        typeof(global::TutorPlatform.Infrastructure.AssemblyReference).Assembly;

    [Fact]
    public void Infrastructure_ShouldNotDependOn_Api()
    {
        string[] forbidden = [ApiNamespace];

        var result = Types
            .InAssembly(InfrastructureAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
        AssertNoReferencedAssembly(InfrastructureAssembly, forbidden);
    }

    [Fact]
    public void Domain_ShouldNotDependOn_OtherLayers()
    {
        string[] forbidden =
        [
            ApplicationNamespace,
            InfrastructureNamespace,
            ApiNamespace,
            EfCoreNamespace,
            AspNetCoreNamespace,
        ];

        var result = Types
            .InAssembly(DomainAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
        AssertNoReferencedAssembly(DomainAssembly, forbidden);
    }

    // A1: Application chỉ biết abstraction Microsoft.Extensions.AI; provider (Ollama), Whisper, trích văn bản nằm ở Infrastructure.
    [Fact]
    public void Application_ShouldNotDependOn_AiProviders()
    {
        string[] forbidden =
        [
            "OllamaSharp",
            "Whisper",
            "UglyToad.PdfPig",
            "DocumentFormat.OpenXml",
        ];

        var result = Types
            .InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
        AssertNoReferencedAssembly(ApplicationAssembly, forbidden);
        AssertNoReferencedAssembly(DomainAssembly, forbidden);
    }

    [Fact]
    public void Application_ShouldNotDependOn_InfrastructureOrApi()
    {
        string[] forbidden =
        [
            InfrastructureNamespace,
            ApiNamespace,
            EfCoreNamespace,
            AspNetCoreNamespace,
        ];

        var result = Types
            .InAssembly(ApplicationAssembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbidden)
            .GetResult();

        Assert.True(result.IsSuccessful, FailingTypes(result));
        AssertNoReferencedAssembly(ApplicationAssembly, forbidden);
    }

    // NetArchTest chỉ phát hiện phụ thuộc khi có type tham chiếu; kiểm thêm danh sách assembly được tham chiếu.
    private static void AssertNoReferencedAssembly(Assembly assembly, string[] forbiddenPrefixes)
    {
        var violations = assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name ?? string.Empty)
            .Where(name =>
                forbiddenPrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.Ordinal))
            )
            .ToList();

        Assert.True(
            violations.Count == 0,
            $"{assembly.GetName().Name} tham chiếu assembly bị cấm: {string.Join(", ", violations)}"
        );
    }

    private static string FailingTypes(NetArchTest.Rules.TestResult result) =>
        $"Type vi phạm: {string.Join(", ", result.FailingTypeNames ?? [])}";
}
