import 'dart:async';
import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/booking/presentation/checkout_screen.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_screen.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Buổi học 2030-01-07 12:00Z (19:00 VN), 90 phút.
final _start = DateTime.utc(2030, 1, 7, 12);

Map<String, Object?> _session({
  String id = 'ss-0',
  String status = 'Scheduled',
  String payout = 'Held',
  DateTime? releaseAfter,
}) => {
  'id': id,
  'startsAt': _start.toIso8601String(),
  'endsAt': _start.add(const Duration(minutes: 90)).toIso8601String(),
  'durationMinutes': 90,
  'amount': 375000.0,
  'status': status,
  'payoutStatus': payout,
  'releaseAfter': releaseAfter?.toIso8601String(),
  'completedAt': null,
  'completedAutomatically': false,
};

Map<String, Object?> _booking({
  String status = 'Confirmed',
  String mode = 'Online',
  String studentId = testUserId,
  bool hasReview = false,
  List<Map<String, Object?>>? sessions,
  Duration cancelWindow = const Duration(hours: 24),
}) =>
    bookingJson(
        status: status,
        // Như API: buổi sắp tới - cửa sổ huỷ của server.
        cancellableUntil: status == 'Confirmed'
            ? _start.subtract(cancelWindow)
            : null,
      )
      ..['mode'] = mode
      ..['studentId'] = studentId
      ..['hasReview'] = hasReview
      ..['sessions'] = sessions ?? [_session()];

TestBackend _backend({
  Map<String, Object?>? booking,
  FutureOr<ResponseBody> Function(RequestOptions)? onGet,
  List<RequestOptions>? posts,
}) {
  final b = TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on(
      'GET /api/bookings/b-1',
      onGet ?? (_) => jsonBody(booking ?? _booking()),
    )
    ..on(
      'GET /api/wallet',
      (_) => jsonBody({
        'available': 0.0,
        'escrow': 375000.0,
        'withdrawalHold': 0.0,
      }),
    );
  for (final path in ['cancel', 'review', 'sessions/ss-0/dispute']) {
    b.on('POST /api/bookings/b-1/$path', (o) {
      posts?.add(o);
      return jsonBody(
        path == 'cancel' ? _booking(status: 'Cancelled') : <String, Object?>{},
      );
    });
  }
  return b;
}

Future<ProviderContainer> _open(
  WidgetTester tester,
  TestBackend b, {
  DateTime? now,
}) => pumpApp(
  tester,
  backend: b,
  location: '/bookings/b-1',
  extra: [
    nowProvider.overrideWithValue(
      () => now ?? _start.subtract(const Duration(days: 3)),
    ),
  ],
);

Map<String, Object?> _body(RequestOptions o) =>
    (o.data is String ? jsonDecode(o.data as String) : o.data)!
        as Map<String, Object?>;

