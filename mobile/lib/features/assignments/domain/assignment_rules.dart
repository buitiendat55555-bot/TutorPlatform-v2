import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';

/// Quy tắc hiển thị: **chỉ để ẩn/hiện nút**; điều kiện thật (hạn, quyền,
/// trạng thái) do API kiểm, lỗi trả về vẫn được hiển thị. Bản Dart của
/// `web/src/features/assignments/rules.ts`.
const int assignmentTitleMax = 200;
const int assignmentInstructionsMax = 4000;
const int assignmentSubmissionMax = 8000;
const int assignmentFeedbackMax = 2000;
const double scoreStep = 0.5;

/// Trạng thái lọc ở danh sách (null = tất cả).
const List<AssignmentStatus?> assignmentFilters = [
  null,
  AssignmentStatus.open,
  AssignmentStatus.submitted,
  AssignmentStatus.graded,
];

String assignmentStatusWire(AssignmentStatus s) => switch (s) {
  AssignmentStatus.open => 'Open',
  AssignmentStatus.submitted => 'Submitted',
  AssignmentStatus.graded => 'Graded',
  AssignmentStatus.unknown => 'Unknown',
};

bool isPastDue(DateTime dueAt, DateTime now) => !dueAt.isAfter(now);

/// Bài chưa nộp mà đã quá hạn ⇒ nhãn "Quá hạn".
bool isOverdue(AssignmentStatus status, DateTime dueAt, DateTime now) =>
    status == AssignmentStatus.open && isPastDue(dueAt, now);

/// Học viên nộp/nộp lại được khi chưa chấm cuối và còn hạn.
bool canSubmit(Assignment a, DateTime now) =>
    a.status != AssignmentStatus.graded && !isPastDue(a.dueAt, now);

/// AI chấm sơ bộ: cần bài nộp, chưa chấm cuối.
bool canAiGrade(Assignment a) =>
    a.status == AssignmentStatus.submitted &&
    (a.submissionText?.isNotEmpty ?? false);

bool canGrade(Assignment a) => a.status == AssignmentStatus.submitted;

/// Lịch còn nhận bài tập (khớp `assignment.booking_not_active`).
bool bookingAcceptsAssignments(BookingStatus s) =>
    s == BookingStatus.pending ||
    s == BookingStatus.confirmed ||
    s == BookingStatus.completed;

/// "8,5" / "8.5" ⇒ 8.5; chuỗi không phải số ⇒ NaN.
double parseScoreInput(String raw) {
  final s = raw.trim().replaceAll(',', '.');
  if (!RegExp(r'^\d+(\.\d+)?$').hasMatch(s)) return double.nan;
  return double.parse(s);
}

bool isValidScore(double n, double max) =>
    n.isFinite &&
    n >= 0 &&
    n <= max &&
    (n / scoreStep) == (n / scoreStep).round();

/// "8,5" (dấu phẩy kiểu Việt), bỏ ",0" thừa.
String formatScore(double score) {
  final s = score == score.roundToDouble()
      ? score.toStringAsFixed(0)
      : score.toStringAsFixed(1);
  return s.replaceAll('.', ',');
}

/// Còn bao lâu tới hạn (làm tròn xuống phút).
({int d, int h, int m}) timeLeftParts(DateTime dueAt, DateTime now) {
  final diff = dueAt.difference(now);
  final total = diff.isNegative ? 0 : diff.inMinutes;
  return (d: total ~/ (60 * 24), h: (total % (60 * 24)) ~/ 60, m: total % 60);
}
