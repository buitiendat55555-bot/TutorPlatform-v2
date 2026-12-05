import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/home_widget/data/plugin_home_widget_gateway.dart';
import 'package:tutorplatform/features/home_widget/domain/next_session_widget.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/presentation/realtime_binding.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

class FakeHomeWidget implements HomeWidgetGateway {
  final shown = <NextSessionCard>[];
  final _clicks = StreamController<Uri?>.broadcast();
  Uri? launch;

  NextSessionCard get last => shown.last;

  void tap(String route) => _clicks.add(
    Uri.parse('tutorplatform://widget?route=${Uri.encodeComponent(route)}'),
  );

  @override
  Future<void> show(NextSessionCard card) async => shown.add(card);

  @override
  Future<Uri?> initialLaunch() async => launch;

  @override
  Stream<Uri?> get clicks => _clicks.stream;
}

/// 10:00 sáng 07/01/2030 giờ Việt Nam.
final _now = DateTime.utc(2030, 1, 7, 3);

BookingSummary _b(
  DateTime start, {
  int minutes = 90,
  String subject = 'Toán',
}) => BookingSummary.fromJson(
  bookingSummaryJson(
    subject: subject,
    next: start,
    nextEnds: start.add(Duration(minutes: minutes)),
  ),
);

void main() {
  final s = lookupAppStrings(const Locale('vi'));
  setUpAll(() => initializeDateFormatting('vi'));

  group('chọn + mô tả buổi tới', () {
    test('bỏ buổi đã xong, lấy buổi sớm nhất (kể cả đang diễn ra)', () {
      final done = _b(DateTime.utc(2030, 1, 7, 1)); // 08:00–09:30 VN
      final live = _b(DateTime.utc(2030, 1, 7, 2, 30), subject: 'Lý');
      final later = _b(DateTime.utc(2030, 1, 8, 12), subject: 'Hoá');
      expect(pickNextSession([later, done, live], _now), live);
      expect(pickNextSession([done], _now), isNull);
      expect(pickNextSession([], _now), isNull);
    });

    test('hôm nay / ngày mai / thứ trong tuần / đang diễn ra (giờ VN)', () {
      expect(
        sessionWhen(_b(DateTime.utc(2030, 1, 7, 12)), s, _now),
        'Hôm nay · 19:00',
      );
      // 23:30 VN hôm nay vẫn là "Hôm nay" dù UTC đã sang 16:30 cùng ngày.
      expect(
        sessionWhen(_b(DateTime.utc(2030, 1, 7, 16, 30)), s, _now),
        'Hôm nay · 23:30',
      );
      expect(
        sessionWhen(_b(DateTime.utc(2030, 1, 8, 0, 30)), s, _now),
        'Ngày mai · 07:30',
      );
      expect(
        sessionWhen(_b(DateTime.utc(2030, 1, 10, 12)), s, _now),
        'Thứ Năm 10/01 · 19:00',
      );
      expect(
        sessionWhen(_b(DateTime.utc(2030, 1, 7, 2, 30)), s, _now),
        'Đang diễn ra · đến 11:00',
      );
    });

    test('thẻ widget: tiêu đề môn · người kia, có giờ kết thúc và màn mở', () {
      final b = _b(DateTime.utc(2030, 1, 7, 12));
      final card = nextSessionCard(b, s, _now, route: '/hoc-vien/lich-hoc');
      expect(card.heading, 'Buổi học tới');
      expect(card.title, 'Toán · Nguyễn Thị Hoa');
      expect(card.endsAt, DateTime.utc(2030, 1, 7, 13, 30));
      expect(card.route, '/hoc-vien/lich-hoc');
      final none = nextSessionCard(null, s, _now, route: '/x');
      expect(none.title, 'Chưa có buổi nào sắp tới');
      expect(none.endsAt, isNull);
    });
  });

  group('HomeWidgetSync', () {
    Future<(FakeHomeWidget, List<String>, ProviderContainer)> open(
      WidgetTester tester, {
      String role = 'Student',
      TestBackend? backend,
      String location = '/tro-giang',
    }) async {
      final widget = FakeHomeWidget();
      final asParams = <String>[];
      final b =
          (backend ??
                (aiBackend(role: role)..on('GET /api/bookings', (o) {
                  asParams.add('${o.queryParameters['as']}');
                  return jsonBody(
                    paged([
                      bookingSummaryJson(
                        id: 'b-2',
                        subject: 'Hoá',
                        next: DateTime.utc(2030, 1, 9, 12),
                      ),
                      bookingSummaryJson(next: DateTime.utc(2030, 1, 7, 12)),
                    ]),
                  );
                })))
            ..homeWidget = widget;
      final c = await pumpApp(
        tester,
        backend: b,
        location: location,
        extra: [homeWidgetClockProvider.overrideWithValue(() => _now)],
      );
      await tester.pumpAndSettle();
      return (widget, asParams, c);
    }

    testApp('học viên: hiện buổi gần nhất, chạm widget mở lịch học', (
      tester,
    ) async {
      final (w, asParams, container) = await open(tester);
      expect(w.last.title, 'Toán · Nguyễn Thị Hoa');
      expect(w.last.detail, 'Hôm nay · 19:00');
      expect(asParams, everyElement('student'));

      w.tap(AppRoutes.studentSchedule);
      await tester.pumpAndSettle();
      expect(
        container.read(routerProvider).routeInformationProvider.value.uri.path,
        AppRoutes.studentSchedule,
      );
    });

    testApp('gia sư: lấy lịch dạy (as=tutor)', (tester) async {
      final (w, asParams, _) = await open(tester, role: 'Tutor');
      expect(asParams, contains('tutor'));
      expect(w.last.route, AppRoutes.tutorSchedule);
    });

    testApp('quay lại app và có thông báo mới ⇒ đồng bộ lại', (tester) async {
      final (w, _, container) = await open(tester);
      final before = w.shown.length;
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.paused);
      tester.binding.handleAppLifecycleStateChanged(AppLifecycleState.resumed);
      await tester.pumpAndSettle();
      expect(w.shown.length, greaterThan(before));

      final mid = w.shown.length;
      container
          .read(incomingNotificationProvider.notifier)
          .push(NotificationDto.fromJson(notificationJson()));
      await tester.pumpAndSettle();
      expect(w.shown.length, greaterThan(mid));
    });

    testApp('chưa đăng nhập ⇒ không lộ lịch, nhắc đăng nhập', (tester) async {
      final (w, _, _) = await open(
        tester,
        backend: TestBackend(),
        location: AppRoutes.login,
      );
      expect(w.last.title, 'Đăng nhập để xem lịch học');
    });

    testApp('lỗi mạng ⇒ giữ nội dung cũ (không ghi đè)', (tester) async {
      final b = aiBackend()..on('GET /api/bookings', (_) => problemBody(503));
      final (w, _, _) = await open(tester, backend: b);
      expect(w.shown, isEmpty);
    });
  });

  test('Đợt 9: bấm widget chỉ mở route lịch học, bỏ route lạ từ intent', () {
    Uri link(String route) => Uri(
      scheme: 'tutorplatform',
      host: 'widget',
      queryParameters: {'route': route},
    );
    expect(
      widgetRouteOf(link(AppRoutes.studentSchedule)),
      AppRoutes.studentSchedule,
    );
    expect(
      widgetRouteOf(link(AppRoutes.tutorSchedule)),
      AppRoutes.tutorSchedule,
    );
    expect(widgetRouteOf(link('/quan-tri/nguoi-dung')), isNull);
    expect(widgetRouteOf(link('//evil.example')), isNull);
    expect(widgetRouteOf(null), isNull);
  });
}
