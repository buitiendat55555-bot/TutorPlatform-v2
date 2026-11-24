/** Trang pháp lý công khai: chính sách quyền riêng tư và điều khoản sử dụng. */
export interface LegalSection {
  heading: string
  paragraphs?: string[]
  items?: string[]
}

export interface LegalDocument {
  metaTitle: string
  metaDescription: string
  title: string
  updated: string
  intro: string
  sections: LegalSection[]
}

const UPDATED = 'Cập nhật lần cuối: 24/11/2026'

const privacy: LegalDocument = {
  metaTitle: 'Chính sách quyền riêng tư · Gia Sư Việt',
  metaDescription:
    'Gia Sư Việt thu thập, sử dụng và bảo vệ dữ liệu cá nhân của học viên và gia sư như thế nào.',
  title: 'Chính sách quyền riêng tư',
  updated: UPDATED,
  intro:
    'Gia Sư Việt là nền tảng kết nối học viên với gia sư trực tuyến, kèm ứng dụng di động và trợ giảng AI. Chính sách này giải thích chúng tôi thu thập dữ liệu nào, dùng để làm gì, chia sẻ với ai và bạn có những quyền gì. Khi đăng ký hoặc sử dụng dịch vụ, bạn đồng ý với chính sách này.',
  sections: [
    {
      heading: '1. Dữ liệu chúng tôi thu thập',
      items: [
        'Thông tin tài khoản: họ tên, email, mật khẩu (chỉ lưu dạng băm, không lưu bản gốc), vai trò (học viên, gia sư), ảnh đại diện nếu bạn tải lên.',
        'Đăng nhập bằng Google: chúng tôi nhận họ tên, email và ảnh đại diện từ tài khoản Google khi bạn cho phép; không nhận mật khẩu Google của bạn.',
        'Hồ sơ gia sư: môn dạy, cấp học, học phí, kinh nghiệm, giới thiệu, bằng cấp hoặc chứng chỉ bạn tải lên để quản trị viên xác minh.',
        'Dữ liệu học tập: lịch đặt, buổi học, đánh giá, bài tập và bài nộp, tin nhắn trò chuyện và tệp đính kèm trong cuộc trò chuyện.',
        'Dữ liệu thanh toán: mã giao dịch, số tiền, trạng thái và số dư ví. Chúng tôi không nhận và không lưu số thẻ; việc nhập thẻ diễn ra trên cổng thanh toán VNPay.',
        'Dữ liệu trợ giảng AI: câu hỏi, câu trả lời, tài liệu và ghi chú bạn đưa vào để hỏi đáp, cùng nội dung quiz, flashcard, tóm tắt mà bạn tạo.',
        'Dữ liệu kỹ thuật: mã thiết bị để gửi thông báo đẩy (ứng dụng di động), nhật ký truy cập phục vụ bảo mật và sửa lỗi.',
      ],
    },
    {
      heading: '2. Mục đích sử dụng',
      items: [
        'Tạo và bảo vệ tài khoản, xác thực đăng nhập, khôi phục mật khẩu.',
        'Kết nối học viên với gia sư, đặt lịch, nhắc lịch, trò chuyện và tổ chức buổi học trực tuyến.',
        'Xử lý thanh toán, giữ tiền trong ví ký quỹ cho tới khi buổi học hoàn thành, hoàn tiền và rút tiền.',
        'Vận hành trợ giảng AI: trả lời câu hỏi, gợi ý gia sư phù hợp, tạo nội dung ôn tập.',
        'Gửi email và thông báo liên quan đến tài khoản, lịch học, thanh toán.',
        'Phát hiện gian lận, lạm dụng và giải quyết khiếu nại.',
      ],
    },
    {
      heading: '3. Chia sẻ dữ liệu',
      paragraphs: [
        'Chúng tôi không bán dữ liệu cá nhân. Dữ liệu chỉ được chia sẻ trong các trường hợp sau:',
      ],
      items: [
        'Giữa học viên và gia sư có lịch học với nhau: họ tên, ảnh đại diện, hồ sơ công khai, nội dung trò chuyện và bài tập liên quan.',
        'Nhà cung cấp dịch vụ vận hành hệ thống: cơ sở dữ liệu và máy chủ lưu trữ, dịch vụ gửi email, dịch vụ thông báo đẩy của Google Firebase, cổng thanh toán VNPay, dịch vụ Google để đăng nhập.',
        'Dịch vụ AI: khi bản đám mây dùng mô hình Google Gemini, câu hỏi và đoạn tài liệu liên quan được gửi tới Google để tạo câu trả lời. Khi chạy cục bộ bằng Ollama, dữ liệu không rời khỏi máy chủ của hệ thống. Đừng đưa thông tin nhạy cảm của bạn hoặc người khác vào câu hỏi AI.',
        'Khi pháp luật yêu cầu hoặc để bảo vệ quyền lợi hợp pháp của người dùng và của nền tảng.',
      ],
    },
    {
      heading: '4. Lưu trữ và bảo mật',
      paragraphs: [
        'Dữ liệu được truyền qua kết nối mã hoá HTTPS. Mật khẩu được băm, phiên đăng nhập dùng mã truy cập ngắn hạn kèm mã làm mới xoay vòng. Tệp tải lên được lưu riêng tư và chỉ đọc được qua đường dẫn có kiểm tra quyền. Không hệ thống nào an toàn tuyệt đối; nếu phát hiện sự cố ảnh hưởng đến dữ liệu của bạn, chúng tôi sẽ thông báo theo quy định.',
        'Chúng tôi lưu dữ liệu trong thời gian tài khoản còn hoạt động và thêm một khoảng hợp lý cần thiết cho đối soát tài chính, giải quyết khiếu nại và nghĩa vụ pháp lý. Hội thoại AI không hoạt động lâu ngày được dọn tự động.',
      ],
    },
    {
      heading: '5. Quyền của bạn',
      items: [
        'Xem và cập nhật thông tin cá nhân trong trang tài khoản.',
        'Yêu cầu xoá tài khoản và dữ liệu cá nhân; một số dữ liệu giao dịch có thể phải giữ lại theo quy định về kế toán và chống gian lận.',
        'Rút lại sự đồng ý nhận thông báo đẩy bằng cách tắt quyền thông báo của ứng dụng trong cài đặt thiết bị.',
        'Khiếu nại về cách xử lý dữ liệu qua chức năng khiếu nại trong ứng dụng hoặc liên hệ quản trị viên.',
      ],
    },
    {
      heading: '6. Trẻ em',
      paragraphs: [
        'Học viên dưới 16 tuổi cần có sự đồng ý và giám sát của cha mẹ hoặc người giám hộ khi tạo tài khoản, đặt lịch và thanh toán.',
      ],
    },
    {
      heading: '7. Thay đổi chính sách',
      paragraphs: [
        'Khi có thay đổi quan trọng, chúng tôi sẽ cập nhật ngày ở đầu trang và thông báo trên nền tảng. Việc tiếp tục sử dụng sau khi thay đổi có hiệu lực nghĩa là bạn chấp nhận chính sách mới.',
      ],
    },
    {
      heading: '8. Liên hệ',
      paragraphs: [
        'Mọi câu hỏi về quyền riêng tư, vui lòng gửi qua chức năng khiếu nại trong ứng dụng hoặc liên hệ quản trị viên của Gia Sư Việt.',
      ],
    },
  ],
}

