using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TutorPlatform.Infrastructure.Email;

namespace TutorPlatform.UnitTests.Infrastructure;

public class AppOptionsValidatorTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "TutorPlatform.Api";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static bool IsValid(string url, string environment) =>
        new AppOptionsValidator(new Env(environment))
            .Validate(null, new AppOptions { WebBaseUrl = url })
            .Succeeded;

    [Theory]
    [InlineData("https://tutorplatform.pages.dev")]
    [InlineData("https://tutorplatform.pages.dev/")]
    [InlineData("https://web.example.com:8443")]
    public void Https_OriginOnly_IsValidInProduction(string url) =>
        IsValid(url, "Production").ShouldBeTrue();

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public void Http_IsAllowedOnlyInDevelopmentAndTesting(string environment)
    {
        IsValid("http://localhost:5173", environment).ShouldBeTrue();
        IsValid("http://localhost:5173", "Production").ShouldBeFalse();
        IsValid("http://localhost:5173", "Staging").ShouldBeFalse();
    }

    [Theory]
    [InlineData("https://web.example.com/app")]
    [InlineData("https://web.example.com/?next=x")]
    [InlineData("https://web.example.com/#frag")]
    [InlineData("https://user:pass@web.example.com")]
    [InlineData("ftp://web.example.com")]
    [InlineData("javascript:alert(1)")]
    [InlineData("web.example.com")]
    [InlineData("")]
    public void PathQueryCredentialsOrBadScheme_AreRejected(string url)
    {
        IsValid(url, "Development").ShouldBeFalse();
        IsValid(url, "Production").ShouldBeFalse();
    }
}
