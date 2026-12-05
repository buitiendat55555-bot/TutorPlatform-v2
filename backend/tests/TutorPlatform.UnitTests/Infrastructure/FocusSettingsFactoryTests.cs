using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using TutorPlatform.Application.Focus;
using TutorPlatform.Infrastructure.Persistence;

namespace TutorPlatform.UnitTests.Infrastructure;

/// <summary>Đợt 5: cờ demo chế độ tập trung — chỉ rút phiên ngoài Production; Production bật cờ thì từ chối khởi động.</summary>
public class FocusSettingsFactoryTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "test";
        public string ContentRootPath { get; set; } = ".";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static IConfiguration Config(string? demo) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(
                demo is null ? [] : new Dictionary<string, string?> { ["Focus:DemoMode"] = demo }
            )
            .Build();

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public void Default_25Minutes(string env)
    {
        var settings = FocusSettingsFactory.Create(Config(null), new Env(env));

        settings.DemoMode.ShouldBeFalse();
        settings.SessionDuration.ShouldBe(TimeSpan.FromMinutes(25));
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Testing")]
    public void DemoMode_Local_60Seconds(string env)
    {
        var settings = FocusSettingsFactory.Create(Config("true"), new Env(env));

        settings.SessionDuration.ShouldBe(FocusSettings.DemoDuration);
        settings.SessionDuration.ShouldBe(TimeSpan.FromSeconds(60));
    }

    [Fact]
    public void DemoMode_Production_Throws() =>
        Should
            .Throw<InvalidOperationException>(() =>
                FocusSettingsFactory.Create(Config("true"), new Env("Production"))
            )
            .Message.ShouldContain("Focus:DemoMode");

    [Fact]
    public void NoEnvironment_DemoMode_Throws_Default_Ok()
    {
        Should.Throw<InvalidOperationException>(() =>
            FocusSettingsFactory.Create(Config("true"), null)
        );
        FocusSettingsFactory.Create(Config(null), null).DemoMode.ShouldBeFalse();
    }
}
