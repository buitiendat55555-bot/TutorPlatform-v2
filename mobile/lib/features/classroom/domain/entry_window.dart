import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';

/// Giai đoạn của cửa sổ vào lớp (sảnh chờ).
enum EntryPhase {
  /// Chưa tới `canJoinFrom`: đếm ngược.
  waiting,

  /// Được vào lớp.
  open,

  /// Quá `canJoinUntil`.
  ended,
}

/// Phân loại theo giờ hiện tại. `canJoinNow` do server quyết định; đồng hồ
/// máy chỉ dùng để đếm ngược và biết lúc nào cần hỏi lại server.
EntryPhase entryPhase(ClassroomSessionInfo info, DateTime now) {
  if (now.isAfter(info.canJoinUntil)) return EntryPhase.ended;
  if (info.canJoinNow) return EntryPhase.open;
  if (now.isBefore(info.canJoinFrom)) return EntryPhase.waiting;
  // Đồng hồ máy cho là đã tới giờ nhưng server chưa xác nhận: coi như đã mở
  // (server vẫn kiểm lại khi JoinSession).
  return EntryPhase.open;
}

/// `12:30`, `1:05:09`: đếm ngược tới giờ mở lớp.
String formatCountdown(Duration d) {
  final total = d.isNegative ? 0 : (d.inMilliseconds / 1000).ceil();
  final h = total ~/ 3600;
  final m = (total % 3600) ~/ 60;
  final s = total % 60;
  String two(int n) => n.toString().padLeft(2, '0');
  return h > 0 ? '$h:${two(m)}:${two(s)}' : '$m:${two(s)}';
}
