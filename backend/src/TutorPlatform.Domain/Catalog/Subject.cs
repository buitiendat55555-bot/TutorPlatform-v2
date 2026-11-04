using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Catalog;

/// <summary>Môn học (Toán, Tiếng Anh, IELTS…). <see cref="Slug"/> duy nhất, dùng trong URL và bộ lọc.</summary>
public sealed class Subject : Entity
{
    public const int NameMaxLength = 100;
    public const int SlugMaxLength = 100;

    private Subject() { }

    private Subject(string name, string slug)
    {
        Name = name;
        Slug = slug;
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    /// <summary>Môn ngừng hoạt động không hiện trong bộ lọc nhưng vẫn giữ cho dữ liệu cũ.</summary>
    public bool IsActive { get; private set; }

    public static Subject Create(string name, string slug) => new(ValidName(name), ValidSlug(slug));

    public void Rename(string name) => Name = ValidName(name);

    public void Activate() => IsActive = true;

    public void Deactivate() => IsActive = false;

    private static string ValidName(string name) =>
        DomainGuard.RequiredText(
            name,
            NameMaxLength,
            "subject.invalid_name",
            MessageFormat.Format(DomainMessages.SubjectInvalidName, NameMaxLength)
        );

    private static string ValidSlug(string slug) =>
        DomainGuard.Slug(
            slug,
            SlugMaxLength,
            "subject.invalid_slug",
            DomainMessages.SubjectInvalidSlug
        );
}
