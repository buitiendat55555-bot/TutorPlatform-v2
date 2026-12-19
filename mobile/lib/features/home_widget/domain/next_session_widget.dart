import 'package:intl/intl.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Nội dung widget màn hình chính "Buổi học tới" (Đợt 4 B5).
class NextSessionCard {
  const new({
    required this.heading,
    required this.title,
    required this.detail,
    this.endsAt,
    this.route,
  });

  final String heading;
  final String title;
  final String detail;

  /// Hết buổi thì widget (native) tự đổi sang "Mở ứng dụng để cập nhật".
  final DateTime? endsAt;

  /// Màn mở ra khi chạm widget.
  final String? route;
}

/// Cầu nối tới widget native; test thay bằng bản giả.
abstract class HomeWidgetGateway {
  Future<void> show(NextSessionCard card);

  /// Uri chạm widget lúc app đang tắt (null nếu mở bình thường).
  Future<Uri?> initialLaunch();

  /// Các lần chạm widget khi app đang chạy.
  Stream<Uri?> get clicks;
}

/// Buổi kế tiếp chưa kết thúc, sớm nhất. Buổi đang diễn ra vẫn tính.
BookingSummary? pickNextSession(List<BookingSummary> items, DateTime now) {
  BookingSummary? best;
  for (final b in items) {
    final start = b.nextSessionStartsAt;
    if (start == null) continue;
    final end = b.nextSessionEndsAt ?? start.add(const Duration(hours: 1));
    if (!end.isAfter(now)) continue;
    if (best == null || start.isBefore(best.nextSessionStartsAt!)) best = b;
  }
  return best;
}

/// Dòng thời gian: "Đang diễn ra · đến 20:30", "Hôm nay · 19:00",
/// "Ngày mai · 19:00", "Thứ Bảy 07/12 · 19:00" (giờ Việt Nam).
String sessionWhen(BookingSummary b, AppStrings s, DateTime now) {
  final start = b.nextSessionStartsAt!;
  final end = b.nextSessionEndsAt ?? start.add(const Duration(hours: 1));
  if (!start.isAfter(now)) return s.widgetLiveUntil(formatTime(end));
  final days = -vnDaysAgo(start, now);
  final time = formatTime(start);
  return switch (days) {
    <= 0 => s.widgetToday(time),
    1 => s.widgetTomorrow(time),
    _ => s.widgetOnDay(
      DateFormat('EEEE dd/MM', 'vi').format(toVn(start)),
      time,
    ),
  };
}

NextSessionCard nextSessionCard(
  BookingSummary? next,
  AppStrings s,
  DateTime now, {
  required String route,
}) {
  if (next == null) {
    return NextSessionCard(
      heading: s.widgetHeading,
      title: s.widgetNoneTitle,
      detail: s.widgetNoneDetail,
      route: route,
    );
  }
  final start = next.nextSessionStartsAt!;
  return NextSessionCard(
    heading: s.widgetHeading,
    title: s.widgetTitle(next.subjectName, next.counterpartName),
    detail: sessionWhen(next, s, now),
    endsAt: next.nextSessionEndsAt ?? start.add(const Duration(hours: 1)),
    route: route,
  );
}

NextSessionCard signedOutCard(AppStrings s) => NextSessionCard(
  heading: s.widgetHeading,
  title: s.widgetSignedOutTitle,
  detail: s.widgetSignedOutDetail,
);

/// Route mà một lần bấm widget được phép mở (Đợt 9): MainActivity nhận intent
/// từ app khác, nên chỉ nhận đúng các route widget tự ghi — không mở route bất
/// kỳ do intent ngoài truyền vào.
const Set<String> widgetRoutes = {
  AppRoutes.studentSchedule,
  AppRoutes.tutorSchedule,
};

/// Route trong liên kết bấm widget, hoặc `null` nếu không thuộc [widgetRoutes].
String? widgetRouteOf(Uri? uri) {
  final route = uri?.queryParameters['route'];
  return widgetRoutes.contains(route) ? route : null;
}