void main() {
  group('Chi tiết lịch: Vào lớp', () {
    testApp('trước cửa sổ: chỉ có giờ mở phòng, chưa có nút', (tester) async {
      await _open(
        tester,
        _backend(),
        now: _start.subtract(const Duration(minutes: 20)),
      );
      expect(find.text('Vào lớp'), findsNothing);
      expect(find.text('Mở lúc 18:45'), findsOneWidget);
    });

    testApp('Vào lớp ⇒ điều hướng /phong-hoc/:sessionId', (tester) async {
      await _open(
        tester,
        _backend(),
        now: _start.subtract(const Duration(minutes: 10)),
      );
      await tester.tap(find.text('Vào lớp'));
      await tester.pumpAndSettle();
      expect(find.byType(ClassroomScreen), findsOneWidget);
    });

    testApp('sau +30 phút kết thúc hoặc học tại nhà ⇒ không có nút', (
      tester,
    ) async {
      await _open(
        tester,
        _backend(),
        now: _start.add(const Duration(minutes: 125)),
      );
      expect(find.text('Vào lớp'), findsNothing);
    });

    testApp('lịch học tại nhà không có Vào lớp', (tester) async {
      await _open(
        tester,
        _backend(booking: _booking(mode: 'Offline')),
        now: _start.subtract(const Duration(minutes: 10)),
      );
      expect(find.text('Vào lớp'), findsNothing);
      expect(find.text('Tại nhà · Một buổi'), findsOneWidget);
    });
  });

  group('Chi tiết lịch: huỷ theo chính sách 24 giờ', () {
    testApp('còn >= 24 giờ: hiện số tiền hoàn, huỷ ⇒ POST + làm mới lịch/ví', (
      tester,
    ) async {
      final posts = <RequestOptions>[];
      final b = _backend(posts: posts);
      final container = await _open(tester, b);
      // Giữ provider ví sống để đếm lần tải lại.
      container.listen(walletBalanceProvider, (_, _) {});
      await tester.pumpAndSettle();
      final walletBefore = b.api.count('/api/wallet');
      final detailBefore = b.api.count('/api/bookings/b-1');

      await tester.tap(find.text('Huỷ lịch'));
      await tester.pumpAndSettle();
      expect(find.text('Huỷ lịch học này?'), findsOneWidget);
      expect(find.text('375.000 ₫'), findsWidgets);
      expect(find.text('1 buổi sẽ bị huỷ'), findsOneWidget);

      await tester.enterText(find.byType(TextField), 'Trùng lịch thi');
      await tester.tap(find.widgetWithText(FilledButton, 'Huỷ lịch'));
      await tester.pumpAndSettle();

      expect(posts, hasLength(1));
      expect(_body(posts.single), {'reason': 'Trùng lịch thi'});
      expect(b.api.count('/api/wallet'), greaterThan(walletBefore));
      expect(b.api.count('/api/bookings/b-1'), greaterThan(detailBefore));
      expect(find.text('Huỷ lịch học này?'), findsNothing);
    });

    testApp('còn dưới 24 giờ: nút xác nhận bị khoá, nêu lý do', (tester) async {
      final posts = <RequestOptions>[];
      await _open(
        tester,
        _backend(posts: posts),
        now: _start.subtract(const Duration(hours: 5)),
      );
      await tester.tap(find.text('Huỷ lịch'));
      await tester.pumpAndSettle();
      expect(
        find.text(
          'Buổi gần nhất bắt đầu trong vòng 24 giờ nên không còn huỷ được.',
        ),
        findsOneWidget,
      );
      final confirm = tester.widget<FilledButton>(
        find.widgetWithText(FilledButton, 'Huỷ lịch'),
      );
      expect(confirm.onPressed, isNull);
      expect(posts, isEmpty);
    });

    testApp('mốc huỷ theo cancellableUntil (server đặt 12 giờ)', (
      tester,
    ) async {
      final b = _backend(
        booking: _booking(cancelWindow: const Duration(hours: 12)),
      );
      await _open(tester, b, now: _start.subtract(const Duration(hours: 13)));
      await tester.tap(find.text('Huỷ lịch'));
      await tester.pumpAndSettle();
      final confirm = tester.widget<FilledButton>(
        find.widgetWithText(FilledButton, 'Huỷ lịch'),
      );
      expect(confirm.onPressed, isNotNull);
      expect(find.textContaining('không còn huỷ được'), findsNothing);
    });

    testApp('lỗi từ server hiện trong hộp thoại, không đóng', (tester) async {
      final b = _backend()
        ..on(
          'POST /api/bookings/b-1/cancel',
          (_) => problemBody(
            409,
            code: 'booking.cancellation_window_passed',
            title: 'x',
          ),
        );
      await _open(tester, b);
      await tester.tap(find.text('Huỷ lịch'));
      await tester.pumpAndSettle();
      await tester.tap(find.widgetWithText(FilledButton, 'Huỷ lịch'));
      await tester.pumpAndSettle();
      expect(find.text('Đã quá thời hạn huỷ theo chính sách.'), findsOneWidget);
      expect(find.text('Huỷ lịch học này?'), findsOneWidget);
    });

    testApp('lịch đã hoàn thành: không có nút huỷ', (tester) async {
      await _open(
        tester,
        _backend(
          booking: _booking(
            status: 'Completed',
            sessions: [_session(status: 'Completed', payout: 'Released')],
          ),
        ),
      );
      expect(find.text('Huỷ lịch'), findsNothing);
    });
  });

  group('Chi tiết lịch: đánh giá', () {
    final completed = _booking(
      status: 'Completed',
      sessions: [_session(status: 'Completed', payout: 'Released')],
    );

    testApp('hoàn thành + chưa đánh giá ⇒ gửi 1-5 sao và nhận xét', (
      tester,
    ) async {
      final posts = <RequestOptions>[];
      final b = _backend(booking: completed, posts: posts);
      await _open(tester, b);
      await tester.ensureVisible(find.text('Viết đánh giá'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Viết đánh giá'));
      await tester.pumpAndSettle();

      // Chưa chọn sao ⇒ báo lỗi, không gọi API.
      await tester.tap(find.text('Gửi đánh giá'));
      await tester.pumpAndSettle();
      expect(find.text('Chọn số sao từ 1 đến 5.'), findsOneWidget);
      expect(posts, isEmpty);

      await tester.tap(find.byKey(const ValueKey('star-4')));
      await tester.enterText(find.byType(TextField), 'Dạy rất dễ hiểu');
      await tester.tap(find.text('Gửi đánh giá'));
      await tester.pumpAndSettle();
      expect(_body(posts.single), {'rating': 4, 'comment': 'Dạy rất dễ hiểu'});
    });

    testApp('đã đánh giá ⇒ không có nút, có lời cảm ơn', (tester) async {
      await _open(
        tester,
        _backend(
          booking: _booking(
            status: 'Completed',
            hasReview: true,
            sessions: [_session(status: 'Completed', payout: 'Released')],
          ),
        ),
      );
      expect(find.text('Viết đánh giá'), findsNothing);
      expect(
        find.text('Bạn đã đánh giá lịch học này. Cảm ơn bạn!'),
        findsOneWidget,
      );
    });

    testApp('chưa có buổi hoàn thành ⇒ khoá, nêu lý do', (tester) async {
      await _open(tester, _backend());
      await tester.scrollUntilVisible(
        find.text('Bạn đánh giá được sau khi có ít nhất một buổi hoàn thành.'),
        200,
      );
      expect(find.text('Viết đánh giá'), findsNothing);
      expect(
        find.text('Bạn đánh giá được sau khi có ít nhất một buổi hoàn thành.'),
        findsOneWidget,
      );
    });
  });

  group('Chi tiết lịch: khiếu nại trong 24 giờ', () {
    final done = _start.add(const Duration(hours: 2));
    final booking = _booking(
      status: 'Completed',
      sessions: [
        _session(
          status: 'Completed',
          payout: 'ReleasePending',
          releaseAfter: done.add(const Duration(hours: 24)),
        ),
      ],
    );

    testApp('trong cửa sổ: Báo vấn đề bắt buộc lý do rồi gửi', (tester) async {
      final posts = <RequestOptions>[];
      await _open(
        tester,
        _backend(booking: booking, posts: posts),
        now: done.add(const Duration(hours: 1)),
      );
      await tester.ensureVisible(find.text('Báo vấn đề'));
      await tester.tap(find.text('Báo vấn đề'));
      await tester.pumpAndSettle();

      await tester.tap(find.text('Gửi khiếu nại'));
      await tester.pumpAndSettle();
      expect(find.text('Vui lòng mô tả vấn đề.'), findsOneWidget);
      expect(posts, isEmpty);

      await tester.enterText(find.byType(TextField), 'Gia sư không vào lớp');
      await tester.tap(find.text('Gửi khiếu nại'));
      await tester.pumpAndSettle();
      expect(_body(posts.single), {'reason': 'Gia sư không vào lớp'});
    });

    testApp('quá releaseAfter ⇒ không còn nút khiếu nại', (tester) async {
      await _open(
        tester,
        _backend(booking: booking),
        now: done.add(const Duration(hours: 30)),
      );
      expect(find.text('Báo vấn đề'), findsNothing);
    });
  });

  group('Chi tiết lịch: trạng thái và vai trò', () {
    testApp('IDOR: 404 ⇒ Không tìm thấy lịch học', (tester) async {
      await _open(tester, _backend(onGet: (_) => problemBody(404)));
      expect(find.text('Không tìm thấy lịch học này.'), findsOneWidget);
      expect(find.text('Về Lịch học'), findsOneWidget);
    });

    testApp('lỗi khác ⇒ Thử lại', (tester) async {
      var fail = true;
      await _open(
        tester,
        _backend(
          onGet: (_) =>
              fail ? problemBody(500, title: 'boom') : jsonBody(_booking()),
        ),
      );
      expect(find.text('Thử lại'), findsOneWidget);
      fail = false;
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(find.text('Toán · THPT'), findsOneWidget);
    });

    testApp('chờ thanh toán ⇒ có Thanh toán ngay dẫn tới thanh toán', (
      tester,
    ) async {
      await _open(
        tester,
        _backend(
          booking: _booking(
            status: 'AwaitingPayment',
            sessions: [_session(payout: 'Unpaid')],
          ),
        ),
      );
      await tester.tap(find.text('Thanh toán ngay'));
      await tester.pump();
      await pumpFrames(tester, 3);
      expect(find.byType(CheckoutScreen), findsOneWidget);
    });

    testApp('lý do huỷ hiển thị dạng chữ thuần (không diễn giải HTML)', (
      tester,
    ) async {
      const reason = '<img src=x onerror=alert(1)>';
      await _open(
        tester,
        _backend(
          booking: _booking(status: 'Cancelled')
            ..['cancelReason'] = reason
            ..['cancelledBy'] = 'Tutor'
            ..['cancelledAt'] = '2030-01-01T00:00:00Z',
        ),
      );
      expect(find.text('Lý do: $reason'), findsOneWidget);
      expect(
        find.text('Gia sư đã huỷ lịch này. Huỷ lúc 07:00, 01/01/2030.'),
        findsOneWidget,
      );
    });

    testApp('người xem là gia sư: không có huỷ/đánh giá/khiếu nại', (
      tester,
    ) async {
      await _open(
        tester,
        _backend(booking: _booking(studentId: 'someone-else')),
      );
      expect(find.text('Huỷ lịch'), findsNothing);
      expect(find.text('Đánh giá'), findsNothing);
      expect(find.text('học viên Nguyễn Minh Anh'), findsOneWidget);
    });
  });
}
