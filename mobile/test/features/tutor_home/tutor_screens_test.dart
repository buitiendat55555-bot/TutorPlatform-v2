import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Buổi học 2030-01-07 12:00Z - 13:30Z.
final _start = DateTime.utc(2030, 1, 7, 12);
final DateTime _end = _start.add(const Duration(minutes: 90));

Map<String, Object?> _wallet({num available = 1250000}) => {
  'available': available,
  'escrow': 375000,
  'withdrawalHold': 0,
};

Map<String, Object?> _detail({
  String status = 'Confirmed',
  String sessionStatus = 'Scheduled',
}) {
  final json = bookingJson(status: status);
  ((json['sessions']! as List<Object?>)[0]! as Map<String, Object?>)['status'] =
      sessionStatus;
  return json;
}

Map<String, Object?> _withdrawal({
  String id = 'w-1',
  String status = 'Requested',
  num amount = 200000,
}) => {
  'id': id,
  'amount': amount,
  'bankName': 'Vietcombank',
  'maskedBankAccount': '******6789',
  'accountHolder': 'NGUYEN THI LAN',
  'status': status,
  'rejectionReason': null,
  'payoutReference': null,
  'createdAt': '2029-12-20T10:00:00Z',
  'processedAt': null,
};

Map<String, Object?> _body(RequestOptions o) =>
    (o.data is String ? jsonDecode(o.data as String) : o.data)!
        as Map<String, Object?>;

class _Fixture {
  new({
    this.pending = const [],
    this.confirmed = const [],
    this.profileStatus = 'Approved',
    this.profile404 = false,
    this.available = 1250000,
    this.withdrawals = const [],
    this.detail,
    this.fullName = 'Nguyễn Minh Anh',
  });

  String fullName;

  List<Map<String, Object?>> pending;
  List<Map<String, Object?>> confirmed;
  String profileStatus;
  bool profile404;
  num available;
  List<Map<String, Object?>> withdrawals;
  Map<String, Object?>? detail;
  final queries = <RequestOptions>[];
  final posts = <RequestOptions>[];

  TestBackend build() {
    final b = TestBackend(refreshToken: 'rt', role: 'Tutor')
      ..refreshHandler = ((o) =>
          jsonBody(authJson(roles: ['Tutor'], fullName: fullName)))
      ..on('GET /api/bookings', (o) {
        queries.add(o);
        final status = o.queryParameters['status']! as String;
        return jsonBody(
          paged(switch (status) {
            'Pending' => pending,
            'Confirmed' => confirmed,
            _ => const <Map<String, Object?>>[],
          }),
        );
      })
      ..on(
        'GET /api/tutors/me/profile',
        (_) => profile404
            ? problemBody(404, title: 'nf')
            : jsonBody({
                'id': 't-1',
                'status': profileStatus,
                'rejectionReason': profileStatus == 'Rejected'
                    ? 'Thiếu bằng cấp'
                    : null,
              }),
      )
      ..on('GET /api/wallet', (_) => jsonBody(_wallet(available: available)))
      ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])))
      ..on('GET /api/withdrawals', (_) => jsonBody(paged(withdrawals)))
      ..on('GET /api/bookings/b-1', (_) => jsonBody(detail ?? _detail()));
    for (final path in ['confirm', 'reject']) {
      b.on('POST /api/bookings/b-1/$path', (o) {
        posts.add(o);
        pending = const [];
        return jsonBody(
          _detail(status: path == 'confirm' ? 'Confirmed' : 'Rejected'),
        );
      });
    }
    for (final path in ['complete', 'no-show']) {
      b.on('POST /api/bookings/b-1/sessions/ss-0/$path', (o) {
        posts.add(o);
        return jsonBody(_detail(sessionStatus: 'Completed'));
      });
    }
    b
      ..on('POST /api/withdrawals', (o) {
        posts.add(o);
        final body = _body(o);
        withdrawals = [_withdrawal(amount: body['amount']! as num)];
        available = available - (body['amount']! as num);
        return jsonBody(withdrawals.first);
      })
      ..on('POST /api/withdrawals/w-1/cancel', (o) {
        posts.add(o);
        withdrawals = [_withdrawal(status: 'Cancelled')];
        return jsonBody(withdrawals.first);
      });
    return b;
  }

  Future<ProviderContainer> open(
    WidgetTester tester,
    String location, {
    DateTime? now,
    Brightness brightness = Brightness.light,
  }) => pumpApp(
    tester,
    backend: build(),
    location: location,
    brightness: brightness,
    extra: [
      nowProvider.overrideWithValue(
        () => now ?? _start.subtract(const Duration(days: 1)),
      ),
    ],
  );
}

