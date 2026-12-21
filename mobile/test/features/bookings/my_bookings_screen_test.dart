import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Trước giờ học 2030-01-07 12:00Z một ngày.
final _now = DateTime.utc(2030, 1, 6, 12);

TestBackend _backend({
  Map<String, List<Map<String, Object?>>> byStatus = const {},
  List<RequestOptions>? queries,
  bool fail = false,
}) {
  return TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on('GET /api/bookings', (o) {
      queries?.add(o);
      if (fail) return problemBody(500, title: 'boom');
      final status = o.queryParameters['status']! as String;
      return jsonBody(paged(byStatus[status] ?? const []));
    });
}

Future<void> _open(WidgetTester tester, TestBackend b) async {
  await pumpApp(
    tester,
    backend: b,
    location: '/hoc-vien/lich-hoc',
    extra: [nowProvider.overrideWithValue(() => _now)],
  );
}

/// Font thử nghiệm (Ahem) rộng hơn font thật nên tab có thể nằm ngoài khung.
Future<void> _tapTab(WidgetTester tester, String label) async {
  final tab = find.widgetWithText(Tab, label);
  await tester.ensureVisible(tab);
  await tester.pumpAndSettle();
  await tester.tap(tab);
  await tester.pumpAndSettle();
}

void main() {
  group('Lịch học (4 tab)', () {
    testApp('mỗi tab gọi API với đúng một status, as=student', (tester) async {
      final queries = <RequestOptions>[];
      await _open(tester, _backend(queries: queries));

      Set<String> statuses() =>
          queries.map((q) => q.queryParameters['status']! as String).toSet();

      expect(statuses(), {'Confirmed'});
      expect(queries.first.queryParameters['as'], 'student');
      expect(queries.first.queryParameters['pageSize'], 10);

      await _tapTab(tester, 'Chờ xác nhận');
      await tester.pumpAndSettle();
      expect(statuses(), containsAll(['Pending', 'AwaitingPayment']));

      await _tapTab(tester, 'Đã xong');
      await tester.pumpAndSettle();
      expect(statuses(), contains('Completed'));

      await _tapTab(tester, 'Đã huỷ');
      await tester.pumpAndSettle();
      expect(statuses(), contains('Cancelled'));

      await tester.tap(find.text('Bị từ chối'));
      await tester.pumpAndSettle();
      expect(statuses(), contains('Rejected'));
      await tester.tap(find.text('Hết hạn'));
      await tester.pumpAndSettle();
      expect(statuses(), contains('Expired'));
    });

    testApp('rỗng: có lời mời tìm gia sư ở tab Sắp tới', (tester) async {
      await _open(tester, _backend());
      expect(find.text('Chưa có buổi học sắp tới'), findsOneWidget);
      expect(find.text('Tìm gia sư'), findsOneWidget);
    });

    testApp('lỗi ⇒ Thử lại tải lại được', (tester) async {
      var fail = true;
      final b = _backend()
        ..on(
          'GET /api/bookings',
          (_) => fail
              ? problemBody(500, title: 'boom')
              : jsonBody(paged([bookingSummaryJson()])),
        );
      await _open(tester, b);
      expect(find.text('Thử lại'), findsOneWidget);
      fail = false;
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(find.text('Toán · THPT'), findsOneWidget);
    });

    testApp(
      'hiện lịch: môn, người dạy, trạng thái, tiền; "Mở lúc" khi gần giờ',
      (tester) async {
        await _open(
          tester,
          _backend(
            byStatus: {
              'Confirmed': [bookingSummaryJson()],
            },
          ),
        );
        expect(find.text('Toán · THPT'), findsOneWidget);
        expect(find.text('với Nguyễn Thị Hoa'), findsOneWidget);
        expect(find.text('Đã xác nhận'), findsOneWidget);
        expect(find.text('375.000 ₫'), findsOneWidget);
        // 12:00Z = 19:00 VN; phòng mở 15 phút trước ⇒ 18:45 VN.
        expect(find.text('Mở lúc 18:45'), findsOneWidget);
        expect(find.text('Vào lớp'), findsNothing);
      },
    );

    testApp('trong cửa sổ vào lớp ⇒ nút Vào lớp', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(
          byStatus: {
            'Confirmed': [bookingSummaryJson()],
          },
        ),
        location: '/hoc-vien/lich-hoc',
        extra: [
          nowProvider.overrideWithValue(() => DateTime.utc(2030, 1, 7, 11, 50)),
        ],
      );
      expect(find.text('Vào lớp'), findsOneWidget);
    });

    testApp('cửa sổ vào lớp lấy từ /api/config (trước 5 phút)', (tester) async {
      final b =
          _backend(
            byStatus: {
              'Confirmed': [bookingSummaryJson()],
            },
          )..on(
            'GET /api/config',
            (_) => jsonBody({
              'paymentTimeoutMinutes': 15,
              'freeCancellationHours': 24,
              'disputeWindowHours': 24,
              'classroomJoinBeforeMinutes': 5,
              'classroomJoinAfterMinutes': 30,
              'timeZone': 'Asia/Ho_Chi_Minh',
            }),
          );
      await pumpApp(
        tester,
        backend: b,
        location: '/hoc-vien/lich-hoc',
        extra: [
          // Còn 10 phút: mặc định 15 phút cho vào, cấu hình 5 thì chưa.
          nowProvider.overrideWithValue(() => DateTime.utc(2030, 1, 7, 11, 50)),
        ],
      );
      expect(find.text('Vào lớp'), findsNothing);
      expect(find.text('Mở lúc 18:55'), findsOneWidget);
    });

    testApp('hết cửa sổ tính từ nextSessionEndsAt của API, không từ 180 phút', (
      tester,
    ) async {
      final b = _backend(
        byStatus: {
          'Confirmed': [
            bookingSummaryJson(nextEnds: DateTime.utc(2030, 1, 7, 13)),
          ],
        },
      );
      await pumpApp(
        tester,
        backend: b,
        location: '/hoc-vien/lich-hoc',
        // Buổi 60 phút kết thúc 13:00Z; +30 phút = 13:30Z; 13:45Z đã quá.
        extra: [
          nowProvider.overrideWithValue(() => DateTime.utc(2030, 1, 7, 13, 45)),
        ],
      );
      expect(find.text('Vào lớp'), findsNothing);
    });

    testApp('tab Đã xong: nút đánh giá chỉ khi chưa đánh giá', (tester) async {
      await _open(
        tester,
        _backend(
          byStatus: {
            'Completed': [
              bookingSummaryJson(status: 'Completed'),
              bookingSummaryJson(
                id: 'b-2',
                status: 'Completed',
                hasReview: true,
              ),
            ],
          },
        ),
      );
      await _tapTab(tester, 'Đã xong');
      await tester.pumpAndSettle();
      expect(find.text('Viết đánh giá'), findsOneWidget);
      expect(find.text('Đã đánh giá'), findsOneWidget);
    });

    testApp('Đợt 12: lịch đã xong không ghi "Không còn buổi sắp tới"', (
      tester,
    ) async {
      await _open(
        tester,
        _backend(
          byStatus: {
            'Confirmed': [bookingSummaryJson(noNext: true)],
            'Completed': [
              bookingSummaryJson(
                id: 'b-2',
                status: 'Completed',
                type: 'Recurring',
                sessions: 2,
                noNext: true,
              ),
            ],
          },
        ),
      );
      // Lịch còn hiệu lực mà hết buổi: vẫn báo cho người học.
      expect(find.textContaining('Không còn buổi sắp tới'), findsOneWidget);
      await _tapTab(tester, 'Đã xong');
      await tester.pumpAndSettle();
      expect(find.textContaining('Không còn buổi sắp tới'), findsNothing);
      expect(find.textContaining('Online · Định kỳ hằng tuần'), findsOneWidget);
    });

    testApp('tab Chờ xác nhận: lịch giữ chỗ hiện ở đầu kèm nút Thanh toán', (
      tester,
    ) async {
      await _open(
        tester,
        _backend(
          byStatus: {
            'AwaitingPayment': [
              bookingSummaryJson(id: 'b-9', status: 'AwaitingPayment'),
            ],
            'Pending': [bookingSummaryJson(id: 'b-2', status: 'Pending')],
          },
        ),
      );
      await _tapTab(tester, 'Chờ xác nhận');
      await tester.pumpAndSettle();
      expect(find.text('Đang giữ chỗ, chờ thanh toán'), findsOneWidget);
      expect(find.text('Thanh toán'), findsOneWidget);
      expect(find.text('Chờ xác nhận'), findsWidgets);
    });
  });
}
