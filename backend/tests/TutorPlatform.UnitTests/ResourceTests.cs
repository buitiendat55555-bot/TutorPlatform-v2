using System.Globalization;
using System.Reflection;
using System.Resources;
using TutorPlatform.Application.Auth;
using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.UnitTests;

/// <summary>
/// Lớp truy cập strongly-typed sinh từ <c>Resources/*.resx</c> (internal) của từng project: tên manifest đúng, mọi khoá
/// có giá trị tiếng Việt, mẫu có tham số hợp lệ, và kết quả không phụ thuộc culture của máy chủ.
/// </summary>
public class ResourceTests
{
    public static TheoryData<string> AccessorTypes =>
        [
            "TutorPlatform.Domain.Resources.DomainMessages, TutorPlatform.Domain",
            "TutorPlatform.Application.Resources.Messages, TutorPlatform.Application",
            "TutorPlatform.Infrastructure.Resources.InfrastructureMessages, TutorPlatform.Infrastructure",
            "TutorPlatform.Api.Resources.ApiMessages, TutorPlatform.Api",
        ];

    [Theory]
    [MemberData(nameof(AccessorTypes))]
    public void EveryProperty_ResolvesToNonEmptyText(string typeName)
    {
        var properties = StringProperties(AccessorType(typeName));

        properties.ShouldNotBeEmpty();
        foreach (var property in properties)
        {
            var value = (string?)property.GetValue(null);
            value.ShouldNotBeNullOrWhiteSpace($"{typeName}.{property.Name}");
        }
    }

    [Theory]
    [MemberData(nameof(AccessorTypes))]
    public void EveryKey_HasAccessorProperty_AndValidFormat(string typeName)
    {
        var type = AccessorType(typeName);
        var names = StringProperties(type).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        var resources = ResourceManagerOf(type)
            .GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true)
            .ShouldNotBeNull();

        foreach (System.Collections.DictionaryEntry entry in resources)
        {
            var key = (string)entry.Key;
            names.ShouldContain(key);
            // Mẫu có ngoặc nhọn sai (vd. "{0") ném FormatException khi điền tham số.
            Should.NotThrow(
                () =>
                    string.Format(
                        CultureInfo.InvariantCulture,
                        (string)entry.Value!,
                        "a",
                        "b",
                        "c"
                    ),
                $"{typeName}.{key}"
            );
        }
    }

    [Theory]
    [MemberData(nameof(AccessorTypes))]
    public void OtherUiCulture_FallsBackToVietnameseNeutral(string typeName)
    {
        var manager = ResourceManagerOf(AccessorType(typeName));
        var key = StringProperties(AccessorType(typeName))[0].Name;

        manager
            .GetString(key, CultureInfo.GetCultureInfo("en-US"))
            .ShouldBe(manager.GetString(key, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void ApplicationError_ComesFromResource()
    {
        AuthErrors.InvalidCredentials.Description.ShouldBe("Email hoặc mật khẩu không đúng.");
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("vi-VN")]
    [InlineData("")]
    public void HourlyRateMessage_FormatsMoneyAsVnd_RegardlessOfServerCulture(string culture)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);

            var ex = Should.Throw<DomainException>(() =>
                TutorProfile.Create(Guid.NewGuid(), 0m, TeachingMode.Online)
            );

            ex.Message.ShouldBe(
                "Học phí/giờ phải là số VND nguyên, lớn hơn 0 và không quá 10.000.000."
            );
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    private static Type AccessorType(string typeName) =>
        Type.GetType(typeName, throwOnError: true)!;

    private static PropertyInfo[] StringProperties(Type type) =>
        type.GetProperties(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
            .Where(p => p.PropertyType == typeof(string))
            .ToArray();

    private static ResourceManager ResourceManagerOf(Type type) =>
        (ResourceManager)
            type.GetProperty(
                        "ResourceManager",
                        BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public
                    )!
                .GetValue(null)!;
}