const terms: LegalDocument = {
  metaTitle: 'Điều khoản sử dụng · Gia Sư Việt',
  metaDescription:
    'Điều khoản sử dụng dịch vụ Gia Sư Việt: tài khoản, đặt lịch, thanh toán, hủy lịch, trợ giảng AI và trách nhiệm của các bên.',
  title: 'Điều khoản sử dụng',
  updated: UPDATED,
  intro:
    'Vui lòng đọc kỹ các điều khoản dưới đây trước khi sử dụng Gia Sư Việt (website và ứng dụng di động). Khi tạo tài khoản hoặc sử dụng dịch vụ, bạn xác nhận đã đọc, hiểu và đồng ý bị ràng buộc bởi các điều khoản này.',
  sections: [
    {
      heading: '1. Về dịch vụ',
      paragraphs: [
        'Gia Sư Việt là nền tảng trung gian giúp học viên tìm gia sư, đặt lịch, thanh toán và học trực tuyến. Gia sư là người dùng độc lập, không phải nhân viên của nền tảng; nền tảng không bảo đảm kết quả học tập.',
      ],
    },
    {
      heading: '2. Tài khoản',
      items: [
        'Bạn cung cấp thông tin chính xác, giữ bí mật mật khẩu và chịu trách nhiệm về hoạt động dưới tài khoản của mình.',
        'Mỗi người dùng một tài khoản cho mỗi vai trò. Không mạo danh người khác hoặc dùng tài khoản để lừa đảo.',
        'Hồ sơ gia sư cần được quản trị viên duyệt trước khi hiển thị công khai. Thông tin và giấy tờ phải là thật; nền tảng có quyền từ chối hoặc gỡ hồ sơ vi phạm.',
      ],
    },
    {
      heading: '3. Đặt lịch, thanh toán và ví ký quỹ',
      items: [
        'Học phí do gia sư niêm yết. Sau khi đặt lịch, học viên thanh toán bằng VNPay hoặc số dư ví; tiền được giữ trong ví ký quỹ và chỉ giải ngân cho gia sư sau khi buổi học hoàn thành.',
        'Nền tảng thu một khoản phí dịch vụ trên mỗi buổi học theo tỷ lệ hiển thị trong hệ thống.',
        'Mã giảm giá có điều kiện, hạn dùng và mức giảm tối đa riêng; mỗi lịch học dùng tối đa một mã.',
        'Gia sư có thể rút số dư khả dụng về tài khoản ngân hàng theo quy trình duyệt của quản trị viên.',
        'Môi trường thanh toán hiện có thể là môi trường thử nghiệm (sandbox) của VNPay; khi đó giao dịch không phát sinh tiền thật.',
      ],
    },
    {
      heading: '4. Hủy lịch và hoàn tiền',
      items: [
        'Lịch chưa được gia sư xác nhận hoặc bị gia sư từ chối được hoàn đủ số tiền đã thanh toán.',
        'Hủy sau khi đã xác nhận được hoàn tiền theo chính sách hiển thị ở màn hình hủy lịch, phụ thuộc vào thời điểm hủy so với giờ học.',
        'Tiền hoàn trả về ví của bạn trên nền tảng.',
        'Nếu có tranh chấp về chất lượng hoặc việc buổi học không diễn ra, bạn có thể mở khiếu nại; quản trị viên xem xét và quyết định hoàn tiền hoặc giải ngân.',
      ],
    },
    {
      heading: '5. Hành vi bị cấm',
      items: [
        'Trao đổi, thanh toán ngoài nền tảng để tránh phí hoặc cơ chế bảo vệ người dùng.',
        'Đăng nội dung vi phạm pháp luật, xúc phạm, quấy rối, kích động hoặc không phù hợp với lứa tuổi học sinh.',
        'Gian lận trong bài tập, đánh giá giả, lạm dụng mã giảm giá, tấn công hoặc thu thập dữ liệu trái phép từ hệ thống.',
        'Ghi hình, chia sẻ buổi học hoặc thông tin cá nhân của người khác khi chưa được đồng ý.',
      ],
    },
    {
      heading: '6. Trợ giảng AI',
      items: [
        'Trợ giảng AI hỗ trợ giải thích, gợi ý, tạo quiz, flashcard và tóm tắt. Nội dung do AI tạo có thể sai hoặc chưa đầy đủ; hãy đối chiếu với giáo trình và gia sư.',
        'Điểm chấm bài do AI đề xuất chỉ mang tính tham khảo; điểm cuối cùng do gia sư quyết định.',
        'Có giới hạn số lượt hỏi mỗi ngày và bộ lọc nội dung không phù hợp. Không dùng AI để tạo nội dung vi phạm pháp luật hoặc để gian lận thi cử.',
        'Câu hỏi và tài liệu bạn đưa vào có thể được xử lý bởi nhà cung cấp mô hình AI như mô tả trong Chính sách quyền riêng tư.',
      ],
    },
    {
      heading: '7. Nội dung của bạn',
      paragraphs: [
        'Bạn giữ quyền sở hữu đối với nội dung mình tạo (tài liệu, bài nộp, tin nhắn, đánh giá). Bạn cấp cho nền tảng quyền sử dụng nội dung đó ở mức cần thiết để vận hành dịch vụ, hiển thị cho đúng đối tượng và xử lý khiếu nại. Bạn bảo đảm có quyền hợp pháp với nội dung mình tải lên.',
      ],
    },
    {
      heading: '8. Giới hạn trách nhiệm',
      paragraphs: [
        'Dịch vụ được cung cấp trên cơ sở "hiện có". Trong phạm vi pháp luật cho phép, nền tảng không chịu trách nhiệm về thiệt hại gián tiếp, mất cơ hội hoặc kết quả học tập, cũng như về gián đoạn do dịch vụ bên thứ ba (hạ tầng, thanh toán, email, AI) hoặc sự kiện bất khả kháng. Tổng trách nhiệm của nền tảng đối với một giao dịch không vượt quá số tiền bạn đã thanh toán cho giao dịch đó.',
      ],
    },
    {
      heading: '9. Tạm khóa và chấm dứt',
      paragraphs: [
        'Nền tảng có quyền tạm khóa hoặc chấm dứt tài khoản vi phạm điều khoản. Bạn có thể ngừng sử dụng và yêu cầu xoá tài khoản bất cứ lúc nào; số dư ví còn lại sẽ được xử lý theo quy trình rút tiền.',
      ],
    },
    {
      heading: '10. Thay đổi và luật áp dụng',
      paragraphs: [
        'Chúng tôi có thể cập nhật điều khoản và sẽ thông báo trên nền tảng. Điều khoản này được điều chỉnh theo pháp luật Việt Nam; tranh chấp ưu tiên giải quyết thông qua thương lượng và chức năng khiếu nại của nền tảng.',
      ],
    },
  ],
}

export const legal = {
  privacy,
  terms,
  footerLabel: 'Pháp lý',
  privacyLink: 'Chính sách quyền riêng tư',
  termsLink: 'Điều khoản sử dụng',
  lastUpdatedLabel: 'Cập nhật lần cuối',
}
