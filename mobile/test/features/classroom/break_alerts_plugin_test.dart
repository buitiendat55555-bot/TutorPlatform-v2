// Đợt 14: test cho LocalNotificationBreakAlerts. Lỗi tìm được khi tăng độ phủ:
// từ Đợt 10, thông báo HẸN GIỜ (app ở nền) dùng cấu hình "trong app" — im lặng,
// không toàn màn hình, không lặp chuông — nên hết giờ giải lao lúc máy khoá thì
// không kêu.
import 'package:flutter/services.dart';
import 'package:flutter_local_notifications/flutter_local_notifications.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:mocktail/mocktail.dart';
import 'package:timezone/timezone.dart' as tz;
import 'package:tutorplatform/core/device/native_alarm.dart';
import 'package:tutorplatform/features/classroom/data/break_alerts_plugin.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';

class _MockPlugin extends Mock implements FlutterLocalNotificationsPlugin;

class _MockAndroid extends Mock
    implements AndroidFlutterLocalNotificationsPlugin;

const _texts = BreakAlertTexts(
  channelName: 'Giải lao',
  channelDescription: 'Đồng hồ giải lao',
  restTitle: 'Đến giờ giải lao',
  restBody: 'Nghỉ một chút nhé',
  studyTitle: 'Vào học lại',
  studyBody: 'Hết giờ nghỉ',
);

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  const channel = MethodChannel('test/break-alarm');
  final nativeCalls = <MethodCall>[];

  late _MockPlugin plugin;
  late _MockAndroid android;
  late LocalNotificationBreakAlerts alerts;

  setUpAll(() {
    registerFallbackValue(const InitializationSettings());
    registerFallbackValue(const NotificationDetails());
    registerFallbackValue(AndroidScheduleMode.exact);
    registerFallbackValue(tz.TZDateTime.utc(2026));
  });

  void stubAndroid({bool exact = true, bool enabled = true}) {
    when(
      () =>
          android.deleteNotificationChannel(channelId: any(named: 'channelId')),
    ).thenAnswer((_) async {});
    when(android.requestNotificationsPermission).thenAnswer((_) async => true);
    when(android.canScheduleExactNotifications).thenAnswer((_) async => exact);
    when(android.areNotificationsEnabled).thenAnswer((_) async => enabled);
    when(android.requestExactAlarmsPermission).thenAnswer((_) async => true);
    when(android.requestFullScreenIntentPermission)
        .thenAnswer((_) async => true);
  }

  setUp(() {
    plugin = _MockPlugin();
    android = _MockAndroid();
    when(() => plugin.initialize(settings: any(named: 'settings')))
        .thenAnswer((_) async => true);
    when(
      () => plugin
          .resolvePlatformSpecificImplementation<
            AndroidFlutterLocalNotificationsPlugin
          >(),
    ).thenReturn(android);
    when(
      () => plugin.show(
        id: any(named: 'id'),
        title: any(named: 'title'),
        body: any(named: 'body'),
        notificationDetails: any(named: 'notificationDetails'),
      ),
    ).thenAnswer((_) async {});
    when(
      () => plugin.zonedSchedule(
        id: any(named: 'id'),
        title: any(named: 'title'),
        body: any(named: 'body'),
        scheduledDate: any(named: 'scheduledDate'),
        notificationDetails: any(named: 'notificationDetails'),
        androidScheduleMode: any(named: 'androidScheduleMode'),
      ),
    ).thenAnswer((_) async {});
    when(() => plugin.cancel(id: any(named: 'id'))).thenAnswer((_) async {});
    stubAndroid();
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, (call) async {
          nativeCalls.add(call);
          return call.method != 'canUseFullScreenIntent';
        });
    alerts = LocalNotificationBreakAlerts(
      () => _texts,
      plugin: plugin,
      native: const NativeAlarm(channel),
    );
  });

  tearDown(() {
    nativeCalls.clear();
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, null);
  });

  AndroidNotificationDetails androidOf(Object? details) =>
      (details! as NotificationDetails).android!;

  test('reo ngay khi app đang mở: thông báo im, không toàn màn hình '
      '(chuông + rung do kênh native lo)', () async {
    await alerts.ringNow(BreakPhase.rest);

    final captured = verify(
      () => plugin.show(
        id: 7100,
        title: 'Đến giờ giải lao',
        body: 'Nghỉ một chút nhé',
        notificationDetails: captureAny(named: 'notificationDetails'),
      ),
    ).captured;
    final a = androidOf(captured.single);
    expect(a.silent, isTrue);
    expect(a.fullScreenIntent, isFalse);
    expect(a.additionalFlags, isNull);
    expect(a.channelId, 'classroom_break_alarm');
    // Lần đầu dùng: xoá kênh cũ (âm thông báo thường) và xin quyền.
    verify(
      () =>
          android.deleteNotificationChannel(channelId: 'classroom_break_timer'),
    ).called(1);
  });

  test('hẹn giờ lúc app ở nền: chuông báo thức lặp, toàn màn hình — '
      'KHÔNG im lặng', () async {
    final now = DateTime.now();
    await alerts.schedule([
      BreakBoundary(now.add(const Duration(minutes: 5)), BreakPhase.rest),
      BreakBoundary(now.add(const Duration(minutes: 10)), BreakPhase.study),
    ]);

    final captured = verify(
      () => plugin.zonedSchedule(
        id: any(named: 'id'),
        title: captureAny(named: 'title'),
        body: any(named: 'body'),
        scheduledDate: any(named: 'scheduledDate'),
        notificationDetails: captureAny(named: 'notificationDetails'),
        androidScheduleMode: AndroidScheduleMode.exactAllowWhileIdle,
      ),
    ).captured;
    expect(captured, hasLength(4));
    expect(captured.whereType<String>(), ['Đến giờ giải lao', 'Vào học lại']);
    final allDetails = captured.whereType<NotificationDetails>().toList();
    expect(allDetails, hasLength(2));
    for (final details in allDetails) {
      final a = androidOf(details);
      expect(a.silent, isFalse, reason: 'ở nền phải có chuông');
      expect(a.fullScreenIntent, isTrue, reason: 'bật màn khi máy khoá');
      expect(a.additionalFlags, [4], reason: 'FLAG_INSISTENT: lặp chuông');
      expect(a.audioAttributesUsage, AudioAttributesUsage.alarm);
      expect(a.category, AndroidNotificationCategory.alarm);
    }
    expect(nativeCalls.map((c) => c.method), contains('showOverLockScreen'));
    expect(
      nativeCalls.firstWhere((c) => c.method == 'showOverLockScreen').arguments,
      {'enabled': true},
    );
  });

  test('hẹn giờ: bỏ mốc đã qua, tối đa 16 mốc, id liên tiếp từ 7101', () async {
    final now = DateTime.now();
    await alerts.schedule([
      BreakBoundary(now.subtract(const Duration(minutes: 1)), BreakPhase.rest),
      for (var i = 1; i <= 20; i++)
        BreakBoundary(
          now.add(Duration(minutes: 5 * i)),
          i.isOdd ? BreakPhase.rest : BreakPhase.study,
        ),
    ]);

    final ids = verify(
      () => plugin.zonedSchedule(
        id: captureAny(named: 'id'),
        title: any(named: 'title'),
        body: any(named: 'body'),
        scheduledDate: any(named: 'scheduledDate'),
        notificationDetails: any(named: 'notificationDetails'),
        androidScheduleMode: any(named: 'androidScheduleMode'),
      ),
    ).captured;
    expect(ids, [for (var id = 7101; id < 7117; id++) id]);
  });

  test(
    'không có quyền báo thức chính xác ⇒ hẹn kiểu không chính xác',
    () async {
      stubAndroid(exact: false);
      await alerts.schedule([
        BreakBoundary(
          DateTime.now().add(const Duration(minutes: 5)),
          BreakPhase.rest,
        ),
      ]);
      verify(
        () => plugin.zonedSchedule(
          id: 7101,
          title: any(named: 'title'),
          body: any(named: 'body'),
          scheduledDate: any(named: 'scheduledDate'),
          notificationDetails: any(named: 'notificationDetails'),
          androidScheduleMode: AndroidScheduleMode.inexactAllowWhileIdle,
        ),
      ).called(1);
    },
  );

  test('huỷ hết: tắt hiện trên màn khoá và huỷ dải id 7100–7116', () async {
    await alerts.cancelAll();
    expect(nativeCalls.first.method, 'showOverLockScreen');
    expect(nativeCalls.first.arguments, {'enabled': false});
    final ids = verify(() => plugin.cancel(id: captureAny(named: 'id')))
        .captured;
    expect(ids, [for (var id = 7100; id < 7117; id++) id]);
  });

  test('issues: liệt kê quyền còn thiếu; fix gọi đúng yêu cầu quyền', () async {
    stubAndroid(exact: false, enabled: false);
    expect(await alerts.issues(), {
      BreakAlertIssue.notifications,
      BreakAlertIssue.exactAlarm,
      BreakAlertIssue.fullScreen,
    });

    await alerts.fix(BreakAlertIssue.exactAlarm);
    verify(android.requestExactAlarmsPermission).called(1);
    await alerts.fix(BreakAlertIssue.fullScreen);
    verify(android.requestFullScreenIntentPermission).called(1);
    await alerts.fix(BreakAlertIssue.notifications);
    // 1 lần lúc khởi tạo + 1 lần do fix.
    verify(android.requestNotificationsPermission).called(2);
  });

  test('đủ quyền ⇒ không có vấn đề nào', () async {
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(channel, (call) async => true);
    expect(await alerts.issues(), isEmpty);
  });

  test(
    'không phải Android (iOS) ⇒ không báo thiếu quyền, fix không làm gì',
    () async {
      when(
        () => plugin
            .resolvePlatformSpecificImplementation<
              AndroidFlutterLocalNotificationsPlugin
            >(),
      ).thenReturn(null);
      expect(await alerts.issues(), isEmpty);
      await alerts.fix(BreakAlertIssue.exactAlarm);
      verifyNever(android.requestExactAlarmsPermission);
    },
  );

  test('khởi tạo thất bại ⇒ không reo, không hẹn', () async {
    when(() => plugin.initialize(settings: any(named: 'settings')))
        .thenAnswer((_) async => false);
    await alerts.ringNow(BreakPhase.study);
    await alerts.schedule([
      BreakBoundary(
        DateTime.now().add(const Duration(minutes: 5)),
        BreakPhase.rest,
      ),
    ]);
    verifyNever(
      () => plugin.show(
        id: any(named: 'id'),
        title: any(named: 'title'),
        body: any(named: 'body'),
        notificationDetails: any(named: 'notificationDetails'),
      ),
    );
    verifyNever(
      () => plugin.zonedSchedule(
        id: any(named: 'id'),
        title: any(named: 'title'),
        body: any(named: 'body'),
        scheduledDate: any(named: 'scheduledDate'),
        notificationDetails: any(named: 'notificationDetails'),
        androidScheduleMode: any(named: 'androidScheduleMode'),
      ),
    );
  });
}