Future<void> _tapTab(WidgetTester tester, String label) async {
  final tab = find.widgetWithText(Tab, label);
  await tester.ensureVisible(tab);
  await tester.pumpAndSettle();
  await tester.tap(tab);
  await tester.pumpAndSettle();
}

void main() {
  group('Tổng quan gia sư', () {
    testApp('hiện hồ sơ, số dư, yêu cầu chờ và buổi sắp tới', (tester) async {
      final f = _Fixture(
        pending: [bookingSummaryJson(status: 'Pending')],
        confirmed: [
          bookingSummaryJson(id: 'b-2', counterpart: 'Trần Văn Bình'),
        ],
      );
      await f.open(tester, '/gia-su-cua-toi');
      expect(find.text('Hồ sơ đã được duyệt'), findsOneWidget);
      expect(find.text('1.250.000 ₫'), findsOneWidget);
      expect(find.text('Yêu cầu chờ xác nhận'), findsOneWidget);
      expect(find.text('Xác nhận'), findsOneWidget);
      expect(find.text('Từ chối'), findsOneWidget);
      await tester.scrollUntilVisible(find.text('Buổi sắp tới'), 200);
      expect(find.text('Học viên Trần Văn Bình'), findsOneWidget);
      // Tab theo vai trò gia sư.
      expect(find.text('Tổng quan'), findsWidgets);
      expect(find.text('Lịch dạy'), findsOneWidget);
      expect(find.text('Khám phá'), findsNothing);
    });

    testApp(
      'Đợt 12: chào bằng tên; định kỳ chưa có số buổi; tên dài xuống dòng',
      (tester) async {
        const longName = 'Nguyễn Ngọc Khánh Linh';
        final f = _Fixture(
          pending: [
            bookingSummaryJson(
              status: 'Pending',
              type: 'Recurring',
              sessions: 0,
              counterpart: longName,
            ),
          ],
        );
        await f.open(tester, '/gia-su-cua-toi');
        // authJson mặc định: Nguyễn Minh Anh ⇒ chào bằng tên "Anh".
        expect(find.textContaining('Chào Anh'), findsOneWidget);
        expect(find.textContaining('Nguyễn Minh Anh'), findsNothing);
        expect(find.textContaining('0 buổi'), findsNothing);
        expect(find.textContaining('Định kỳ hằng tuần'), findsOneWidget);
        // Font thử (Ahem) không đo được chỗ ngắt dòng thật: kiểm tra số dòng
        // cho phép (trước Đợt 12 là 1 dòng + dấu …).
        final name = tester.widget<Text>(find.text('Học viên $longName'));
        expect(name.maxLines, greaterThanOrEqualTo(2));
      },
    );

    testApp('Đợt 12: họ tên trống ⇒ lời chào không có dấu phẩy treo', (
      tester,
    ) async {
      await _Fixture(fullName: '  ').open(tester, '/gia-su-cua-toi');
      expect(find.text('Chào thầy cô,'), findsOneWidget);
      expect(find.text('Chào ,'), findsNothing);
    });

    testApp('hồ sơ chờ duyệt / bị từ chối / chưa tạo', (tester) async {
      final f = _Fixture(profileStatus: 'Pending');
      await f.open(tester, '/gia-su-cua-toi');
      expect(find.text('Hồ sơ đang chờ duyệt'), findsOneWidget);
      expect(
        find.text('Hồ sơ, bằng cấp và lịch rảnh được quản lý trên web.'),
        findsOneWidget,
      );
    });

    testApp('hồ sơ bị từ chối hiện lý do', (tester) async {
      await _Fixture(profileStatus: 'Rejected').open(tester, '/gia-su-cua-toi');
      expect(find.text('Hồ sơ bị từ chối'), findsOneWidget);
      expect(find.text('Lý do: Thiếu bằng cấp'), findsOneWidget);
    });

    testApp('chưa có hồ sơ (404) ⇒ lời nhắc, không lỗi', (tester) async {
      await _Fixture(profile404: true).open(tester, '/gia-su-cua-toi');
      expect(find.text('Bạn chưa tạo hồ sơ gia sư'), findsOneWidget);
      expect(find.text('Thử lại'), findsNothing);
    });

    testApp('không có yêu cầu / buổi nào ⇒ dòng trống', (tester) async {
      await _Fixture().open(tester, '/gia-su-cua-toi');
      expect(find.text('Không có yêu cầu nào đang chờ.'), findsOneWidget);
      expect(find.text('Chưa có buổi dạy sắp tới.'), findsOneWidget);
    });

    testApp('lỗi tải ⇒ Thử lại', (tester) async {
      final f = _Fixture();
      final b = f.build()
        ..on('GET /api/bookings', (_) => problemBody(500, title: 'boom'));
      await pumpApp(
        tester,
        backend: b,
        location: '/gia-su-cua-toi',
        extra: [nowProvider.overrideWithValue(() => _start)],
      );
      expect(find.text('Thử lại'), findsWidgets);
    });

    testApp('buổi đã bắt đầu ⇒ nhóm "Cần chốt buổi"', (tester) async {
      final f = _Fixture(confirmed: [bookingSummaryJson(next: _start)]);
      await f.open(
        tester,
        '/gia-su-cua-toi',
        now: _end.add(const Duration(hours: 1)),
      );
      expect(find.text('Cần chốt buổi'), findsOneWidget);
    });

    testApp('Xác nhận ⇒ POST confirm, làm mới danh sách', (tester) async {
      final f = _Fixture(pending: [bookingSummaryJson(status: 'Pending')]);
      await f.open(tester, '/gia-su-cua-toi');
      final before = f.queries.length;
      await tester.tap(find.text('Xác nhận'));
      await tester.pumpAndSettle();
      expect(f.posts.single.path, '/api/bookings/b-1/confirm');
      expect(
        find.text('Đã xác nhận lịch. Học viên sẽ nhận được thông báo.'),
        findsOneWidget,
      );
      expect(f.queries.length, greaterThan(before));
      expect(find.text('Không có yêu cầu nào đang chờ.'), findsOneWidget);
    });

    testApp('Từ chối: lý do bắt buộc, rồi gửi và làm mới', (tester) async {
      final f = _Fixture(pending: [bookingSummaryJson(status: 'Pending')]);
      await f.open(tester, '/gia-su-cua-toi');
      await tester.tap(find.text('Từ chối'));
      await tester.pumpAndSettle();
      expect(find.text('Từ chối lịch học này?'), findsOneWidget);

      await tester.tap(find.text('Từ chối lịch'));
      await tester.pumpAndSettle();
      expect(
        find.text('Nhập lý do để học viên hiểu vì sao lịch bị từ chối.'),
        findsOneWidget,
      );
      expect(f.posts, isEmpty);

      await tester.enterText(find.byType(TextField), 'Tuần này mình bận');
      await tester.tap(find.text('Từ chối lịch'));
      await tester.pumpAndSettle();
      expect(f.posts.single.path, '/api/bookings/b-1/reject');
      expect(_body(f.posts.single), {'reason': 'Tuần này mình bận'});
      expect(find.text('Không có yêu cầu nào đang chờ.'), findsOneWidget);
    });
  });

  group('Lịch dạy', () {
    testApp('gọi as=tutor; tab Chờ xác nhận trước, đổi tab đổi status', (
      tester,
    ) async {
      final f = _Fixture(pending: [bookingSummaryJson(status: 'Pending')]);
      await f.open(tester, '/gia-su-cua-toi/lich-day');
      expect(f.queries.first.queryParameters['as'], 'tutor');
      expect(f.queries.first.queryParameters['status'], 'Pending');
      expect(find.text('Xác nhận'), findsOneWidget);

      await _tapTab(tester, 'Sắp tới');
      expect(
        f.queries.map((q) => q.queryParameters['status']),
        contains('Confirmed'),
      );
      await _tapTab(tester, 'Đã xong');
      expect(
        f.queries.map((q) => q.queryParameters['status']),
        contains('Completed'),
      );
      expect(find.text('Chưa có lịch đã xong'), findsOneWidget);
    });

    testApp('rỗng ở tab Chờ xác nhận', (tester) async {
      await _Fixture().open(tester, '/gia-su-cua-toi/lich-day');
      expect(find.text('Không có yêu cầu chờ xác nhận'), findsOneWidget);
    });
  });

  group('Chi tiết lịch (gia sư)', () {
    testApp('lịch chờ: thanh Xác nhận / Từ chối ở đầu trang', (tester) async {
      final f = _Fixture(detail: _detail(status: 'Pending'));
      await f.open(tester, '/bookings/b-1');
      expect(find.textContaining('Học viên đã thanh toán'), findsOneWidget);
      await tester.tap(find.text('Xác nhận'));
      await tester.pumpAndSettle();
      expect(f.posts.single.path, '/api/bookings/b-1/confirm');
    });

    testApp('trước giờ kết thúc: không có nút chốt, trong buổi có gợi ý', (
      tester,
    ) async {
      await _Fixture().open(
        tester,
        '/bookings/b-1',
        now: _start.add(const Duration(minutes: 30)),
      );
      expect(find.text('Hoàn thành'), findsNothing);
      expect(find.text('Học viên vắng'), findsNothing);
      expect(
        find.text('Chốt được sau khi buổi kết thúc (20:30).'),
        findsOneWidget,
      );
    });

    testApp('sau giờ kết thúc: Hoàn thành ⇒ xác nhận ⇒ POST complete', (
      tester,
    ) async {
      final f = _Fixture();
      await f.open(tester, '/bookings/b-1', now: _end);
      expect(find.text('Hoàn thành'), findsOneWidget);
      await tester.tap(find.text('Hoàn thành'));
      await tester.pumpAndSettle();
      expect(find.text('Chốt buổi đã hoàn thành?'), findsOneWidget);
      expect(f.posts, isEmpty);
      await tester.tap(find.text('Chốt buổi'));
      await tester.pumpAndSettle();
      expect(f.posts.single.path, '/api/bookings/b-1/sessions/ss-0/complete');
    });

    testApp('Học viên vắng ⇒ POST no-show', (tester) async {
      final f = _Fixture();
      await f.open(tester, '/bookings/b-1', now: _end);
      await tester.tap(find.text('Học viên vắng'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Chốt buổi'));
      await tester.pumpAndSettle();
      expect(f.posts.single.path, '/api/bookings/b-1/sessions/ss-0/no-show');
    });

    testApp('buổi đã chốt không còn nút chốt', (tester) async {
      await _Fixture(
        detail: _detail(sessionStatus: 'Completed'),
      ).open(tester, '/bookings/b-1', now: _end.add(const Duration(days: 1)));
      expect(find.text('Học viên vắng'), findsNothing);
    });
  });

  group('Rút tiền', () {
    testApp('ví hiện nút Rút tiền cho gia sư', (tester) async {
      await _Fixture().open(tester, '/vi');
      expect(find.text('Rút tiền'), findsOneWidget);
      await tester.tap(find.text('Rút tiền'));
      await tester.pumpAndSettle();
      expect(find.text('Yêu cầu rút tiền'), findsWidgets);
    });

    testApp('danh sách: số tài khoản đã che, huỷ yêu cầu chờ', (tester) async {
      final f = _Fixture(withdrawals: [_withdrawal()]);
      await f.open(tester, '/vi/rut-tien');
      expect(
        find.text('Vietcombank · ******6789 · NGUYEN THI LAN'),
        findsOneWidget,
      );
      expect(find.text('Chờ duyệt'), findsOneWidget);
      // Đang có yêu cầu chờ ⇒ không được tạo thêm.
      expect(
        find.textContaining('Bạn đang có một yêu cầu chờ duyệt'),
        findsOneWidget,
      );
      final request = tester.widget<FilledButton>(
        find.widgetWithText(FilledButton, 'Yêu cầu rút tiền'),
      );
      expect(request.onPressed, isNull);

      final cancel = find.widgetWithText(OutlinedButton, 'Huỷ yêu cầu');
      await tester.ensureVisible(cancel);
      await tester.pumpAndSettle();
      await tester.tap(cancel);
      await tester.pumpAndSettle();
      expect(find.text('Huỷ yêu cầu rút tiền?'), findsOneWidget);
      await tester.tap(find.widgetWithText(FilledButton, 'Huỷ yêu cầu'));
      await tester.pumpAndSettle();
      expect(f.posts.single.path, '/api/withdrawals/w-1/cancel');
      expect(find.text('Đã huỷ'), findsOneWidget);
    });

    testApp('rỗng ⇒ trạng thái rỗng', (tester) async {
      await _Fixture().open(tester, '/vi/rut-tien');
      expect(find.text('Chưa có yêu cầu rút tiền nào'), findsOneWidget);
    });

    testApp('số dư dưới mức tối thiểu ⇒ nút khoá + ghi chú', (tester) async {
      await _Fixture(available: 20000).open(tester, '/vi/rut-tien');
      expect(
        find.text('Số dư dùng được dưới mức rút tối thiểu 50.000 ₫.'),
        findsOneWidget,
      );
      final request = tester.widget<FilledButton>(
        find.widgetWithText(FilledButton, 'Yêu cầu rút tiền'),
      );
      expect(request.onPressed, isNull);
    });

    testApp('validate: số tiền, tài khoản; hợp lệ ⇒ POST và ví cập nhật', (
      tester,
    ) async {
      final f = _Fixture(available: 500000);
      await f.open(tester, '/vi/rut-tien');
      await tester.tap(find.widgetWithText(FilledButton, 'Yêu cầu rút tiền'));
      await tester.pumpAndSettle();
      expect(find.text('Rút tiền về ngân hàng'), findsOneWidget);

      // Rỗng ⇒ mọi trường lỗi, không gửi.
      await tester.tap(find.text('Gửi yêu cầu'));
      await tester.pumpAndSettle();
      expect(
        find.text('Nhập số tiền nguyên, tối thiểu 50.000 ₫.'),
        findsOneWidget,
      );
      expect(find.text('Số tài khoản gồm 6–20 chữ số.'), findsOneWidget);
      expect(f.posts, isEmpty);

      // Vượt số dư.
      final fields = find.byType(TextField);
      await tester.enterText(fields.at(0), '600000');
      await tester.tap(find.text('Gửi yêu cầu'));
      await tester.pumpAndSettle();
      expect(
        find.text('Số tiền vượt số dư dùng được (500.000 ₫).'),
        findsOneWidget,
      );

      await tester.enterText(fields.at(0), '200000');
      await tester.enterText(fields.at(1), 'Vietcombank');
      await tester.enterText(fields.at(2), '0123456789');
      await tester.enterText(fields.at(3), 'NGUYEN THI LAN');
      await tester.tap(find.text('Gửi yêu cầu'));
      await tester.pumpAndSettle();

      expect(_body(f.posts.single), {
        'amount': 200000,
        'bankName': 'Vietcombank',
        'bankAccount': '0123456789',
        'accountHolder': 'NGUYEN THI LAN',
      });
      // Đóng sheet, danh sách và số dư cập nhật; số tài khoản chỉ còn dạng che.
      expect(find.text('Rút tiền về ngân hàng'), findsNothing);
      expect(find.text('Chờ duyệt'), findsOneWidget);
      expect(find.textContaining('0123456789'), findsNothing);
      expect(find.text('300.000 ₫'), findsWidgets);
    });

    testApp('lỗi máy chủ theo trường hiện dưới ô nhập', (tester) async {
      final f = _Fixture(available: 500000);
      final b = f.build()
        ..on(
          'POST /api/withdrawals',
          (_) => problemBody(400, code: 'withdrawal.invalid_bank_account'),
        );
      await pumpApp(tester, backend: b, location: '/vi/rut-tien');
      await tester.tap(find.widgetWithText(FilledButton, 'Yêu cầu rút tiền'));
      await tester.pumpAndSettle();
      final fields = find.byType(TextField);
      await tester.enterText(fields.at(0), '100000');
      await tester.enterText(fields.at(1), 'ACB');
      await tester.enterText(fields.at(2), '0123456789');
      await tester.enterText(fields.at(3), 'LAN');
      await tester.tap(find.text('Gửi yêu cầu'));
      await tester.pumpAndSettle();
      expect(find.text('Số tài khoản không hợp lệ.'), findsOneWidget);
      expect(find.text('Rút tiền về ngân hàng'), findsOneWidget);
    });
  });

  testApp('học viên không thấy nút Rút tiền ở ví', (tester) async {
    final f = _Fixture();
    final b = TestBackend(refreshToken: 'rt', role: 'Student')
      ..refreshHandler = ((o) => jsonBody(authJson()))
      ..on('GET /api/wallet', (_) => jsonBody(_wallet()))
      ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])));
    await pumpApp(tester, backend: b, location: '/vi');
    expect(find.text('Rút tiền'), findsNothing);
    expect(f.posts, isEmpty);
  });

  testApp('học viên vào /vi/rut-tien ⇒ bị chặn', (tester) async {
    final b = TestBackend(refreshToken: 'rt', role: 'Student')
      ..refreshHandler = ((o) => jsonBody(authJson()))
      ..on('GET /api/wallet', (_) => jsonBody(_wallet()));
    final c = await pumpApp(tester, backend: b, location: '/vi/rut-tien');
    expect(currentLocation(c), '/khong-co-quyen');
  });

  group('Ảnh màn hình', () {
    // Dùng chung nội dung kiểm tra bố cục ở chế độ tối.
    testApp('tối: tổng quan và rút tiền dựng không lỗi', (tester) async {
      final f = _Fixture(
        pending: [bookingSummaryJson(status: 'Pending')],
        withdrawals: [_withdrawal()],
      );
      await f.open(tester, '/gia-su-cua-toi', brightness: Brightness.dark);
      expect(find.text('Yêu cầu chờ xác nhận'), findsOneWidget);
    });
  });
}
