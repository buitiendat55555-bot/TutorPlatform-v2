namespace TutorPlatform.Domain.Blog;

/// <summary>Trạng thái bài viết: nháp (chỉ admin thấy) hoặc đã xuất bản (công khai).</summary>
public enum BlogPostStatus
{
    Draft = 0,
    Published = 1,
}
