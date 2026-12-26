import 'package:tutorplatform/core/network/api_exception.dart';

/// Thông điệp lỗi tiếng Việt cho người dùng cuối.
///
/// `errorCodeMessages`: mã lỗi backend (extension `code` của ProblemDetails) →
/// câu hiển thị; lấy từ web (`web/src/lib/i18n/vi/errors.ts`) để hai nền tảng
/// nói cùng một giọng. Thiếu mã thì dùng `detail` của server (đã là tiếng
/// Việt, không chứa stack), sau cùng là câu chung theo mã HTTP.
abstract final class ErrorMessages {
  static const generic = 'Đã có lỗi xảy ra. Bạn thử lại sau ít phút.';
  static const network =
      'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.';
  static const server = 'Máy chủ đang gặp sự cố. Bạn thử lại sau ít phút.';
  static const unauthorized =
      'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
  static const forbidden = 'Bạn không có quyền thực hiện thao tác này.';
  static const notFound = 'Không tìm thấy dữ liệu yêu cầu.';
  static const tooManyRequests =
      'Thao tác quá nhanh. Bạn chờ một lát rồi thử lại.';
  static const realtimeNotConnected =
      'Đang mất kết nối. Tin sẽ được gửi qua đường dự phòng, bạn thử lại nhé.';
  static const realtimeInterrupted =
      'Kết nối bị gián đoạn khi đang gửi. Bạn thử lại nhé.';
  static const validation =
      'Thông tin chưa hợp lệ. Kiểm tra lại các trường được đánh dấu.';
}

/// Câu tiếng Việt cho một lỗi bất kỳ.
String errorMessage(Object error) {
  final e = AppException.from(error);
  if (e.isNetworkError) return ErrorMessages.network;
  final byCode = errorCodeMessages[e.code];
  if (byCode != null) return byCode;
  if (e.status >= 500) return ErrorMessages.server;
  if (e.status == 429) return ErrorMessages.tooManyRequests;
  if (e.detail != null) return e.detail!;
  return switch (e.status) {
    400 => ErrorMessages.validation,
    401 => ErrorMessages.unauthorized,
    403 => ErrorMessages.forbidden,
    404 => ErrorMessages.notFound,
    _ => ErrorMessages.generic,
  };
}

