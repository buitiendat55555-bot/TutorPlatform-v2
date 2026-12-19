import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/features/auth/presentation/login_screen.dart';
import 'package:tutorplatform/features/tutors/presentation/search_screen.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

TestBackend _backend({
  List<Map<String, Object?>>? tutors,
  void Function(RequestOptions)? onSearch,
}) {
  final b = TestBackend()
    ..on(
      'GET /api/catalog/subjects',
      (_) => jsonBody([
        subjectJson('s-toan', 'Toán', 'toan'),
        subjectJson('s-ly', 'Vật lý', 'vat-ly'),
      ]),
    )
    ..on(
      'GET /api/catalog/grade-levels',
      (_) => jsonBody([gradeJson('g-thpt', 'THPT', 'thpt', 3)]),
    )
    ..on('GET /api/tutors', (o) {
      onSearch?.call(o);
      return jsonBody(paged(tutors ?? [tutorSummaryJson()]));
    });
  return b;
}

/// Danh sách cuộn dọc đầu tiên (bỏ qua dải chip cuộn ngang).
Finder _pageScrollable() => find
    .byWidgetPredicate((w) => w is Scrollable && w.axis == Axis.vertical)
    .first;

Future<void> _scrollTo(WidgetTester tester, Finder target) async {
  await tester.scrollUntilVisible(target, 300, scrollable: _pageScrollable());
  // Phần tử có thể nằm trong vùng đệm, sau thanh điều hướng dưới.
  await tester.ensureVisible(target);
  await tester.pumpAndSettle();
}

