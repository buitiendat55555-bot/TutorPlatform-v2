import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/tutor_card.dart';
import 'package:tutorplatform/l10n/generated/app_strings_vi.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

// 08:00 VN ngày 10/11/2030 (01:00Z).
final _now = DateTime.utc(2030, 11, 10, 1);

TestBackend _backend({DateTime? next, String? avatar}) => TestBackend()
  ..on(
    'GET /api/catalog/subjects',
    (_) => jsonBody([subjectJson('s-toan', 'Toán', 'toan')]),
  )
  ..on(
    'GET /api/catalog/grade-levels',
    (_) => jsonBody([gradeJson('g-thpt', 'THPT', 'thpt', 3)]),
  )
  ..on(
    'GET /api/tutors',
    (_) => jsonBody(
      paged([tutorSummaryJson(nextAvailableAt: next, avatarUrl: avatar)]),
    ),
  )
  ..on(
    'GET /api/tutors/t-1',
    (_) => jsonBody(tutorDetailJson(nextAvailableAt: next)),
  )
  ..on(
    'GET /api/tutors/t-1/reviews',
    (_) => jsonBody(paged(<Map<String, Object?>>[])),
  );

void main() {
  setUpAll(() => initializeDateFormatting('vi'));

  group('formatNextAvailable (giờ VN)', () {
    final s = AppStringsVi();
    test('hôm nay / ngày mai / ngày khác', () {
      // 12:00Z = 19:00 VN.
      expect(
        formatNextAvailable(DateTime.utc(2030, 11, 10, 12), s, now: _now),
        'Trống hôm nay 19:00',
      );
      expect(
        formatNextAvailable(DateTime.utc(2030, 11, 11, 1, 30), s, now: _now),
        'Trống ngày mai 08:30',
      );
      expect(
        formatNextAvailable(DateTime.utc(2030, 11, 14, 12), s, now: _now),
        'Trống 14/11 19:00',
      );
    });

    test('qua nửa đêm giờ VN tính sang ngày mai dù UTC vẫn cùng ngày', () {
      // 20:00Z ngày 10 = 03:00 VN ngày 11.
      expect(
        formatNextAvailable(DateTime.utc(2030, 11, 10, 20), s, now: _now),
        'Trống ngày mai 03:00',
      );
    });
  });

  group('Thẻ gia sư và hồ sơ', () {
    final extra = [nowProvider.overrideWithValue(() => _now)];

    testWidgets('thẻ hiện "Trống hôm nay 19:00" khi có nextAvailableAt', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _backend(next: DateTime.utc(2030, 11, 10, 12)),
        extra: extra,
      );
      // Đợt 11: gia sư nổi bật nằm dưới thẻ trợ giảng và lối tắt.
      await tester.scrollUntilVisible(
        find.text('Trống hôm nay 19:00'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Trống hôm nay 19:00'), findsOneWidget);
    });

    testWidgets('thẻ ẩn dòng giờ trống khi nextAvailableAt là null', (
      tester,
    ) async {
      await pumpApp(tester, backend: _backend(), extra: extra);
      await tester.scrollUntilVisible(
        find.byType(TutorCard),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.byType(TutorCard), findsOneWidget);
      expect(find.textContaining('Trống'), findsNothing);
    });

    testWidgets(
      'chạm thẻ ⇒ hồ sơ hiện giờ trống (lấy từ hồ sơ, không qua extra)',
      (tester) async {
        await pumpApp(
          tester,
          backend: _backend(next: DateTime.utc(2030, 11, 11, 1, 30)),
          extra: extra,
          location: '/tim-gia-su',
        );
        await tester.tap(find.byType(TutorCard));
        await tester.pumpAndSettle();
        expect(find.text('Trống ngày mai 08:30'), findsOneWidget);
      },
    );

    testWidgets('hồ sơ không có nextAvailableAt ⇒ ẩn giờ trống', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _backend(),
        extra: extra,
        location: '/gia-su/t-1',
      );
      expect(find.textContaining('Trống'), findsNothing);
    });
  });

  group('AppAvatar', () {
    Future<void> pump(WidgetTester tester, {String? url}) => tester.pumpWidget(
      MaterialApp(
        theme: buildLightTheme(),
        home: Scaffold(body: AppAvatar(size: 72, imageUrl: url)),
      ),
    );

    testWidgets('không có ảnh ⇒ biểu tượng mặc định, không có Image', (
      tester,
    ) async {
      await pump(tester);
      expect(find.byType(Image), findsNothing);
      expect(find.byIcon(AppIcons.user), findsOneWidget);
    });

    testWidgets('có avatarUrl ⇒ tải ảnh từ base URL + đường dẫn tương đối', (
      tester,
    ) async {
      await pump(tester, url: '/api/tutors/t-1/avatar?v=3');
      final image = tester.widget<Image>(find.byType(Image));
      final provider = image.image;
      expect(provider, isA<ResizeImage>());
      final network = (provider as ResizeImage).imageProvider as NetworkImage;
      expect(network.url, endsWith('/api/tutors/t-1/avatar?v=3'));
      expect(network.url, startsWith('http'));
    });

    testWidgets('ảnh lỗi ⇒ rơi về biểu tượng mặc định', (tester) async {
      await pump(tester, url: '/api/tutors/t-1/avatar?v=3');
      // Trong flutter test mọi request HTTP trả 400 ⇒ errorBuilder.
      await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 200)),
      );
      await tester.pump();
      expect(find.byIcon(AppIcons.user), findsOneWidget);
    });
  });
}
