/**
 * Chuỗi hiển thị tiếng Việt. Mọi văn bản người dùng nhìn thấy đặt ở đây, không rải trong component.
 */
export const strings = {
  app: {
    name: 'TutorPlatform',
    skipToContent: 'Bỏ qua, tới nội dung chính',
    previewBadge: 'Bản xem trước',
    footer: 'TutorPlatform · Đồ án chuyên ngành',
  },
  home: {
    eyebrow: 'Nền tảng gia sư trực tuyến',
    title: 'TutorPlatform',
    tagline: 'Học cùng gia sư thật, ôn bài cùng trợ giảng AI ngay trên máy.',
    description:
      'TutorPlatform kết nối học viên với gia sư phù hợp để học trực tuyến hoặc gặp trực tiếp, kèm một trợ giảng AI chạy ngay trên máy để hỏi bài, tóm tắt buổi học và ôn tập mà không gửi dữ liệu ra ngoài.',
    primaryCta: 'Tìm gia sư',
    primaryCtaNote: 'Sắp ra mắt — chức năng tìm gia sư đang được hoàn thiện.',
    roadmap: {
      title: 'Đang được xây dựng',
      intro: 'Những phần bạn sẽ dùng được trong các bản tiếp theo:',
      items: [
        {
          title: 'Tìm và đặt lịch với gia sư',
          body: 'Lọc theo môn, cấp học, học phí và hình thức; đặt buổi lẻ hoặc định kỳ.',
        },
        {
          title: 'Thanh toán an toàn',
          body: 'Học phí được giữ lại và chỉ chuyển cho gia sư sau khi buổi học hoàn thành.',
        },
        {
          title: 'Trợ giảng AI cục bộ',
          body: 'Gợi ý từng bước thay vì đưa thẳng đáp án, trích dẫn đúng tài liệu buổi học.',
        },
      ],
      localNote: 'Chạy trên máy · không gửi dữ liệu ra ngoài',
    },
  },
} as const
