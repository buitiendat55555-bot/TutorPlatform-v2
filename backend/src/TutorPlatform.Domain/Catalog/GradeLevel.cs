using TutorPlatform.Domain.Common;
using TutorPlatform.Domain.Resources;

namespace TutorPlatform.Domain.Catalog;

/// <summary>Cấp học (Tiểu học, THCS, THPT, Luyện thi ĐH…), sắp xếp theo <see cref="SortOrder"/>.</summary>
public sealed class GradeLevel : Entity
{
    public const int NameMaxLength = 100;
    public const int SlugMaxLength = 100;

    private GradeLevel() { }

    private GradeLevel(string name, string slug, int sortOrder)
    {
        Name = name;
        Slug = slug;
        SortOrder = sortOrder;
    }

    public string Name { get; private set; } = string.Empty;

    public string Slug { get; private set; } = string.Empty;

    public int SortOrder { get; private set; }

    public static GradeLevel Create(string name, string slug, int sortOrder)
    {
        var validName = DomainGuard.RequiredText(
            name,
            NameMaxLength,
            "grade_level.invalid_name",
            MessageFormat.Format(DomainMessages.GradeLevelInvalidName, NameMaxLength)
        );
        var validSlug = DomainGuard.Slug(
            slug,
            SlugMaxLength,
            "grade_level.invalid_slug",
            DomainMessages.GradeLevelInvalidSlug
        );
        if (sortOrder < 0)
        {
            throw new DomainException(
                "grade_level.invalid_sort_order",
                DomainMessages.GradeLevelInvalidSortOrder
            );
        }

        return new GradeLevel(validName, validSlug, sortOrder);
    }
}
