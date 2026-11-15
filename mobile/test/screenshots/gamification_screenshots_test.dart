@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh màn Thành tích (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/gamification';

TestBackend _backend() => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on(
    'GET /api/gamification/me',
    (_) => jsonBody({
      'totalXp': 340,
      'level': 3,
      'xpIntoLevel': 40,
      'xpForNextLevel': 160,
      'badges': [
        {
          'code': 'first-session',
          'name': 'Buổi học đầu tiên',
          'description': 'Hoàn thành buổi học đầu tiên.',
          'earned': true,
          'awardedAt': '2030-01-05T10:00:00Z',
        },
        {
          'code': 'reviewer',
          'name': 'Người góp ý',
          'description': 'Viết 3 đánh giá sau buổi học.',
          'earned': false,
          'awardedAt': null,
        },
        {
          'code': 'homework',
          'name': 'Chăm bài tập',
          'description': 'Nộp 5 bài tập đúng hạn.',
          'earned': true,
          'awardedAt': '2030-01-06T10:00:00Z',
        },
        {
          'code': 'regular',
          'name': 'Học đều tay',
          'description': 'Hoàn thành 10 buổi học.',
          'earned': false,
          'awardedAt': null,
        },
      ],
      'recent': [
        {
          'kind': 'SessionCompleted',
          'points': 50,
          'createdAt': '2030-01-05T10:00:00Z',
        },
        {
          'kind': 'AssignmentGraded',
          'points': 30,
          'createdAt': '2030-01-04T10:00:00Z',
        },
        {
          'kind': 'ReviewGiven',
          'points': 20,
          'createdAt': '2030-01-03T10:00:00Z',
        },
      ],
    }),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';

    testApp('thanh-tich $suffix', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/thanh-tich',
        brightness: dark ? Brightness.dark : Brightness.light,
      );
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/mobile-$suffix.png'),
      );
    });
  }
}
