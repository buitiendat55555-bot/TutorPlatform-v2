@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh màn Bài tập (390x844, sáng + tối): danh sách học viên, chi tiết học
/// viên (đã nộp + AI chấm sơ bộ) và chi tiết gia sư (form chấm cuối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/bai-tap';

final _now = DateTime.utc(2030, 1, 10, 5);

Map<String, Object?> _summary(
  String id,
  String title,
  String status, {
  DateTime? due,
  double? finalScore,
  double? aiScore,
  bool submitted = false,
}) => {
  'id': id,
  'bookingId': 'b-1',
  'subjectName': 'Toán',
  'tutorName': 'Nguyễn Thị Hoa',
  'studentName': 'Nguyễn Minh Anh',
  'title': title,
  'dueAt': (due ?? DateTime.utc(2030, 1, 12, 13)).toIso8601String(),
  'status': status,
  'submittedAt': submitted ? '2030-01-09T10:00:00Z' : null,
  'aiScore': aiScore,
  'finalScore': finalScore,
  'createdAt': '2030-01-05T10:00:00Z',
};

Map<String, Object?> _detail({required bool tutor}) => {
  'id': 'a-1',
  'bookingId': 'b-1',
  'subjectName': 'Toán',
  'tutorId': tutor ? testUserId : 't-1',
  'tutorName': 'Nguyễn Thị Hoa',
  'studentId': tutor ? 's-9' : testUserId,
  'studentName': 'Nguyễn Minh Anh',
  'title': 'Luyện tập phương trình bậc hai',
  'instructions':
      'Giải các phương trình ở trang 12 và nêu rõ cách làm từng bước. '
      'Kiểm tra lại nghiệm bằng cách thế vào phương trình ban đầu.',
  'dueAt': '2030-01-12T13:00:00Z',
  'maxScore': 10,
  'status': 'Submitted',
  'submissionText':
      'Bài 1: x² - 5x + 6 = 0 có Δ = 1 nên x = 2 hoặc x = 3.\n'
      'Bài 2: 2x² + x - 3 = 0 có hai nghiệm x = 1 và x = -1,5.',
  'submittedAt': '2030-01-09T10:00:00Z',
  'aiScore': 8.5,
  'aiFeedback':
      'Các bước giải đúng và nêu đủ nghiệm. Nên thêm bước thế nghiệm để '
      'kiểm tra lại.',
  'aiGradedAt': '2030-01-09T11:00:00Z',
  'finalScore': null,
  'tutorFeedback': null,
  'gradedAt': null,
  'createdAt': '2030-01-05T10:00:00Z',
};

TestBackend _backend({required bool tutor}) =>
    TestBackend(refreshToken: 'rt', role: tutor ? 'Tutor' : null)
      ..refreshHandler = ((o) =>
          jsonBody(authJson(roles: [if (tutor) 'Tutor' else 'Student'])))
      ..on(
        'GET /api/assignments',
        (_) => jsonBody(
          paged([
            _summary('a-1', 'Luyện tập phương trình bậc hai', 'Open'),
            _summary(
              'a-2',
              'Bài tập về hàm số',
              'Submitted',
              aiScore: 8,
              submitted: true,
            ),
            _summary(
              'a-3',
              'Ôn tập chương 1',
              'Graded',
              finalScore: 9,
              submitted: true,
            ),
            _summary(
              'a-4',
              'Bài tập hình học',
              'Open',
              due: DateTime.utc(2030, 1, 8, 13),
            ),
          ]),
        ),
      )
      ..on('GET /api/assignments/a-1', (_) => jsonBody(_detail(tutor: tutor)));

void main() {
  setUpAll(loadAppFonts);

  final cases = <(String, bool, String)>[
    ('danh-sach', false, '/bai-tap'),
    ('chi-tiet-hoc-vien', false, '/bai-tap/a-1'),
    ('cham-diem-gia-su', true, '/bai-tap/a-1'),
  ];

  for (final (name, tutor, location) in cases) {
    for (final dark in [false, true]) {
      final suffix = dark ? 'toi' : 'sang';
      testApp('bai-tap $name $suffix', (tester) async {
        await pumpApp(
          tester,
          backend: _backend(tutor: tutor),
          location: location,
          brightness: dark ? Brightness.dark : Brightness.light,
          extra: [nowProvider.overrideWithValue(() => _now)],
        );
        if (name == 'cham-diem-gia-su') {
          await tester.scrollUntilVisible(
            find.text('Chốt điểm'),
            300,
            scrollable: find.byType(Scrollable).first,
          );
          await tester.pumpAndSettle();
        }
        await expectLater(
          find.byType(MaterialApp),
          matchesGoldenFile('$_out/mobile-$name-$suffix.png'),
        );
      });
    }
  }
}