const Map<String, String> errorCodeMessages = {
  'coupon.not_found': 'Mã giảm giá không tồn tại hoặc chưa dùng được.',
  'coupon.expired': 'Mã giảm giá đã hết hạn.',
  'coupon.min_order_not_met': 'Đơn chưa đạt giá trị tối thiểu để dùng mã này.',
  'coupon.exhausted': 'Mã giảm giá đã hết lượt sử dụng.',
  'coupon.user_limit_reached': 'Bạn đã dùng hết số lần cho mã này.',
  'coupon.no_discount': 'Mã này không giảm được cho đơn hiện tại.',
  'auth.invalid_credentials': 'Email hoặc mật khẩu không đúng.',
  'auth.email_not_confirmed': 'Email của bạn chưa được xác nhận.',
  'auth.email_taken': 'Email này đã được dùng để đăng ký.',
  'auth.locked_out':
      'Tài khoản tạm bị khoá do đăng nhập sai nhiều lần. Thử lại sau 15 phút.',
  'auth.invalid_token': 'Liên kết đã hết hạn hoặc không hợp lệ.',
  'auth.invalid_refresh_token':
      'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.',
  'auth.unauthenticated': 'Bạn cần đăng nhập để tiếp tục.',
  'auth.google_disabled': 'Đăng nhập bằng Google chưa được bật.',
  'auth.invalid_google_token': 'Không xác minh được tài khoản Google.',
  'auth.external_login_conflict':
      'Tài khoản Google này đã liên kết với người dùng khác.',
  'admin.cannot_lock_self': 'Bạn không thể tự khoá tài khoản của mình.',
  'admin.cannot_lock_admin': 'Không thể khoá tài khoản quản trị.',
  'admin.user_not_found': 'Không tìm thấy người dùng.',
  'booking.slot_taken':
      'Khung giờ này vừa có người đặt. Bạn chọn khung khác nhé.',
  'booking.student_conflict': 'Bạn đã có lịch học khác trùng khung giờ này.',
  'booking.too_many_pending':
      'Bạn đang có quá nhiều lịch chờ. Hoàn tất hoặc huỷ bớt rồi đặt tiếp.',
  'booking.cancellation_window_passed': 'Đã quá thời hạn huỷ theo chính sách.',
  'booking.cancel_reason_required': 'Vui lòng nhập lý do huỷ.',
  'booking.concurrency_conflict':
      'Lịch vừa được cập nhật ở nơi khác. Tải lại rồi thử lần nữa.',
  'booking.expired': 'Thời gian giữ chỗ đã hết.',
  'booking.not_expired': 'Lịch này chưa hết hạn.',
  'booking.invalid_duration': 'Thời lượng buổi học không hợp lệ.',
  'booking.invalid_start': 'Thời điểm bắt đầu không hợp lệ.',
  'booking.invalid_weeks': 'Số tuần lặp lại không hợp lệ.',
  'booking.invalid_status':
      'Lịch đang ở trạng thái không cho phép thao tác này.',
  'booking.invalid_party': 'Bạn không thuộc lịch học này.',
  'booking.invalid_reason': 'Lý do không hợp lệ.',
  'booking.invalid_student': 'Học viên không hợp lệ.',
  'booking.invalid_meeting_url': 'Đường dẫn phòng học không hợp lệ.',
  'booking.mode_not_supported': 'Gia sư không nhận hình thức học này.',
  'booking.no_upcoming_sessions': 'Không còn buổi học nào sắp tới.',
  'booking.not_found': 'Không tìm thấy lịch học.',
  'booking.outside_availability': 'Khung giờ nằm ngoài lịch rảnh của gia sư.',
  'booking.self_booking': 'Bạn không thể tự đặt lịch với chính mình.',
  'booking.session_not_ended': 'Buổi học chưa kết thúc.',
  'booking.session_not_found': 'Không tìm thấy buổi học.',
  'booking.session_not_scheduled':
      'Buổi học không còn ở trạng thái đã lên lịch.',
  'booking.subject_not_offered': 'Gia sư không dạy môn/cấp học này.',
  'booking.tutor_not_available': 'Gia sư hiện không nhận lịch.',
  'booking.tutor_not_found': 'Không tìm thấy gia sư.',
  'booking.tutor_role_required': 'Chỉ gia sư mới thực hiện được thao tác này.',
  'booking.auto_complete_not_due': 'Chưa tới thời điểm tự hoàn thành buổi học.',
  'payment.booking_expired': 'Thời gian giữ chỗ đã hết, không thể thanh toán.',
  'payment.booking_not_payable': 'Lịch này không ở trạng thái chờ thanh toán.',
  'payment.already_processed': 'Giao dịch đã được xử lý.',
  'payment.concurrency_conflict':
      'Giao dịch đang được xử lý. Thử lại sau giây lát.',
  'payment.invalid_amount': 'Số tiền không hợp lệ.',
  'payment.invalid_booking': 'Lịch học không hợp lệ.',
  'payment.invalid_provider': 'Cổng thanh toán không hợp lệ.',
  'payment.invalid_user': 'Người dùng không hợp lệ.',
  'payment.not_found': 'Không tìm thấy giao dịch.',
  'wallet.insufficient_funds': 'Số dư ví không đủ.',
  'wallet.concurrency_conflict': 'Ví vừa thay đổi. Tải lại rồi thử lần nữa.',
  'withdrawal.already_pending': 'Bạn đang có một yêu cầu rút tiền chờ duyệt.',
  'withdrawal.invalid_amount': 'Số tiền rút không hợp lệ.',
  'withdrawal.invalid_bank': 'Tên ngân hàng không hợp lệ.',
  'withdrawal.invalid_bank_account': 'Số tài khoản không hợp lệ.',
  'withdrawal.invalid_account_holder': 'Tên chủ tài khoản không hợp lệ.',
  'withdrawal.invalid_reference': 'Mã tham chiếu không hợp lệ.',
  'withdrawal.invalid_status':
      'Yêu cầu rút tiền không ở trạng thái cho phép thao tác này.',
  'withdrawal.invalid_user': 'Người dùng không hợp lệ.',
  'withdrawal.not_found': 'Không tìm thấy yêu cầu rút tiền.',
  'withdrawal.reason_required': 'Vui lòng nhập lý do.',
  'withdrawal.concurrency_conflict':
      'Yêu cầu vừa được cập nhật. Tải lại rồi thử lần nữa.',
  'withdrawal.simulated_funds':
      'Cổng thanh toán đang ở chế độ giả lập: tiền chỉ là số liệu thử, '
      'không chuyển khoản thật.',
  'dispute.already_exists': 'Buổi học này đã có khiếu nại.',
  'dispute.already_resolved': 'Khiếu nại đã được giải quyết.',
  'dispute.invalid_action': 'Cách giải quyết không hợp lệ.',
  'dispute.invalid_resolution': 'Cách giải quyết không hợp lệ.',
  'dispute.not_found': 'Không tìm thấy khiếu nại.',
  'dispute.not_owner': 'Bạn không thuộc khiếu nại này.',
  'dispute.note_required': 'Vui lòng nhập ghi chú.',
  'dispute.reason_required': 'Vui lòng nhập lý do khiếu nại.',
  'dispute.window_closed': 'Đã quá 24 giờ sau buổi học, không thể khiếu nại.',
  'review.already_exists': 'Bạn đã đánh giá lịch học này.',
  'review.invalid_comment': 'Nhận xét không hợp lệ.',
  'review.invalid_rating': 'Số sao phải từ 1 đến 5.',
  'review.not_allowed': 'Chỉ đánh giá được sau khi buổi học hoàn thành.',
  'review.not_owner': 'Bạn không thuộc lịch học này.',
  'tutor.not_found': 'Không tìm thấy gia sư.',
  'tutor.profile_not_found': 'Bạn chưa có hồ sơ gia sư.',
  'tutor.profile_conflict':
      'Hồ sơ vừa được cập nhật ở nơi khác. Tải lại rồi thử lần nữa.',
  'tutor.concurrency_conflict':
      'Hồ sơ vừa được cập nhật ở nơi khác. Tải lại rồi thử lần nữa.',
  'tutor.area_required': 'Vui lòng nhập khu vực khi nhận dạy tại nhà.',
  'tutor.invalid_area': 'Khu vực không hợp lệ.',
  'tutor.invalid_bio': 'Phần giới thiệu không hợp lệ.',
  'tutor.invalid_experience': 'Số năm kinh nghiệm không hợp lệ.',
  'tutor.invalid_hourly_rate': 'Học phí mỗi giờ không hợp lệ.',
  'tutor.invalid_intro_video': 'Đường dẫn video chỉ nhận YouTube hoặc Vimeo.',
  'tutor.invalid_teaching_mode': 'Hình thức dạy không hợp lệ.',
  'tutor.invalid_subject': 'Môn học không hợp lệ.',
  'tutor.invalid_grade_level': 'Cấp học không hợp lệ.',
  'tutor.duplicate_subject': 'Môn và cấp học này đã có trong hồ sơ.',
  'tutor.too_many_subjects': 'Hồ sơ đã đạt số môn tối đa.',
  'tutor.invalid_availability_slot': 'Khung giờ rảnh không hợp lệ.',
  'tutor.overlapping_availability': 'Các khung giờ rảnh bị chồng lên nhau.',
  'tutor.too_many_availability_slots': 'Quá nhiều khung giờ rảnh.',
  'tutor.invalid_certificate_file':
      'Tệp bằng cấp chỉ nhận PDF, JPEG, PNG tối đa 5 MB.',
  'tutor.invalid_certificate_title': 'Tên bằng cấp không hợp lệ.',
  'tutor.certificate_not_found': 'Không tìm thấy bằng cấp.',
  'tutor.too_many_certificates': 'Đã đạt tối đa 10 tệp bằng cấp.',
  'tutor.invalid_status':
      'Hồ sơ đang ở trạng thái không cho phép thao tác này.',
  'tutor.rejection_reason_required': 'Vui lòng nhập lý do từ chối.',
  'tutor.invalid_rating': 'Điểm đánh giá không hợp lệ.',
  'tutor.invalid_user': 'Người dùng không hợp lệ.',
  'chat.rate_limited': 'Bạn gửi quá nhanh. Chờ một chút rồi gửi tiếp.',
  'avatar.file_required': 'Bạn chưa chọn ảnh.',
  'avatar.file_too_large': 'Ảnh vượt quá 2 MB. Hãy chọn ảnh nhỏ hơn.',
  'avatar.invalid_type': 'Chỉ nhận ảnh PNG, JPEG hoặc WebP.',
  'avatar.not_found': 'Bạn chưa có ảnh đại diện.',
  'chat.attachment_too_large': 'Tệp đính kèm vượt quá 10 MB.',
  'chat.file_too_large': 'Tệp đính kèm vượt quá 10 MB.',
  'chat.attachment_quota_exceeded':
      'Bạn đã vượt hạn mức tải tệp (50 MB tệp chưa gửi hoặc 200 MB trong 24 '
      'giờ). Gửi hoặc chờ tệp cũ được dọn rồi thử lại.',
  'chat.file_invalid_type': 'Loại tệp này không được hỗ trợ.',
  'chat.file_empty': 'Tệp rỗng.',
  'chat.file_missing': 'Chưa chọn tệp.',
  'chat.file_required': 'Chưa chọn tệp.',
  'chat.attachment_not_found': 'Không tìm thấy tệp đính kèm.',
  'chat.invalid_attachment': 'Tệp đính kèm không hợp lệ.',
  'chat.invalid_content': 'Nội dung tin nhắn không hợp lệ.',
  'chat.invalid_cursor': 'Không tải thêm được tin nhắn.',
  'chat.invalid_message_type': 'Loại tin nhắn không hợp lệ.',
  'chat.invalid_participants': 'Người tham gia không hợp lệ.',
  'chat.invalid_target': 'Không thể nhắn tin cho người này.',
  'chat.conversation_not_found': 'Không tìm thấy cuộc trò chuyện.',
  'chat.message_not_found': 'Không tìm thấy tin nhắn.',
  'chat.not_participant': 'Bạn không thuộc cuộc trò chuyện này.',
  'chat.student_not_found': 'Không tìm thấy học viên.',
  'chat.tutor_not_found': 'Không tìm thấy gia sư.',
  'chat.conflict': 'Tin nhắn đã được gửi.',
  'notification.not_found': 'Không tìm thấy thông báo.',
  'notification.already_read': 'Thông báo đã được đọc.',
  'assignment.not_found': 'Không tìm thấy bài tập.',
  'assignment.past_due': 'Đã quá hạn nộp bài.',
  'assignment.already_graded': 'Bài đã được gia sư chấm điểm cuối.',
  'assignment.not_submitted': 'Học viên chưa nộp bài.',
  'assignment.booking_not_active':
      'Lịch học đã huỷ, bị từ chối hoặc chưa thanh toán nên không giao bài '
      'được.',
  'assignment.too_many_open':
      'Lịch học này đã có nhiều bài chưa chấm xong. Chấm bớt rồi giao thêm.',
  'assignment.concurrency_conflict':
      'Bài tập vừa được cập nhật ở nơi khác. Tải lại rồi thử lần nữa.',
  'classroom.session_unavailable': 'Buổi học đã kết thúc hoặc không còn mở.',
  'classroom.session_not_found': 'Không tìm thấy buổi học.',
  'classroom.outside_window': 'Chưa tới giờ vào lớp hoặc buổi học đã qua.',
  'classroom.guest_tutor_only': 'Chỉ gia sư của buổi học mới mời được khách.',
  'classroom.qna_question_invalid':
      'Câu hỏi cần 3–200 ký tự và không chứa từ ngữ không phù hợp.',
  'classroom.qna_too_fast': 'Đợi vài giây rồi gửi câu hỏi tiếp nhé.',
  'classroom.qna_full': 'Buổi học đã đủ 100 câu hỏi.',
  'classroom.qna_question_not_found': 'Không tìm thấy câu hỏi.',
  'classroom.qna_tutor_only':
      'Chỉ gia sư của buổi được đánh dấu hoặc ẩn câu hỏi.',
  'classroom.qna_students_only': 'Gia sư không gửi câu hỏi vào hỏi đáp.',
  'classroom.poll_invalid':
      'Bình chọn cần câu hỏi 3–120 ký tự và 2–4 lựa chọn khác nhau.',
  'classroom.poll_not_found': 'Bình chọn không còn. Kéo xuống để tải lại.',
  'classroom.poll_closed': 'Bình chọn đã đóng.',
  'classroom.poll_tutor_only': 'Chỉ gia sư được mở hoặc đóng bình chọn.',
  'classroom.poll_students_only': 'Gia sư không tham gia bình chọn.',
  'classroom.attendance_tutor_only': 'Chỉ gia sư mới bật được nhắc treo máy.',
  'classroom.attendance_students_only':
      'Nhắc treo máy chỉ áp dụng cho học viên.',
  'classroom.already_in_session':
      'Bạn đang ở trong lớp trên một thiết bị khác.',
  'classroom.too_many_connections':
      'Bạn đang mở quá nhiều kết nối. Đóng bớt tab rồi thử lại.',
  'classroom.rate_limited':
      'Thao tác quá nhanh trong phòng học. Chờ một chút nhé.',
  'classroom.tutor_only': 'Chỉ gia sư mới đặt được đồng hồ giải lao.',
  'classroom.reaction_not_allowed': 'Bạn không gửi được cảm xúc này.',
  'classroom.board_full': 'Bảng trắng đã đầy. Xoá bớt nét rồi vẽ tiếp.',
  'classroom.not_joined': 'Bạn chưa vào lớp.',
  'classroom.live_quiz_tutor_only':
      'Chỉ gia sư mới bắt đầu hoặc dừng kiểm tra nhanh.',
  'classroom.live_quiz_students_only': 'Gia sư không trả lời kiểm tra nhanh.',
  'classroom.live_quiz_active':
      'Lớp đang có một bài kiểm tra nhanh, chờ bài này kết thúc nhé.',
  'classroom.live_quiz_no_source':
      'Chưa có lời giảng 10 phút gần đây hay tài liệu buổi học để soạn '
      'câu hỏi. Hãy bật ghi lời giảng hoặc tải tài liệu lên.',
  'classroom.live_quiz_not_found':
      'Không có bài kiểm tra nhanh nào đang diễn ra.',
  'classroom.live_quiz_not_open': 'Câu này đã hết giờ.',
  'classroom.live_quiz_already_answered': 'Bạn đã trả lời câu này rồi.',
  'classroom.live_quiz_invalid_choice': 'Lựa chọn không hợp lệ.',
  'classroom.duplicate_stroke': 'Nét vẽ đã tồn tại.',
  'classroom.stroke_not_found': 'Không tìm thấy nét vẽ.',
  'classroom.invalid_snapshot': 'Ảnh bảng trắng không hợp lệ.',
  'classroom.snapshot_too_large': 'Ảnh bảng trắng quá lớn.',
  'ai.content_blocked':
      'Nội dung này không phù hợp để hỏi trợ giảng. Bạn thử diễn đạt khác nhé.',
  'ai.conversation_not_found': 'Không tìm thấy cuộc trò chuyện với trợ giảng.',
  'ai.conversation_limit':
      'Bạn đã có quá nhiều cuộc trò chuyện. Xoá bớt cuộc cũ rồi tạo mới.',
  'ai.conversation_full':
      'Cuộc trò chuyện này đã đầy. Hãy bắt đầu một cuộc mới.',
  'ai.generation_in_progress':
      'Trợ giảng đang trả lời bạn ở một lượt khác. Chờ xong rồi hỏi tiếp nhé.',
  'ai.rate_limited': 'Bạn hỏi hơi nhanh. Chờ một lát rồi thử lại.',
  'ai.quota_exceeded': 'Bạn đã dùng hết lượt hôm nay. Lượt mới có lúc 00:00.',
  'ai.disabled': 'Trợ giảng đang bị tắt.',
  'ai.unavailable':
      'Trợ giảng đang tạm nghỉ vì máy chạy mô hình chưa bật. Thử lại sau.',
  'ai.busy': 'Trợ giảng đang bận trả lời người khác. Thử lại sau giây lát.',
  'ai.timeout': 'Trợ giảng phản hồi quá lâu. Bạn thử lại nhé.',
  'ai.internal': 'Trợ giảng gặp sự cố. Bạn thử lại sau.',
  'ai.invalid_output': 'Trợ giảng tạo nội dung chưa đạt. Bạn thử lại nhé.',
  'ai.document_not_found': 'Không tìm thấy tài liệu.',
  'ai.document_invalid_type': 'Chỉ nhận tệp PDF, DOCX, Markdown hoặc văn bản.',
  'ai.document_too_large': 'Tệp vượt quá 10 MB.',
  'ai.document_empty': 'Tệp rỗng.',
  'ai.document_file_required': 'Chưa chọn tệp.',
  'ai.document_quota_exceeded':
      'Bạn đã dùng hết dung lượng tài liệu (100 MB). Xoá bớt tài liệu cũ.',
  'ai.document_no_text':
      'Không đọc được chữ trong tài liệu (có thể là ảnh quét).',
  'ai.document_unreadable': 'Không đọc được tệp này.',
  'ai.document_too_many_pages': 'Tài liệu có quá nhiều trang.',
  'ai.document_too_long': 'Tài liệu quá dài.',
  'ai.document_file_missing': 'Tệp tài liệu không còn trên máy chủ.',
  'ai.document_processing_failed': 'Xử lý tài liệu thất bại. Thử tải lại.',
  'ai.study_item_not_found': 'Không tìm thấy nội dung ôn tập.',
  'ai.study_no_source':
      'Chưa có nguồn để tạo nội dung. Chọn tài liệu hoặc nhập chủ đề.',
  'ai.study_share_not_allowed': 'Bạn không thể chia sẻ nội dung này.',
  'ai.study_not_a_quiz': 'Nội dung này không phải bài trắc nghiệm.',
  'ai.review_not_ended':
      'Buổi học chưa kết thúc. Hết giờ học rồi mới tạo bài ôn được.',
  'classroom.lecture_empty':
      'Chưa có lời giảng nào trong 3 phút gần đây: gia sư chưa bật "Ghi lời '
      'giảng" hoặc micro chưa thu được tiếng. Bạn vẫn có thể gõ câu hỏi.',
  // Đợt 10 (#17 Đợt 9): hàng đợi bài ôn nằm trong bộ nhớ máy chủ.
  'ai.review_job_not_found':
      'Máy chủ vừa khởi động lại nên việc soạn bài ôn bị dừng giữa chừng. '
      'Bấm "Tạo bài ôn" để soạn lại.',
  'ai.review_no_lecture':
      'Buổi này chưa có lời giảng được ghi lại nên trợ giảng chưa có gì '
      'để soạn bài ôn.',
  'ai.quiz_answers_invalid': 'Câu trả lời chưa hợp lệ.',
  'ai.audio_invalid_format': 'Bản ghi âm không đúng định dạng.',
  'ai.audio_too_long': 'Bản ghi âm dài quá 60 giây.',
  'focus.not_found': 'Không tìm thấy phiên tập trung.',
  'focus.not_running': 'Phiên tập trung đã kết thúc.',
  'focus.too_early': 'Chưa đủ 25 phút tập trung.',
  'focus.expired': 'Phiên đã quá hạn xác nhận nên cây đã héo.',
  'focus.already_running': 'Bạn đang có một phiên tập trung khác.',
  'ai.image_invalid':
      'Ảnh không hợp lệ. Hãy chụp lại (JPG, PNG hoặc WebP, tối đa 6 MB).',
  'ai.vision_unavailable':
      'Máy chủ chưa đọc được ảnh. Bạn gõ đề bài để nhận gợi ý nhé.',
  'ai.homework_no_problem':
      'Không thấy đề bài trong ảnh. Hãy chụp rõ hơn, đủ sáng, hoặc gõ đề bài.',
  'ai.homework_problem_invalid': 'Đề bài cần từ 8 đến 2000 ký tự.',
  'ai.speech_unavailable':
      'Chức năng chuyển giọng nói thành chữ chưa sẵn sàng. Bạn gõ câu hỏi nhé.',
  'quiz_battle.match_not_found': 'Không tìm thấy phòng với mã này.',
  'quiz_battle.match_full': 'Phòng này đã đủ hai người.',
  'quiz_battle.match_unavailable':
      'Phòng không còn nhận người chơi (đã bắt đầu hoặc hết hạn).',
  'quiz_battle.cannot_join_own': 'Bạn không thể vào phòng do chính mình tạo.',
  'quiz_battle.too_many_open_matches':
      'Bạn đang có quá nhiều phòng mở. Hoàn tất hoặc rời bớt rồi tạo tiếp.',
  'quiz_battle.not_enough_questions':
      'Môn này chưa đủ câu hỏi để đấu. Chọn môn khác nhé.',
  'quiz_battle.invalid_subject': 'Môn học không hợp lệ.',
  'quiz_battle.already_in_match': 'Bạn đang ở trong một trận khác.',
  'quiz_battle.already_started': 'Trận đã bắt đầu.',
  'quiz_battle.already_answered': 'Bạn đã chọn đáp án cho câu này rồi.',
  'quiz_battle.question_closed': 'Câu hỏi đã hết giờ.',
  'quiz_battle.not_joined': 'Bạn chưa vào phòng này.',
  'quiz_battle.not_in_progress': 'Trận chưa diễn ra hoặc đã kết thúc.',
  'quiz_battle.rate_limited': 'Thao tác quá nhanh. Bạn chờ một lát nhé.',
  'quiz_battle.invalid_match': 'Trận đấu không hợp lệ.',
  'quiz_battle.invalid_state': 'Trận đang ở trạng thái không cho thao tác này.',
};
