@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh màn Khám phá / Tìm gia sư / Hồ sơ gia sư (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

TestBackend _backend() {
  final tutors = [
    tutorSummaryJson(
      subjects: [
        tutorSubjectJson(),
        tutorSubjectJson(
          subjectId: 's-ly',
          subject: 'Vật lý',
          gradeId: 'g-thcs',
          grade: 'THCS',
        ),
      ],
    ),
    tutorSummaryJson(
      id: 't-2',
      name: 'Trần Quốc Bảo',
      hourlyRate: 180000,
      rating: 4.5,
      reviews: 5,
      mode: 'Online',
      area: null,
      subjects: [tutorSubjectJson(subjectId: 's-anh', subject: 'Tiếng Anh')],
    ),
    tutorSummaryJson(
      id: 't-3',
      name: 'Lê Thu Trang',
      hourlyRate: 320000,
      reviews: 0,
      mode: 'Offline',
      subjects: [
        tutorSubjectJson(
          subjectId: 's-van',
          subject: 'Ngữ văn',
          gradeId: 'g-thcs',
          grade: 'THCS',
        ),
      ],
    ),
  ];
  return TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on(
      'GET /api/catalog/subjects',
      (_) => jsonBody([
        subjectJson('s-toan', 'Toán', 'toan'),
        subjectJson('s-ly', 'Vật lý', 'vat-ly'),
        subjectJson('s-anh', 'Tiếng Anh', 'tieng-anh'),
        subjectJson('s-van', 'Ngữ văn', 'ngu-van'),
      ]),
    )
    ..on(
      'GET /api/catalog/grade-levels',
      (_) => jsonBody([
        gradeJson('g-thcs', 'THCS', 'thcs', 2),
        gradeJson('g-thpt', 'THPT', 'thpt', 3),
      ]),
    )
    ..on('GET /api/tutors', (_) => jsonBody(paged(tutors, totalCount: 3)))
    ..on(
      'GET /api/tutors/t-1',
      (_) => jsonBody(tutorDetailJson(video: 'https://youtu.be/dQw4w9WgXcQ')),
    )
    ..on(
      'GET /api/tutors/t-1/reviews',
      (_) => jsonBody(
        paged([
          reviewJson(1),
          reviewJson(2, comment: 'Cô giảng chậm, kiên nhẫn.'),
        ], pageSize: 5),
      ),
    );
}

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(
      WidgetTester tester,
      String name, {
      String? location,
      Future<void> Function()? before,
    }) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: location,
        brightness: brightness,
      );
      await before?.call();
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/$name-$suffix.png'),
      );
    }

    testWidgets('kham-pha $suffix', (tester) async {
      await shot(tester, 'kham-pha');
    });

    testWidgets('tim-gia-su $suffix', (tester) async {
      await shot(tester, 'tim-gia-su', location: '/tim-gia-su');
    });

    testWidgets('bo-loc $suffix', (tester) async {
      await shot(
        tester,
        'bo-loc',
        location: '/tim-gia-su',
        before: () async {
          await tester.tap(find.text('Bộ lọc'));
          await tester.pumpAndSettle();
        },
      );
    });

    testWidgets('ho-so-gia-su $suffix', (tester) async {
      await shot(tester, 'ho-so-gia-su', location: '/gia-su/t-1');
    });
  }
}
