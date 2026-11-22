using Microsoft.EntityFrameworkCore;
using TutorPlatform.Domain.Blog;

namespace TutorPlatform.Infrastructure.Persistence.Seeding;

/// <summary>
/// Blog demo: ba bài viết hướng dẫn (hai bài đã xuất bản, một bản nháp), tác giả là tài khoản admin demo. Idempotent theo
/// slug: bài đã có (dù admin đã sửa/xoá nháp rồi tạo lại) không bị ghi đè. Bỏ qua nếu chưa có tài khoản admin.
/// </summary>
public sealed partial class DemoSeeder
{
    private async Task SeedBlogAsync(string adminEmail, CancellationToken cancellationToken)
    {
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            return;
        }

        var slugs = BlogDemoData.Posts.Select(p => p.Slug).ToList();
        var existing = await db
            .BlogPosts.Where(p => slugs.Contains(p.Slug))
            .Select(p => p.Slug)
            .ToListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();
        var added = false;
        foreach (var seed in BlogDemoData.Posts.Where(p => !existing.Contains(p.Slug)))
        {
            var post = BlogPost.Create(
                admin.Id,
                seed.Slug,
                seed.Title,
                seed.Summary,
                seed.Body,
                null,
                seed.Tags
            );
            if (seed.Published)
            {
                post.Publish(now.AddDays(-seed.DaysAgo));
            }

            db.BlogPosts.Add(post);
            added = true;
        }

        if (added)
        {
            await db.SaveChangesAsync(cancellationToken);
        }
    }
}

/// <summary>Nội dung blog demo (Markdown thuần, không số liệu thống kê).</summary>
internal static class BlogDemoData
{
    public sealed record Seed(
        string Slug,
        string Title,
        string Summary,
        string Body,
        string[] Tags,
        bool Published,
        int DaysAgo
    );

