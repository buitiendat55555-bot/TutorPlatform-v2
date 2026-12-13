import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:timezone/data/latest.dart' as tzdata;
import 'package:timezone/timezone.dart' as tz;
import 'package:tutorplatform/core/device/native_alarm.dart';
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
  new(
    this._texts, {
    FlutterLocalNotificationsPlugin? plugin,
    this._native = const NativeAlarm(),
  }) : _plugin = plugin ?? FlutterLocalNotificationsPlugin();

  final NativeAlarm _native;

  /// Đọc lúc dùng (chuỗi l10n chỉ có sau khi widget gắn vào cây).
  final BreakAlertTexts Function() _texts;

  BreakAlertTexts get texts => _texts();
  final FlutterLocalNotificationsPlugin _plugin;

  /// Dải id riêng cho đồng hồ giải lao (không đụng thông báo khác của app).
  static const int _ringId = 7100;
  static const int _firstScheduledId = 7101;
  static const int _maxScheduled = 16;
  // Đợt 10: kênh mới theo luồng BÁO THỨC (kênh Android không đổi được âm/rung
  // sau khi tạo, nên phải đổi id); kênh cũ dùng âm thông báo, im khi máy im
  // lặng.
  static const String _channelId = 'classroom_break_alarm';
  static const String _legacyChannelId = 'classroom_break_timer';

  /// Rung dài theo mẫu báo thức.
  static final Int64List _vibration = Int64List.fromList(
    NativeAlarm.longPattern,
  );

  /// FLAG_INSISTENT: lặp chuông tới khi người dùng chạm (tối đa [_timeoutMs]).
  static const int _flagInsistent = 4;
  static const int _timeoutMs = 60000;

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
      await android.deleteNotificationChannel(channelId: _legacyChannelId);
      await android.requestNotificationsPermission();
      _exact = await android.canScheduleExactNotifications() ?? false;
    }
    return ok ?? false;
  }();

  /// [inApp]: app đang mở ⇒ thông báo im (chuông + rung do [NativeAlarm] và
  /// màn nhấp nháy lo), tránh kêu đôi. Ở nền ⇒ âm báo thức lặp, rung dài, toàn
  /// màn hình (bật màn nghỉ kể cả khi tắt màn hình).
  NotificationDetails _details({required bool inApp}) => NotificationDetails(
    android: AndroidNotificationDetails(
      _channelId,
      texts.channelName,
      channelDescription: texts.channelDescription,
      importance: Importance.max,
      priority: Priority.max,
      category: AndroidNotificationCategory.alarm,
      audioAttributesUsage: AudioAttributesUsage.alarm,
      sound: const UriAndroidNotificationSound(
        'content://settings/system/alarm_alert',
      ),
      vibrationPattern: _vibration,
      visibility: NotificationVisibility.public,
      fullScreenIntent: !inApp,
      silent: inApp,
      timeoutAfter: _timeoutMs,
      additionalFlags: inApp ? null : Int32List.fromList([_flagInsistent]),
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
  Future<Set<BreakAlertIssue>> issues() async {
    final android = _android;
    if (android == null || !await _init()) return const {};
    _exact = await android.canScheduleExactNotifications() ?? false;
    return {
      if (!(await android.areNotificationsEnabled() ?? true))
        BreakAlertIssue.notifications,
      if (!_exact) BreakAlertIssue.exactAlarm,
      if (!await _native.canUseFullScreenIntent()) BreakAlertIssue.fullScreen,
    };
  }

  @override
  Future<void> fix(BreakAlertIssue issue) async {
    final android = _android;
    if (android == null) return;
    switch (issue) {
      case BreakAlertIssue.notifications:
        await android.requestNotificationsPermission();
      case BreakAlertIssue.exactAlarm:
        await android.requestExactAlarmsPermission();
      case BreakAlertIssue.fullScreen:
        await android.requestFullScreenIntentPermission();
    }
  }

  AndroidFlutterLocalNotificationsPlugin? get _android => _plugin
      .resolvePlatformSpecificImplementation<
        AndroidFlutterLocalNotificationsPlugin
      >();

  @override
  Future<void> ringNow(BreakPhase next) async {
    if (!await _init()) return;
    final (title, body) = _textFor(next);
    await _plugin.show(
      id: _ringId,
      title: title,
      body: body,
      notificationDetails: _details(inApp: true),
    );
  }

  @override
  Future<void> schedule(List<BreakBoundary> boundaries) async {
    if (!await _init()) return;
    // Ở nền: cho màn phòng học hiện trên màn khoá khi thông báo toàn màn hình
    // bật nó lên; quay lại app thì [cancelAll] tắt.
    await _native.showOverLockScreen(enabled: true);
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
        // Chỉ hẹn khi app ở nền ([BreakTimerController._reschedule]) ⇒ chuông
        // báo thức lặp + toàn màn hình. Đợt 10 lỡ để `inApp: true` (im lặng).
        notificationDetails: _details(inApp: false),
        androidScheduleMode: mode,
      );
      i++;
    }
  }

  @override
  Future<void> cancelAll() async {
    await _native.showOverLockScreen(enabled: false);
    if (!await _init()) return;
    for (var id = _ringId; id < _firstScheduledId + _maxScheduled; id++) {
      await _plugin.cancel(id: id);
    }
  }
}

/// Đổi pha khi app đang mở: rung dài + chuông theo luồng BÁO THỨC (kêu cả khi
/// máy im lặng). Không có kênh native (iOS) ⇒ rung phản hồi hai nhịp như cũ.
Future<void> breakHapticPulse({
  NativeAlarm native = const NativeAlarm(),
}) async {
  final vibrated = await native.vibrate();
  await native.playAlarm();
  if (vibrated) return;
  await HapticFeedback.heavyImpact();
  await Future<void>.delayed(const Duration(milliseconds: 180));
  await HapticFeedback.heavyImpact();
}