void main() {
  group('Khám phá', () {
    testWidgets('hiện chip môn học và gia sư nổi bật (sort=rating, 4 gia sư)', (
      tester,
    ) async {
      final queries = <Map<String, dynamic>>[];
      await pumpApp(
        tester,
        backend: _backend(onSearch: (o) => queries.add(o.queryParameters)),
      );

      expect(find.text('Toán'), findsWidgets);
      expect(find.text('Vật lý'), findsOneWidget);
      // Khách thấy lời mời đăng nhập (ngay dưới dải đầu).
      expect(find.text('Đăng nhập'), findsOneWidget);
      // Đợt 11: gia sư nổi bật nằm dưới thẻ trợ giảng và lối tắt.
      await _scrollTo(tester, find.text('Nguyễn Thị Hoa'));
      expect(find.text('Nguyễn Thị Hoa'), findsOneWidget);
      expect(queries.single['sort'], 'rating');
      expect(queries.single['pageSize'], 4);
    });

    testWidgets('lỗi tải gia sư nổi bật ⇒ nút Thử lại', (tester) async {
      var fail = true;
      final b = _backend()
        ..on(
          'GET /api/tutors',
          (_) => fail
              ? problemBody(500, title: 'boom')
              : jsonBody(paged([tutorSummaryJson()])),
        );
      await pumpApp(tester, backend: b);
      await _scrollTo(tester, find.text('Thử lại'));

      fail = false;
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      await _scrollTo(tester, find.byType(TutorCard));
      expect(find.byType(TutorCard), findsOneWidget);
    });

    testWidgets('bấm chip môn ⇒ sang tìm kiếm với subjectId', (tester) async {
      final queries = <Map<String, dynamic>>[];
      await pumpApp(
        tester,
        backend: _backend(onSearch: (o) => queries.add(o.queryParameters)),
      );
      await tester.tap(find.text('Vật lý'));
      await tester.pumpAndSettle();

      expect(find.byType(SearchScreen), findsOneWidget);
      expect(queries.last['subjectId'], 's-ly');
    });
  });

  group('Tìm gia sư', () {
    testWidgets('gửi từ khoá và bộ lọc đúng tham số, đổi lọc về trang 1', (
      tester,
    ) async {
      final queries = <Map<String, dynamic>>[];
      await pumpApp(
        tester,
        backend: _backend(onSearch: (o) => queries.add(o.queryParameters)),
        location: '/tim-gia-su',
      );
      expect(queries.last['page'], 1);
      expect(queries.last.containsKey('mode'), isFalse);

      await tester.enterText(find.byType(TextField), 'hoa');
      await tester.testTextInput.receiveAction(TextInputAction.search);
      await tester.pumpAndSettle();
      expect(queries.last['q'], 'hoa');

      await tester.tap(find.text('Bộ lọc'));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Online'),
        200,
        scrollable: find.descendant(
          of: find.byType(BottomSheet),
          matching: find.byType(Scrollable),
        ),
      );
      await tester.tap(find.text('Online'));
      await tester.tap(find.text('Áp dụng'));
      await tester.pumpAndSettle();

      expect(queries.last['mode'], 'Online');
      expect(queries.last['q'], 'hoa');
      expect(queries.last['page'], 1);
      // Nút hiện số bộ lọc đang bật.
      expect(find.text('Bộ lọc · 1'), findsOneWidget);
    });

    testWidgets('rỗng ⇒ thông điệp + Xoá bộ lọc quay về danh sách', (
      tester,
    ) async {
      var empty = true;
      final b = _backend()
        ..on(
          'GET /api/tutors',
          (_) => jsonBody(
            paged(empty ? [] : [tutorSummaryJson(name: 'Trần Văn Bình')]),
          ),
        );
      await pumpApp(tester, backend: b, location: '/tim-gia-su?q=zzz');

      expect(find.text('Không có gia sư khớp'), findsOneWidget);
      empty = false;
      await tester.tap(find.widgetWithText(FilledButton, 'Xoá bộ lọc'));
      await tester.pumpAndSettle();
      expect(find.text('Trần Văn Bình'), findsOneWidget);
    });

    testWidgets('lỗi ⇒ Thử lại tải lại', (tester) async {
      var fail = true;
      final b = _backend()
        ..on(
          'GET /api/tutors',
          (_) => fail
              ? problemBody(503, title: 'busy')
              : jsonBody(paged([tutorSummaryJson()])),
        );
      await pumpApp(tester, backend: b, location: '/tim-gia-su');
      expect(find.text('Không tải được dữ liệu'), findsOneWidget);

      fail = false;
      await tester.tap(find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(find.byType(TutorCard), findsOneWidget);
    });

    testWidgets('đang tải ⇒ khung xương', (tester) async {
      final gate = Completer<ResponseBody>();
      final b = _backend()..on('GET /api/tutors', (_) => gate.future);
      await pumpApp(tester, backend: b, location: '/tim-gia-su');
      expect(find.byType(TutorCardSkeleton), findsWidgets);
      gate.complete(jsonBody(paged([tutorSummaryJson()])));
      await tester.pumpAndSettle();
      expect(find.byType(TutorCardSkeleton), findsNothing);
    });

    testWidgets('cuộn tới cuối ⇒ tải trang sau', (tester) async {
      final pages = <int>[];
      final b = _backend()
        ..on('GET /api/tutors', (o) {
          final page = o.queryParameters['page'] as int;
          if (o.queryParameters['pageSize'] == 10) pages.add(page);
          return jsonBody(
            paged(
              [
                for (var i = 0; i < 10; i++)
                  tutorSummaryJson(id: 't-$page-$i', name: 'Gia sư $page-$i'),
              ],
              page: page,
              totalCount: 20,
            ),
          );
        });
      await pumpApp(tester, backend: b, location: '/tim-gia-su');
      expect(pages, [1]);

      await tester.drag(find.byType(ListView).last, const Offset(0, -3000));
      await tester.pumpAndSettle();
      expect(pages, [1, 2]);
    });
  });

  group('Hồ sơ gia sư', () {
    TestBackend profile({String? bio, String? video, int reviewTotal = 7}) =>
        _backend()
          ..on(
            'GET /api/tutors/t-1',
            (_) => jsonBody(tutorDetailJson(bio: bio, video: video)),
          )
          ..on('GET /api/tutors/t-1/reviews', (o) {
            final page = o.queryParameters['page'] as int;
            return jsonBody(
              paged(
                [for (var i = 0; i < 5; i++) reviewJson(page * 10 + i)],
                page: page,
                pageSize: 5,
                totalCount: reviewTotal,
              ),
            );
          });

    testWidgets('hiện môn, lịch rảnh theo giờ VN, đánh giá phân trang', (
      tester,
    ) async {
      await pumpApp(tester, backend: profile(), location: '/gia-su/t-1');

      expect(find.text('Nguyễn Thị Hoa'), findsOneWidget);
      expect(find.text('Toán · THPT'), findsOneWidget);
      expect(find.text('Vật lý · THCS'), findsOneWidget);
      await _scrollTo(tester, find.text('Thứ hai'));
      expect(find.text('18:00–21:00'), findsOneWidget);
      expect(find.text('08:00–11:30'), findsOneWidget);
      // Đánh giá nằm dưới màn đầu (khối đầu hồ sơ cao hơn sau nâng cấp UI).
      await _scrollTo(tester, find.text('Dạy rất dễ hiểu #10'));
      expect(find.text('Dạy rất dễ hiểu #10'), findsOneWidget);

      await _scrollTo(tester, find.text('Xem thêm đánh giá'));
      await tester.tap(find.text('Xem thêm đánh giá'));
      await tester.pumpAndSettle();
      await _scrollTo(tester, find.text('Dạy rất dễ hiểu #24'));
      expect(find.text('Dạy rất dễ hiểu #20'), findsOneWidget);
      expect(find.text('Xem thêm đánh giá'), findsNothing);
    });

    testWidgets('Đợt 12: Giới thiệu nằm sát dưới nút Nhắn tin', (tester) async {
      await pumpApp(tester, backend: profile(), location: '/gia-su/t-1');
      final chat = tester.getRect(find.text('Nhắn tin'));
      final about = tester.getRect(find.text('Giới thiệu'));
      // Trước Đợt 12: khoảng trống ~70 dp (lề dưới đầu trang + xxl).
      expect(about.top - chat.bottom, lessThan(48));
    });

    testWidgets('bio chứa <script> hiển thị nguyên chữ', (tester) async {
      await pumpApp(
        tester,
        backend: profile(bio: '<script>alert(1)</script> Xin chào'),
        location: '/gia-su/t-1',
      );
      expect(find.text('<script>alert(1)</script> Xin chào'), findsOneWidget);
    });

    testWidgets('404 ⇒ màn không tìm thấy gia sư', (tester) async {
      final b = _backend()
        ..on('GET /api/tutors/zzz', (_) => problemBody(404, title: 'nf'));
      await pumpApp(tester, backend: b, location: '/gia-su/zzz');
      expect(find.text('Không tìm thấy gia sư'), findsOneWidget);
      expect(find.text('Về trang tìm gia sư'), findsOneWidget);
    });

    testWidgets('video lạ không có nút mở; video YouTube mở ngoài app', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: profile(video: 'https://evil.example/x'),
        location: '/gia-su/t-1',
      );
      await _scrollTo(tester, find.text('Đánh giá').first);
      expect(find.text('Xem video'), findsNothing);
    });

    testWidgets('video YouTube hợp lệ ⇒ mở bằng url_launcher giả', (
      tester,
    ) async {
      final opened = <Uri>[];
      await pumpApp(
        tester,
        backend: profile(video: 'https://youtu.be/dQw4w9WgXcQ'),
        location: '/gia-su/t-1',
        extra: [
          urlOpenerProvider.overrideWithValue((uri) async {
            opened.add(uri);
            return true;
          }),
        ],
      );
      await _scrollTo(tester, find.text('Xem video'));
      await tester.tap(find.text('Xem video'));
      await tester.pump();
      expect(
        opened.single.toString(),
        'https://www.youtube.com/watch?v=dQw4w9WgXcQ',
      );
    });

    testWidgets('khách bấm Đặt lịch ⇒ /dang-nhap?next=/dat-lich/:id', (
      tester,
    ) async {
      await pumpApp(tester, backend: profile(), location: '/gia-su/t-1');
      await tester.tap(find.widgetWithText(FilledButton, 'Đặt lịch'));
      await tester.pumpAndSettle();
      expect(find.byType(LoginScreen), findsOneWidget);
    });
  });
}
