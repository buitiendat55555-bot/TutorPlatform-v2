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
