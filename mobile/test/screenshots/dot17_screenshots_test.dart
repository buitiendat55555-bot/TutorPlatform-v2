@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../support/classroom_harness.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh Đợt 17 (390x844, sáng + tối): hướng dẫn nhanh lần đầu mở app (3 trang),
/// hỏi đáp ẩn danh và bình chọn nhanh trong phòng học (học viên + gia sư).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/dot17_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-17';

Widget _video(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror = false,
}) => ColoredBox(
  color: Theme.of(context).colorScheme.primary.withValues(alpha: 0.12),
);

Map<String, Object?> _q(
  String id,
  String text, {
  int likes = 0,
  bool answered = false,
  bool fromGuest = false,
}) => {
  'id': id,
  'text': text,
  'likes': likes,
  'answered': answered,
  'fromGuest': fromGuest,
  'createdAt': DateTime.utc(2030).toIso8601String(),
};

final Map<String, Object?> _qna = {
  'sessionId': 's-1',
  'questions': [
    _q('q1', 'Vì sao Δ < 0 thì phương trình vô nghiệm ạ?', likes: 5),
    _q(
      'q2',
      'Hệ thức Vi-ét dùng được khi phương trình có nghiệm kép không?',
      likes: 3,
      fromGuest: true,
    ),
    _q('q3', 'Cô giải lại câu 2 phần b được không ạ?', likes: 1),
    _q('q4', 'Công thức nghiệm thu gọn là gì?', answered: true, likes: 4),
  ],
};

final Map<String, Object?> _poll = {
  'sessionId': 's-1',
  'pollId': 'p1',
  'question': 'Phương trình x² + 1 = 0 có mấy nghiệm thực?',
  'options': [
    {'index': 0, 'text': 'Vô nghiệm', 'votes': 9},
    {'index': 1, 'text': 'Một nghiệm kép', 'votes': 2},
    {'index': 2, 'text': 'Hai nghiệm phân biệt', 'votes': 1},
  ],
  'totalVotes': 12,
  'closed': false,
  'createdAt': DateTime.utc(2030).toIso8601String(),
};

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';

    testWidgets('01-huong-dan-lan-dau $suffix', (tester) async {
      final backend = TestBackend()..onboardingStore.value = false;
      await pumpApp(
        tester,
        backend: backend,
        brightness: dark ? Brightness.dark : Brightness.light,
      );
      for (var page = 1; page <= 3; page++) {
        await expectLater(
          find.byType(MaterialApp),
          matchesGoldenFile('$_out/01-huong-dan-$page-$suffix.png'),
        );
        if (page < 3) {
          await tester.tap(find.text('Tiếp'));
          await tester.pumpAndSettle();
        }
      }
    });

    for (final role in ['Student', 'Tutor']) {
      final who = role == 'Tutor' ? 'gia-su' : 'hoc-vien';
      testApp('02-hoi-dap-$who $suffix', (tester) async {
        final h = ClassroomHarness(role: role, videoView: _video);
        h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) =>
            method == 'GetQna'
            ? {
                'qna': _qna,
                'liked': ['q2'],
              }
            : null;
        await pumpApp(
          tester,
          backend: h.backend,
          location: '/phong-hoc/s-1',
          extra: h.overrides,
          brightness: dark ? Brightness.dark : Brightness.light,
          settle: false,
        );
        await pumpFrames(tester);
        await tester.tap(find.text('Vào lớp'));
        await pumpFrames(tester, 10);
        await tester.tap(find.byTooltip('Hỏi đáp, 3 câu chưa trả lời'));
        await pumpFrames(tester, 12);
        await expectLater(
          find.byType(MaterialApp),
          matchesGoldenFile('$_out/02-hoi-dap-$who-$suffix.png'),
        );
      });
    }

    for (final role in ['Student', 'Tutor']) {
      final who = role == 'Tutor' ? 'gia-su' : 'hoc-vien';
      testApp('03-binh-chon-$who $suffix', (tester) async {
        final h = ClassroomHarness(role: role, videoView: _video);
        h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) =>
            method == 'GetPoll'
            ? {
                'sessionId': 's-1',
                'poll': _poll,
                'myVote': role == 'Tutor' ? null : 0,
              }
            : null;
        await pumpApp(
          tester,
          backend: h.backend,
          location: '/phong-hoc/s-1',
          extra: h.overrides,
          brightness: dark ? Brightness.dark : Brightness.light,
          settle: false,
        );
        await pumpFrames(tester);
        await tester.tap(find.text('Vào lớp'));
        await pumpFrames(tester, 10);
        if (role == 'Tutor') {
          await openClassTool(tester, 'Bình chọn nhanh');
        } else {
          await tester.tap(find.byTooltip('Bình chọn'));
        }
        await pumpFrames(tester, 20);
        await expectLater(
          find.byType(MaterialApp),
          matchesGoldenFile('$_out/03-binh-chon-$who-$suffix.png'),
        );
      });
    }
  }
}