    public static IReadOnlyList<Seed> Posts { get; } =
    [
        new(
            "meo-hoc-online-hieu-qua",
            "Năm mẹo giúp buổi học online hiệu quả hơn",
            "Chuẩn bị đơn giản trước và trong buổi học trực tuyến giúp bạn tập trung hơn và tận dụng tốt thời gian với gia sư.",
            """
            Học trực tuyến tiện lợi, nhưng cũng dễ bị xao nhãng hơn học trực tiếp. Dưới đây là năm thói quen nhỏ giúp mỗi buổi học có giá trị hơn.

            ## 1. Chuẩn bị không gian và thiết bị

            - Chọn nơi yên tĩnh, đủ sáng, để gia sư nhìn rõ bạn và bảng viết.
            - Kiểm tra mạng, micro, tai nghe và camera **trước giờ học** vài phút.
            - Cất điện thoại hoặc tắt thông báo không cần thiết.

            ## 2. Đặt mục tiêu cho từng buổi

            Trước buổi học, hãy ghi ra một đến hai điều bạn muốn hiểu rõ, ví dụ "cách giải phương trình bậc hai" hoặc "viết đoạn văn nghị luận". Gửi mục tiêu cho gia sư qua tin nhắn để thầy cô chuẩn bị đúng trọng tâm.

            ## 3. Chủ động hỏi và nói ra chỗ chưa hiểu

            Qua màn hình, gia sư khó nhận ra bạn đang bối rối. Đừng ngại ngắt lời để hỏi lại; câu hỏi cụ thể ("em chưa hiểu bước chuyển vế này") giúp gia sư giải thích đúng chỗ.

            ## 4. Ghi chép và làm lại bài ngay sau buổi học

            Ghi lại ý chính bằng lời của mình, rồi làm lại một bài tương tự mà không nhìn lời giải. Cách này giúp bạn kiểm tra xem mình đã thật sự hiểu hay chỉ đang nhớ lại lời giải.

            ## 5. Giữ nhịp học đều đặn

            Học đều đặn, mỗi lần vừa sức, thường hiệu quả hơn học dồn. Hãy đặt lịch định kỳ với gia sư và dùng nhắc lịch của nền tảng để không bỏ lỡ buổi học.
            """,
            ["học online", "mẹo học tập"],
            true,
            14
        ),
        new(
            "cach-chon-gia-su-phu-hop",
            "Cách chọn gia sư phù hợp với mục tiêu của bạn",
            "Những tiêu chí thực tế để so sánh gia sư: môn và cấp học, phong cách dạy, lịch rảnh, học phí và đánh giá từ học viên trước.",
            """
            Gia sư giỏi chưa chắc là gia sư phù hợp với bạn. Hãy bắt đầu từ mục tiêu của chính mình, rồi so sánh theo các tiêu chí dưới đây.

            ## Xác định mục tiêu trước

            Bạn cần củng cố kiến thức nền, ôn thi, hay luyện một kỹ năng cụ thể? Mục tiêu khác nhau cần cách dạy khác nhau.

            ## Các tiêu chí nên xem

            - **Môn và cấp học**: dùng bộ lọc để chỉ xem gia sư dạy đúng môn, đúng cấp.
            - **Kinh nghiệm và giới thiệu**: đọc phần giới thiệu và xem video (nếu có) để hình dung phong cách dạy.
            - **Lịch rảnh**: chọn người có khung giờ khớp lịch của bạn để học đều đặn.
            - **Học phí**: so sánh mức phí theo giờ trong khả năng của bạn; hãy cân nhắc cả giá trị lâu dài, không chỉ giá thấp nhất.
            - **Đánh giá của học viên trước**: đọc nhận xét cụ thể, không chỉ nhìn số sao.
            - **Hình thức**: học online hay trực tiếp, và khu vực nếu học tại chỗ.

            ## Thử một buổi rồi quyết định

            Đặt một buổi đầu tiên và đánh giá: gia sư có lắng nghe không, giải thích có dễ hiểu không, bạn có thoải mái đặt câu hỏi không. Nếu chưa hợp, bạn hoàn toàn có thể thử gia sư khác.

            ## Dùng gợi ý bằng ngôn ngữ tự nhiên

            Bạn có thể mô tả nhu cầu bằng vài câu, ví dụ "cần gia sư toán lớp 9 ôn thi vào lớp 10, học buổi tối", và để hệ thống gợi ý các gia sư gần với mô tả đó. Hãy xem gợi ý như điểm khởi đầu và tự kiểm tra hồ sơ trước khi đặt lịch.
            """,
            ["chọn gia sư", "hướng dẫn"],
            true,
            7
        ),
        new(
            "dung-tro-giang-ai-chay-cuc-bo",
            "Dùng trợ giảng AI chạy cục bộ để học tốt hơn",
            "Trợ giảng AI giúp hỏi đáp, gợi ý từng bước và ôn tập từ tài liệu của bạn; mô hình chạy trên máy chủ riêng, không gửi dữ liệu ra dịch vụ AI bên ngoài.",
            """
            Trợ giảng AI là công cụ hỗ trợ bên cạnh gia sư, không thay thế gia sư. Bài này giới thiệu cách dùng hiệu quả và an toàn.

            ## Chạy cục bộ nghĩa là gì?

            Mô hình ngôn ngữ chạy trên máy do nền tảng quản lý (thông qua Ollama), nên câu hỏi và tài liệu của bạn không được gửi tới dịch vụ AI đám mây bên ngoài. Tốc độ phản hồi phụ thuộc vào phần cứng của máy chạy mô hình.

            ## Hai chế độ hỏi đáp

            - **Gợi ý**: trợ giảng chỉ đưa gợi ý và đặt câu hỏi dẫn dắt, không đưa thẳng đáp án để bạn tự suy nghĩ.
            - **Giải thích**: trợ giảng giải thích từng bước một cách chi tiết.

            ## Hỏi từ tài liệu của bạn

            Bạn có thể đưa tài liệu buổi học vào để trợ giảng trả lời dựa trên nội dung đó và **trích dẫn nguồn**. Hãy luôn đối chiếu phần trích dẫn với tài liệu gốc.

            ## Ôn tập

            Từ tài liệu, trợ giảng có thể tạo câu hỏi trắc nghiệm, thẻ ghi nhớ (flashcard) và bản tóm tắt để bạn ôn lại.

            ## Lưu ý quan trọng

            - AI có thể sai. Hãy kiểm tra lại kết quả, nhất là với bài toán và số liệu.
            - Đừng nhập thông tin cá nhân nhạy cảm không cần thiết.
            - Có chỗ nào chưa chắc, hãy hỏi gia sư của bạn.
            """,
            ["trợ giảng ai", "hướng dẫn"],
            false,
            0
        ),
    ];
}
