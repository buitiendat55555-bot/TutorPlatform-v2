using System.Globalization;
using TutorPlatform.Application.Resources;
using TutorPlatform.Application.Tutors.Common;
using TutorPlatform.Application.Tutors.Search;
using TutorPlatform.Domain.Tutors;

namespace TutorPlatform.Application.Ai.Matching;

/// <summary>
/// Dựng lý do gợi ý TỪ DỮ LIỆU (A15): môn/cấp khớp bộ lọc, học phí trong ngân sách, hình thức, khu vực, điểm đánh giá, kinh
/// nghiệm, và độ gần của phần giới thiệu (khoảng cách vector đo được). Không có chữ nào do model sinh nên không thể bịa.
/// </summary>
public static class MatchReasonBuilder
{
    public const int MaxReasons = 5;

    /// <summary>Điểm đánh giá tối thiểu để nêu thành lý do.</summary>
    public const decimal MinNotableRating = 4m;

    public const int MinNotableExperienceYears = 3;

    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

    /// <param name="distance">Khoảng cách cosine tới nhu cầu; <c>null</c> khi hồ sơ chưa có embedding.</param>
    /// <param name="maxDistance">Ngưỡng coi là "gần" (<c>AI:Rag:MaxDistance</c>).</param>
    public static IReadOnlyList<string> Build(
        TutorSummaryDto tutor,
        TutorNeedFilters filters,
        double? distance,
        double maxDistance
    )
    {
        ArgumentNullException.ThrowIfNull(tutor);
        ArgumentNullException.ThrowIfNull(filters);
        var reasons = new List<string>();

        AddSubjectReason(reasons, tutor, filters);

        if (filters.MaxHourlyRate is { } budget && tutor.HourlyRate <= budget)
        {
            reasons.Add(
                AiText.Format(
                    Messages.AiTutorReasonBudget,
                    TutorValidation.Vnd(tutor.HourlyRate),
                    TutorValidation.Vnd(budget)
                )
            );
        }

        switch (filters.Mode)
        {
            case TeachingMode.Online
                when tutor.TeachingMode is TeachingMode.Online or TeachingMode.Both:
                reasons.Add(Messages.AiTutorReasonOnline);
                break;
            case TeachingMode.Offline
                when tutor.TeachingMode is TeachingMode.Offline or TeachingMode.Both:
                reasons.Add(Messages.AiTutorReasonOffline);
                break;
        }

        if (!string.IsNullOrWhiteSpace(filters.Area) && !string.IsNullOrWhiteSpace(tutor.Area))
        {
            reasons.Add(AiText.Format(Messages.AiTutorReasonArea, tutor.Area.Trim()));
        }

        if (tutor.ReviewCount > 0 && tutor.RatingAverage >= MinNotableRating)
        {
            reasons.Add(
                AiText.Format(
                    Messages.AiTutorReasonRating,
                    tutor.RatingAverage.ToString("0.0", Vi),
                    tutor.ReviewCount
                )
            );
        }

        if (tutor.YearsOfExperience >= MinNotableExperienceYears)
        {
            reasons.Add(AiText.Format(Messages.AiTutorReasonExperience, tutor.YearsOfExperience));
        }

        if (distance is { } d && d <= maxDistance)
        {
            reasons.Add(Messages.AiTutorReasonSimilar);
        }

        return reasons.Take(MaxReasons).ToList();
    }

    private static void AddSubjectReason(
        List<string> reasons,
        TutorSummaryDto tutor,
        TutorNeedFilters filters
    )
    {
        if (filters.SubjectId is { } subjectId && filters.GradeLevelId is { } gradeId)
        {
            var pair = tutor.Subjects.FirstOrDefault(s =>
                s.SubjectId == subjectId && s.GradeLevelId == gradeId
            );
            if (pair is not null)
            {
                reasons.Add(
                    AiText.Format(
                        Messages.AiTutorReasonSubjectGrade,
                        pair.SubjectName,
                        pair.GradeLevelName
                    )
                );
                return;
            }
        }

        if (
            filters.SubjectId is { } onlySubject
            && tutor.Subjects.FirstOrDefault(s => s.SubjectId == onlySubject) is { } subject
        )
        {
            reasons.Add(AiText.Format(Messages.AiTutorReasonSubject, subject.SubjectName));
        }
        else if (
            filters.GradeLevelId is { } onlyGrade
            && tutor.Subjects.FirstOrDefault(s => s.GradeLevelId == onlyGrade) is { } grade
        )
        {
            reasons.Add(AiText.Format(Messages.AiTutorReasonGrade, grade.GradeLevelName));
        }
    }
}
