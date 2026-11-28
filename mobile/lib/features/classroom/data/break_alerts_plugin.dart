import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:timezone/data/latest.dart' as tzdata;
import 'package:timezone/timezone.dart' as tz;
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';

/// Chuỗi hiển thị của thông báo đồng hồ giải lao (lấy từ l10n ở tầng UI).
@immutable
class BreakAlertTexts {
  const new({
    required this.channelName,
    required this.channelDescription,
    required this.restTitle,
    required this.restBody,
    required this.studyTitle,
    required this.studyBody,
  });

  final String channelName;
  final String channelDescription;
  final String restTitle;
  final String restBody;
  final String studyTitle;
  final String studyBody;
}

/// [BreakAlerts] bằng `flutter_local_notifications`: reo ngay bằng thông báo
/// có chuông + rung, hẹn các mốc kế tiếp khi app ở nền. Báo thức chính xác
/// (Android 12+) chỉ dùng khi người dùng cho phép; không thì hẹn "không
/// chính xác" (hệ điều hành có thể trễ vài phút khi máy ngủ sâu).
class LocalNotificationBreakAlerts implements BreakAlerts {
  new(this._texts, {FlutterLocalNotificationsPlugin? plugin})
    : _plugin = plugin ?? FlutterLocalNotificationsPlugin();

  /// Đọc lúc dùng (chuỗi l10n chỉ có sau khi widget gắn vào cây).
  final BreakAlertTexts Function() _texts;

  BreakAlertTexts get texts => _texts();
  final FlutterLocalNotificationsPlugin _plugin;

  /// Dải id riêng cho đồng hồ giải lao (không đụng thông báo khác của app).
  static const int _ringId = 7100;
  static const int _firstScheduledId = 7101;
  static const int _maxScheduled = 16;
  static const String _channelId = 'classroom_break_timer';

  Future<bool>? _ready;
  bool _exact = false;

  Future<bool> _init() => _ready ??= () async {
    tzdata.initializeTimeZones();
    final ok = await _plugin.initialize(
      settings: const InitializationSettings(
        android: AndroidInitializationSettings('@mipmap/ic_launcher'),
        iOS: DarwinInitializationSettings(),
      ),
    );
    final android = _plugin
        .resolvePlatformSpecificImplementation<
          AndroidFlutterLocalNotificationsPlugin
        >();
    if (android != null) {
      await android.requestNotificationsPermission();
      _exact = await android.canScheduleExactNotifications() ?? false;
    }
    return ok ?? false;
  }();

  NotificationDetails get _details => NotificationDetails(
    android: AndroidNotificationDetails(
      _channelId,
      texts.channelName,
      channelDescription: texts.channelDescription,
      importance: Importance.max,
      priority: Priority.high,
      category: AndroidNotificationCategory.alarm,
      vibrationPattern: Int64List.fromList([0, 500, 250, 500]),
    ),
    iOS: const DarwinNotificationDetails(
      presentAlert: true,
      presentSound: true,
      presentBanner: true,
    ),
  );

  (String, String) _textFor(BreakPhase next) => next == BreakPhase.rest
      ? (texts.restTitle, texts.restBody)
      : (texts.studyTitle, texts.studyBody);

  @override
  Future<void> ringNow(BreakPhase next) async {
    if (!await _init()) return;
    final (title, body) = _textFor(next);
    await _plugin.show(
      id: _ringId,
      title: title,
      body: body,
      notificationDetails: _details,
    );
  }

  @override
  Future<void> schedule(List<BreakBoundary> boundaries) async {
    if (!await _init()) return;
    final mode = _exact
        ? AndroidScheduleMode.exactAllowWhileIdle
        : AndroidScheduleMode.inexactAllowWhileIdle;
    final now = DateTime.now();
    var i = 0;
    for (final b in boundaries) {
      if (i >= _maxScheduled) break;
      if (!b.at.isAfter(now)) continue;
      final (title, body) = _textFor(b.next);
      await _plugin.zonedSchedule(
        id: _firstScheduledId + i,
        title: title,
        body: body,
        scheduledDate: tz.TZDateTime.from(b.at.toUtc(), tz.UTC),
        notificationDetails: _details,
        androidScheduleMode: mode,
      );
      i++;
    }
  }

  @override
  Future<void> cancelAll() async {
    if (!await _init()) return;
    for (var id = _ringId; id < _firstScheduledId + _maxScheduled; id++) {
      await _plugin.cancel(id: id);
    }
  }
}

/// Rung mạnh hai nhịp khi đổi pha (cần quyền VIBRATE).
Future<void> breakHapticPulse() async {
  await HapticFeedback.heavyImpact();
  await Future<void>.delayed(const Duration(milliseconds: 180));
  await HapticFeedback.heavyImpact();
}
