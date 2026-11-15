import 'package:intl/intl.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Giờ Việt Nam (UTC+7, không có DST) nên cộng cố định, không cần gói
/// timezone. DTO giữ UTC; chỉ đổi khi hiển thị (quy tắc 8).
const Duration vnOffset = Duration(hours: 7);

/// Đổi một mốc thời gian sang giờ VN. Kết quả là `DateTime` (đánh dấu UTC) mà
/// các trường năm/tháng/ngày/giờ là giờ treo tường ở VN; chỉ dùng để hiển thị.
DateTime toVn(DateTime time) => time.toUtc().add(vnOffset);

/// Ngược lại: giờ treo tường VN (các trường của [vnLocal]) ⇒ mốc UTC.
/// Dùng cho lưới chọn giờ: 19:00 VN ⇒ 12:00Z.
DateTime fromVn(DateTime vnLocal) => DateTime.utc(
  vnLocal.year,
  vnLocal.month,
  vnLocal.day,
  vnLocal.hour,
  vnLocal.minute,
  vnLocal.second,
).subtract(vnOffset);

String formatDate(DateTime time) =>
    DateFormat('dd/MM/yyyy', 'vi').format(toVn(time));

String formatTime(DateTime time) =>
    DateFormat('HH:mm', 'vi').format(toVn(time));

String formatDateTime(DateTime time) =>
    DateFormat('HH:mm, dd/MM/yyyy', 'vi').format(toVn(time));

/// "Hôm nay", "Hôm qua", hoặc ngày đầy đủ; kèm giờ khi cùng ngày.
String formatRelative(DateTime time, AppStrings strings, {DateTime? now}) {
  final target = toVn(time);
  final today = toVn(now ?? DateTime.now());
  final dayDiff = DateTime.utc(
    today.year,
    today.month,
    today.day,
  ).difference(DateTime.utc(target.year, target.month, target.day)).inDays;
  final hm = DateFormat('HH:mm', 'vi').format(target);
  if (dayDiff == 0) return strings.relativeToday(hm);
  if (dayDiff == 1) return strings.relativeYesterday(hm);
  if (dayDiff == -1) return strings.relativeTomorrow(hm);
  return formatDate(time);
}

/// Số ngày (theo lịch VN) từ [time] tới [now]: 0 = hôm nay, 1 = hôm qua.
int vnDaysAgo(DateTime time, DateTime now) {
  final a = toVn(now);
  final b = toVn(time);
  return DateTime.utc(
    a.year,
    a.month,
    a.day,
  ).difference(DateTime.utc(b.year, b.month, b.day)).inDays;
}

/// Thời gian tương đối cho thông báo: "Vừa xong", "5 phút trước",
/// "3 giờ trước" (trong hôm nay), "Hôm qua, 18:00", còn lại là ngày.
/// Mốc ở tương lai (lệch đồng hồ) coi như vừa xong.
String formatAgo(DateTime time, AppStrings strings, {DateTime? now}) {
  final current = now ?? DateTime.now();
  final diff = current.difference(time);
  final days = vnDaysAgo(time, current);
  if (days <= 0) {
    if (diff.inMinutes < 1) return strings.agoJustNow;
    if (diff.inMinutes < 60) return strings.agoMinutes('${diff.inMinutes}');
    return strings.agoHours('${diff.inHours}');
  }
  return formatRelative(time, strings, now: current);
}

/// "Trống hôm nay 19:00", "Trống ngày mai 08:30" hoặc "Trống 18/11 19:00"
/// theo giờ VN, từ `nextAvailableAt` của API (mốc đã qua coi như hôm nay).
String formatNextAvailable(
  DateTime at,
  AppStrings strings, {
  required DateTime now,
}) {
  final time = formatTime(at);
  final days = vnDaysAgo(at, now);
  if (days >= 0) return strings.tutorAvailableToday(time);
  if (days == -1) return strings.tutorAvailableTomorrow(time);
  return strings.tutorAvailableOn(
    DateFormat('dd/MM', 'vi').format(toVn(at)),
    time,
  );
}

/// Tiêu đề nhóm theo ngày: "Hôm nay", "Hôm qua" hoặc ngày đầy đủ.
String formatDayHeading(DateTime time, AppStrings strings, {DateTime? now}) {
  final days = vnDaysAgo(time, now ?? DateTime.now());
  if (days <= 0) return strings.chatToday;
  if (days == 1) return strings.chatYesterday;
  return formatDate(time);
}
