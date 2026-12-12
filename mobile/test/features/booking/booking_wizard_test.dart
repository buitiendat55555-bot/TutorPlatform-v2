import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/booking/presentation/checkout_screen.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Thứ Hai 31/12/2029 00:00 giờ VN. Lịch rảnh mẫu: Thứ Hai 18:00-21:00.
final _now = DateTime.utc(2029, 12, 30, 17);

TestBackend _backend({
  Map<String, Object?>? tutor,
  List<Map<String, Object?>> busy = const [],
  FutureOr<ResponseBody> Function(RequestOptions)? create,
}) {
  final b = TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on('GET /api/tutors/t-1', (_) => jsonBody(tutor ?? tutorDetailJson()))
    ..on('GET /api/tutors/t-1/busy', (_) => jsonBody(busy))
    ..on(
      'POST /api/bookings',
      create ?? (_) => jsonBody(bookingJson(createdAt: _now)),
    )
    ..on('GET /api/bookings/b-1', (_) => jsonBody(bookingJson(createdAt: _now)))
    ..on(
      'GET /api/wallet',
      (_) => jsonBody({'available': 0.0, 'escrow': 0.0, 'withdrawalHold': 0.0}),
    );
  return b;
}

Future<void> _open(
  WidgetTester tester,
  TestBackend b, {
  String location = '/dat-lich/t-1',
}) => pumpApp(
  tester,
  backend: b,
  location: location,
  extra: [nowProvider.overrideWithValue(() => _now)],
).then((_) {});

Future<void> _chooseSubjectAndMode(WidgetTester tester) async {
  await tester.tap(find.text('Toán'));
  await tester.tap(find.text('Học online'));
  await tester.pump();
  await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
  await tester.pumpAndSettle();
}

