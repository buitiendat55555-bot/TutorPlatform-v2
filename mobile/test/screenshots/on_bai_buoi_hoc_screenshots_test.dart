@Tags(['screenshots'])
library;

import 'dart:async';

import 'package:dio/dio.dart' show ResponseBody;
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';

/// Ảnh Đợt 7 (Đợt 8: soạn nền, hiện bước thật) — "Ôn lại buổi học"
/// (390x844, sáng + tối): giới thiệu, đang soạn, bài ôn đã sẵn sàng, mở bộ
/// thẻ, và khi buổi chưa có lời giảng.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/on_bai_buoi_hoc_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-7-on-bai-buoi-hoc';

const _cards = [
  ('Công thức biệt thức Δ của ax² + bx + c = 0?', 'Δ = b² − 4ac.'),
  ('Δ < 0 thì phương trình có mấy nghiệm?', 'Vô nghiệm (trong tập số thực).'),
  ('Δ = 0 thì nghiệm kép bằng bao nhiêu?', 'x = −b / (2a).'),
  ('Hệ thức Vi-ét: x₁ + x₂ = ?', '−b / a.'),
  ('Hệ thức Vi-ét: x₁ · x₂ = ?', 'c / a.'),
  ('a + b + c = 0 thì phương trình có nghiệm nào?', 'x₁ = 1 và x₂ = c / a.'),
  ('Khi nào dùng Δ′ thay cho Δ?', 'Khi b chẵn: b′ = b / 2, Δ′ = b′² − ac.'),
  (
    'Cô nhắc lỗi hay gặp nhất là gì?',
    'Quên đổi dấu của b khi thế vào công thức.',
  ),
];

Map<String, Object?> _review() => {
  'flashcards': {
    ...flashcardsJson(id: 'f-buoi'),
    'title': 'Thẻ: Phương trình bậc hai',
    'flashcards': {
      'cards': [
        for (final (front, back) in _cards) {'front': front, 'back': back},
      ],
    },
  },
  'quiz': {
    ...quizJson(id: 'q-buoi'),
    'title': 'Quiz: Phương trình bậc hai',
    'quiz': {
      'questions': [
        {
          'question': 'Phương trình 2x² − 7x + 3 = 0 có Δ bằng bao nhiêu?',
          'options': ['25', '24', '49', '1'],
          'correctIndex': 0,
          'explanation': 'Δ = 49 − 24 = 25.',
        },
        {
          'question': 'Phương trình x² − 6x + 9 = 0 có nghiệm kép bằng?',
          'options': ['3', '−3', '6', '9'],
          'correctIndex': 0,
          'explanation': 'Δ = 0 nên x = 6/2 = 3.',
        },
        {
          'question': 'Tổng hai nghiệm của x² − 5x + 6 = 0 là?',
          'options': ['5', '−5', '6', '1'],
          'correctIndex': 0,
          'explanation': 'Vi-ét: x₁ + x₂ = −b/a = 5.',
        },
        {
          'question': 'Phương trình nào có nghiệm x = 1?',
          'options': [
            'x² − 3x + 2 = 0',
            'x² + 1 = 0',
            'x² + x + 1 = 0',
            '2x² + 3 = 0',
          ],
          'correctIndex': 0,
          'explanation': 'a + b + c = 1 − 3 + 2 = 0.',
        },
      ],
    },
  },
  'durationMs': 96400,
};

/// Trạng thái việc soạn nền (Đợt 8).
Map<String, Object?> _job(String step, {bool done = false}) => {
  'id': 'j-1',
  'sessionId': 's-42',
  'step': step,
  'queuePosition': 0,
  'review': done ? _review() : null,
  'model': 'qwen2.5:7b-instruct',
  'createdAt': '2026-12-05T13:00:00Z',
  'updatedAt': '2026-12-05T13:00:00Z',
};

const _path = '/on-buoi-hoc/s-42?title=To%C3%A1n%20%C2%B7%2005%2F12%2F2026';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<void> open(
      WidgetTester tester,
      FutureOr<ResponseBody> Function() reply, {
      DateTime Function()? now,
      FutureOr<ResponseBody> Function()? poll,
    }) => pumpApp(
      tester,
      backend: aiBackend()
        ..on('POST /api/ai/session-reviews/jobs', (_) => reply())
        ..on(
          'GET /api/ai/session-reviews/jobs/j-1',
          (_) => poll?.call() ?? jsonBody(_job('Done', done: true)),
        )
        ..on(
          'GET /api/ai/study-items/f-buoi',
          (_) => jsonBody(
            (_review()['flashcards']! as Map).cast<String, Object?>(),
          ),
        ),
      location: _path,
      brightness: brightness,
      extra: [if (now != null) nowProvider.overrideWithValue(now)],
    ).then((_) {});

    testApp('gioi-thieu $suffix', (tester) async {
      await open(tester, () => jsonBody(_job('Done', done: true)));
      await shot('gioi-thieu');
    });

    testApp('dang-soan $suffix', (tester) async {
      final wait = Completer<ResponseBody>();
      var now = DateTime.utc(2026, 12, 5, 13);
      // Máy chủ đã đọc xong lời giảng, đang soạn thẻ.
      await open(
        tester,
        () => jsonBody(_job('Flashcards')),
        poll: () => wait.future,
        now: () => now,
      );
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pump(const Duration(milliseconds: 300));
      now = now.add(const Duration(seconds: 47));
      await tester.pump(const Duration(seconds: 1));
      await shot('dang-soan');
      wait.complete(jsonBody(_job('Done', done: true)));
      await tester.pump(const Duration(seconds: 2));
      await tester.pumpAndSettle();
    });

    testApp('da-san-sang $suffix', (tester) async {
      await open(tester, () => jsonBody(_job('Done', done: true)));
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      await shot('da-san-sang');
      await tester.tap(find.text('Lật thẻ ôn ngay'));
      await tester.pumpAndSettle();
      await shot('mo-bo-the');
    });

    testApp('chua-co-loi-giang $suffix', (tester) async {
      await open(tester, () => problemBody(400, code: 'ai.review_no_lecture'));
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      await shot('chua-co-loi-giang');
    });
  }
}