void main() {
  testWidgets('bước 1: chưa chọn môn + hình thức thì không Tiếp tục được', (
    tester,
  ) async {
    await _open(tester, _backend());

    FilledButton button() =>
        tester.widget(find.widgetWithText(FilledButton, 'Tiếp tục'));
    expect(button().onPressed, isNull);
    await tester.tap(find.text('Toán'));
    await tester.pump();
    expect(button().onPressed, isNull);
    await tester.tap(find.text('Học online'));
    await tester.pump();
    expect(button().onPressed, isNotNull);
  });

  testWidgets(
    'Đợt 12: tiêu đề "Đặt lịch với …" xuống 2 dòng, không cắt 1 dòng',
    (tester) async {
      await _open(tester, _backend());
      final title = tester.widget<Text>(find.textContaining('Đặt lịch với'));
      expect(title.maxLines, 2);
    },
  );

  testApp('chọn giờ 19:00 giờ VN ⇒ tạo lịch gửi 12:00Z, sang thanh toán', (
    tester,
  ) async {
    final b = _backend();
    await _open(tester, b);
    await _chooseSubjectAndMode(tester);

    // Lưới tuần này: yêu cầu khung bận đúng tuần (UTC).
    final busyReq = b.api.requests.firstWhere(
      (r) => r.path == '/api/tutors/t-1/busy',
    );
    expect(busyReq.queryParameters['from'], '2029-12-30T17:00:00.000Z');
    expect(busyReq.queryParameters['to'], '2030-01-06T17:00:00.000Z');

    await tester.tap(find.text('19:00'));
    await tester.pump();
    expect(find.textContaining('Đã chọn: Thứ hai, 31/12'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
    await tester.pumpAndSettle();

    // Bước xem lại: 1 buổi 90 phút = 375.000 ₫.
    expect(find.text('Xem lại lịch của bạn'), findsOneWidget);
    expect(find.text('375.000 ₫'), findsWidgets);
    await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
    await tester.pump();
    await pumpFrames(tester);

    final post = b.api.requests.firstWhere((r) => r.method == 'POST');
    expect(post.path, '/api/bookings');
    expect(post.data, {
      'tutorId': 't-1',
      'subjectId': 's-toan',
      'gradeLevelId': 'g-thpt',
      'mode': 'Online',
      'startsAt': '2029-12-31T12:00:00.000Z',
      'durationMinutes': 90,
      'weeks': null,
      'couponCode': null,
    });
    expect(find.byType(CheckoutScreen), findsOneWidget);
  });

  testApp('lặp hằng tuần: gửi số tuần, tổng tiền nhân theo số buổi', (
    tester,
  ) async {
    final b = _backend();
    await _open(tester, b);
    await _chooseSubjectAndMode(tester);

    await tester.tap(find.text('Lặp lại hằng tuần'));
    await tester.pump();
    expect(find.text('4 tuần'), findsOneWidget);
    await tester.tap(find.byTooltip('Tăng số tuần'));
    await tester.pump();
    await tester.tap(find.text('19:00'));
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
    await tester.pumpAndSettle();

    // 5 buổi x 375.000 = 1.875.000.
    expect(find.text('1.875.000 ₫'), findsWidgets);
    expect(find.textContaining('Thứ hai, 28/01'), findsOneWidget);
    await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
    await tester.pump();
    await pumpFrames(tester);
    final post = b.api.requests.firstWhere((r) => r.method == 'POST');
    expect((post.data as Map)['weeks'], 5);
  });

  testWidgets('chỉ chọn được ô rảnh: ô bận và ô không đủ chỗ bị khoá', (
    tester,
  ) async {
    // Bận 19:00-19:30 giờ VN (12:00-12:30Z).
    final b = _backend(
      busy: [
        {'startsAt': '2029-12-31T12:00:00Z', 'endsAt': '2029-12-31T12:30:00Z'},
      ],
    );
    await _open(tester, b);
    await _chooseSubjectAndMode(tester);

    await tester.tap(find.text('19:00')); // bận
    await tester.tap(find.text('18:00')); // 18:00-19:30 đè lên ô bận
    await tester.pump();
    expect(find.textContaining('Đã chọn'), findsNothing);
    expect(
      tester
          .widget<FilledButton>(find.widgetWithText(FilledButton, 'Tiếp tục'))
          .onPressed,
      isNull,
    );

    await tester.tap(find.text('19:30'));
    await tester.pump();
    expect(find.textContaining('Đã chọn'), findsOneWidget);
  });

  testWidgets('đổi thời lượng thì phải chọn lại giờ', (tester) async {
    await _open(tester, _backend());
    await _chooseSubjectAndMode(tester);
    await tester.tap(find.text('19:00'));
    await tester.pump();
    expect(find.textContaining('Đã chọn'), findsOneWidget);

    await tester.tap(find.text('2 giờ'));
    await tester.pump();
    expect(find.textContaining('Đã chọn'), findsNothing);
  });

  testWidgets('409 trùng lịch ⇒ thông điệp, tải lại lưới giờ, chọn lại giờ', (
    tester,
  ) async {
    final b = _backend(
      create: (_) => problemBody(409, code: 'booking.slot_taken'),
    );
    await _open(tester, b);
    await _chooseSubjectAndMode(tester);
    await tester.tap(find.text('19:00'));
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
    await tester.pumpAndSettle();
    final busyBefore = b.api.count('/api/tutors/t-1/busy');

    await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
    await tester.pumpAndSettle();

    expect(
      find.textContaining('Khung giờ này vừa có người đặt'),
      findsOneWidget,
    );
    expect(find.textContaining('tải lại các giờ trống'), findsOneWidget);
    // Quay về bước chọn giờ, ô đã chọn bị bỏ, lưới giờ được tải lại.
    expect(find.text('Chọn giờ bắt đầu'), findsOneWidget);
    expect(find.textContaining('Đã chọn'), findsNothing);
    expect(b.api.count('/api/tutors/t-1/busy'), greaterThan(busyBefore));
  });

  testWidgets('too_many_pending ⇒ hiện thông điệp, ở lại bước xem lại', (
    tester,
  ) async {
    final b = _backend(
      create: (_) => problemBody(409, code: 'booking.too_many_pending'),
    );
    await _open(tester, b);
    await _chooseSubjectAndMode(tester);
    await tester.tap(find.text('19:00'));
    await tester.pump();
    await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
    await tester.pumpAndSettle();

    expect(find.textContaining('quá nhiều lịch chờ'), findsOneWidget);
    expect(find.text('Xem lại lịch của bạn'), findsOneWidget);
  });

  testWidgets('gia sư chưa mở lịch rảnh ⇒ không đặt được', (tester) async {
    final b = _backend(tutor: tutorDetailJson(availability: const []));
    await _open(tester, b);
    expect(find.textContaining('chưa mở lịch rảnh'), findsOneWidget);
    expect(find.text('Tiếp tục'), findsNothing);
  });

  testWidgets('chỉ một môn + một hình thức thì chọn sẵn', (tester) async {
    final b = _backend(
      tutor: tutorDetailJson(mode: 'Online', subjects: [tutorSubjectJson()]),
    );
    await _open(tester, b);
    expect(
      tester
          .widget<FilledButton>(find.widgetWithText(FilledButton, 'Tiếp tục'))
          .onPressed,
      isNotNull,
    );
  });
}
