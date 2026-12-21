import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/voice_ask.dart';
import 'package:tutorplatform/features/ai/domain/voice_speech.dart';

import '../../support/fake_ai.dart';
import '../../support/pump_app.dart';
import '../../support/voice_fixtures.dart';

Future<void> _flush() async {
  for (var i = 0; i < 6; i++) {
    await Future<void>.delayed(Duration.zero);
  }
}

void main() {
  group('Lời đọc', () {
    test('công thức đọc thành tiếng Việt', () {
      expect(
        spokenMath('2x^2 - 7x + 3 = 0', viLexicon),
        '2x bình phương trừ 7x cộng 3 bằng 0',
      );
      expect(
        spokenMath(r'\frac{-b \pm \sqrt{\Delta}}{2a}', viLexicon),
        'trừ b cộng trừ căn của đen ta phần 2a',
      );
      expect(spokenMath('x_1 + x_2', viLexicon), 'x 1 cộng x 2');
      expect(spokenMath('a^{n-1}', viLexicon), 'a mũ n trừ 1');
      expect(spokenMath(r'x \geq 3', viLexicon), 'x lớn hơn hoặc bằng 3');
    });

    test('bỏ định dạng markdown, trích dẫn, giữ câu', () {
      expect(
        spokenText(
          '## Ý chính\n- **Đạo hàm** của \$x^2\$ là \$2x\$ [1].',
          viLexicon,
        ),
        'Ý chính\nĐạo hàm của x bình phương là 2x.',
      );
      expect(spokenText('```dart\nprint(1);\n```\nXong.', viLexicon), 'Xong.');
    });

    test('tách câu khi stream, không cắt trong công thức hay số thứ tự', () {
      final s = SentenceSplitter();
      expect(s.add(r'Đạo hàm của $x^2'), isEmpty);
      expect(s.add(r'$ là $2.5x$. Tiếp '), [r'Đạo hàm của $x^2$ là $2.5x$.']);
      expect(s.add('theo:\n1. Bước một rất dài nhé. '), [
        'Tiếp theo:',
        '1. Bước một rất dài nhé.',
      ]);
      expect(s.add('Ừ. '), isEmpty, reason: 'câu ngắn gộp với câu sau');
      expect(s.add('Hết'), isEmpty);
      expect(s.flush(), 'Ừ. Hết');
      expect(s.flush(), isEmpty);
    });
  });

  group('VoiceAskController', () {
    late VoiceRig rig;
    late VoiceAskController c;

    setUp(() {
      rig = VoiceRig();
      c = rig.controller();
    });

    tearDown(() => c.dispose());

    Future<void> hold(Duration d) async {
      await c.pressStart();
      rig.clock.advance(d);
      await c.pressEnd();
      await _flush();
    }

    test('giữ → chép lời → hỏi → chữ stream và đọc to từng câu', () async {
      await c.pressStart();
      expect(c.state.phase, VoicePhase.listening);
      expect(rig.recorder.started, isTrue);
      rig.clock.advance(const Duration(seconds: 4));
      await c.pressEnd();
      await _flush();

      expect(rig.backend.questions, [voiceQuestion]);
      expect(rig.backend.modes, [AiMode.explain]);
      final t = c.state.turns.single;
      expect(t.question, voiceQuestion);
      expect(t.answer, voiceAnswer);
      expect(t.status, VoiceTurnStatus.done);
      expect(t.listenMs, 4000);
      expect(c.state.phase, VoicePhase.idle);
      expect(rig.speaker.spoken, [
        'Đạo hàm của x bình phương là 2x.',
        'Ta dùng quy tắc đạo hàm của x mũ n là n x mũ n trừ 1 với n bằng 2.',
        'Ví dụ tại x bằng 3 thì độ dốc bằng 6.',
      ]);
      expect(rig.haptics, [
        VoiceHaptic.start,
        VoiceHaptic.stop,
        VoiceHaptic.answered,
      ]);

      // Câu thứ hai dùng lại hội thoại.
      await hold(const Duration(seconds: 2));
      expect(rig.backend.conversations, 1);
      expect(c.state.turns, hasLength(2));
    });

    test('thả quá sớm: huỷ ghi, nhắc giữ lâu hơn, không gửi', () async {
      await hold(const Duration(milliseconds: 300));
      expect(rig.recorder.cancelled, isTrue);
      expect(c.state.notice, VoiceNotice.tooShort);
      expect(rig.backend.questions, isEmpty);
    });

    test('kéo ra ngoài để huỷ', () async {
      await c.pressStart();
      rig.clock.advance(const Duration(seconds: 3));
      await c.pressCancel();
      expect(rig.recorder.cancelled, isTrue);
      expect(c.state.phase, VoicePhase.idle);
      expect(rig.backend.questions, isEmpty);
    });

    test('Whisper không nghe ra chữ: nhắc nói lại', () async {
      rig.backend.transcript = '  ';
      await hold(const Duration(seconds: 2));
      expect(c.state.notice, VoiceNotice.notHeard);
      expect(c.state.turns, isEmpty);
    });

    test('lỗi chép lời: hiện lỗi, quay về chờ', () async {
      rig.backend.transcribeError = const AppException(
        status: 503,
        code: 'ai.speech_unavailable',
      );
      await hold(const Duration(seconds: 2));
      expect(c.state.phase, VoicePhase.idle);
      expect(c.state.error, isA<AppException>());
    });

    test(
      'chưa có quyền micro: giải thích → cho phép → giữ lại để nói',
      () async {
        rig.permissions
          ..microphone = PermissionResult.denied
          ..microphoneAfterRequest = PermissionResult.granted;
        await c.pressStart();
        expect(c.state.phase, VoicePhase.rationale);
        expect(rig.recorder.started, isFalse);
        await c.allowMicrophone();
        expect(c.state.phase, VoicePhase.idle);
        await hold(const Duration(seconds: 2));
        expect(rig.backend.questions, hasLength(1));
      },
    );

    test('bị chặn vĩnh viễn: chỉ mở cài đặt', () async {
      rig.permissions.microphone = PermissionResult.permanentlyDenied;
      await c.pressStart();
      expect(c.state.phase, VoicePhase.blocked);
    });

    test(
      'nói chen khi đang trả lời: huỷ luồng, dừng đọc, ghi âm mới',
      () async {
        rig.backend.autoAnswer = false;
        rig.speaker.hold = Completer();
        await hold(const Duration(seconds: 2));
        rig.backend.answers.single.add(
          const AiTextChunk('Câu thứ nhất khá dài đây. Câu sau'),
        );
        await _flush();
        expect(c.state.phase, VoicePhase.answering);
        expect(c.state.speaking, isTrue);
        expect(rig.speaker.spoken, ['Câu thứ nhất khá dài đây.']);

        await c.pressStart();
        expect(rig.backend.tokens.single!.isCancelled, isTrue);
        expect(rig.speaker.stops, greaterThan(0));
        expect(c.state.turns.single.status, VoiceTurnStatus.stopped);
        expect(c.state.phase, VoicePhase.listening);
        await c.pressCancel();
      },
    );

    test(
      'tắt đọc to: vẫn hiện chữ, không đọc; Đọc lại thì bật và đọc',
      () async {
        c.toggleMute();
        await hold(const Duration(seconds: 2));
        expect(c.state.turns.single.answer, voiceAnswer);
        expect(rig.speaker.spoken, isEmpty);
        c.replay(0);
        await _flush();
        expect(c.state.muted, isFalse);
        expect(rig.speaker.spoken, hasLength(1));
      },
    );

    test('máy không có giọng tiếng Việt: chỉ hiện chữ, báo một lần', () async {
      rig.speaker.available = false;
      await hold(const Duration(seconds: 2));
      expect(c.state.voiceMissing, isTrue);
      expect(rig.speaker.spoken, isEmpty);
      expect(c.state.turns.single.status, VoiceTurnStatus.done);
    });

    test('kiểm duyệt: thay chữ, dừng đọc', () async {
      rig.backend.autoAnswer = false;
      await hold(const Duration(seconds: 2));
      rig.backend.answers.single
        ..add(const AiTextChunk('Nội dung xấu. '))
        ..add(const AiModeratedChunk('Mình không trả lời được câu này.'));
      await _flush();
      final t = c.state.turns.single;
      expect(t.status, VoiceTurnStatus.moderated);
      expect(t.answer, 'Mình không trả lời được câu này.');
    });

    test('lỗi giữa chừng và luồng đứt: lượt báo lỗi', () async {
      rig.backend.autoAnswer = false;
      await hold(const Duration(seconds: 2));
      rig.backend.answers.single.add(const AiErrorChunk('ai.timeout'));
      await _flush();
      expect(c.state.turns.single.status, VoiceTurnStatus.failed);
      expect((c.state.turns.single.error! as AppException).code, 'ai.timeout');
    });

    test('chọn cách trả lời "Chỉ gợi ý"', () async {
      c.setMode(AiMode.hint);
      await hold(const Duration(seconds: 2));
      expect(rig.backend.modes, [AiMode.hint]);
    });
  });

  group('Màn Hỏi bằng giọng nói', () {
    Future<VoiceRig> open(WidgetTester tester, {VoiceRig? rig}) async {
      final r = rig ?? VoiceRig();
      await pumpApp(
        tester,
        backend: aiBackend(),
        location: '/tro-giang/hoi-bang-giong',
        extra: r.overrides,
      );
      return r;
    }

    Future<void> holdMic(
      WidgetTester tester,
      VoiceRig rig, {
      Duration duration = const Duration(seconds: 3),
      Offset drag = Offset.zero,
    }) async {
      final g = await tester.startGesture(
        tester.getCenter(find.bySemanticsLabel('Giữ để nói câu hỏi')),
      );
      await tester.pump();
      rig.clock.advance(duration);
      await tester.pump(const Duration(milliseconds: 300));
      if (drag != Offset.zero) {
        await g.moveBy(drag);
        await tester.pump();
      }
      await g.up();
      await tester.pumpAndSettle();
    }

    testApp('giữ nút nói → thấy câu hỏi, câu trả lời, thời gian đo', (
      tester,
    ) async {
      final rig = await open(tester);
      expect(find.text('Cứ nói, trợ giảng nghe'), findsOneWidget);
      expect(find.text('Giữ nút để nói'), findsOneWidget);

      await holdMic(tester, rig);
      expect(find.text(voiceQuestion), findsOneWidget);
      expect(find.text('Bạn hỏi'), findsOneWidget);
      expect(find.textContaining('Nói 3,0 giây'), findsOneWidget);
      expect(find.text('Đọc lại'), findsOneWidget);
      expect(rig.speaker.spoken, hasLength(3));
    });

    testApp('đang nghe: hiện đồng hồ; kéo ra ngoài để huỷ', (tester) async {
      final rig = await open(tester);
      final g = await tester.startGesture(
        tester.getCenter(find.bySemanticsLabel('Giữ để nói câu hỏi')),
      );
      await tester.pump();
      rig.clock.advance(const Duration(seconds: 5));
      await tester.pump(const Duration(milliseconds: 300));
      expect(find.text('Đang nghe 0:05 · thả tay để gửi'), findsOneWidget);
      await g.moveBy(const Offset(0, -200));
      await tester.pump();
      expect(find.text('Thả tay để huỷ'), findsOneWidget);
      await g.up();
      await tester.pumpAndSettle();
      expect(rig.recorder.cancelled, isTrue);
      expect(rig.backend.questions, isEmpty);
    });

    testApp('chạm nhanh: nhắc giữ nút trong lúc nói', (tester) async {
      final rig = await open(tester);
      await holdMic(tester, rig, duration: const Duration(milliseconds: 200));
      expect(
        find.text('Giữ nút trong lúc nói nhé, thả tay khi nói xong.'),
        findsOneWidget,
      );
    });

    testApp('chưa có quyền micro: giải thích rồi xin quyền', (tester) async {
      final rig = VoiceRig();
      rig.permissions
        ..microphone = PermissionResult.denied
        ..microphoneAfterRequest = PermissionResult.granted;
      await open(tester, rig: rig);
      await holdMic(tester, rig);
      expect(find.text('Cho phép micro'), findsOneWidget);
      await tester.tap(find.text('Cho phép micro'));
      await tester.pumpAndSettle();
      expect(rig.permissions.requests, 1);
      expect(find.text('Giữ nút để nói'), findsOneWidget);
    });

    testApp('tắt đọc to bằng nút trên thanh tiêu đề', (tester) async {
      final rig = await open(tester);
      await tester.tap(find.byTooltip('Tắt đọc to'));
      await tester.pump();
      await holdMic(tester, rig);
      expect(find.text(voiceQuestion), findsOneWidget);
      expect(rig.speaker.spoken, isEmpty);
      expect(find.byTooltip('Bật đọc to'), findsOneWidget);
    });

    testApp('máy không có giọng tiếng Việt: báo cài thêm', (tester) async {
      final rig = VoiceRig();
      rig.speaker.available = false;
      await open(tester, rig: rig);
      await holdMic(tester, rig);
      expect(
        find.textContaining('chưa có giọng đọc tiếng Việt'),
        findsOneWidget,
      );
      expect(find.text('Đọc lại'), findsNothing);
    });

    testApp('màn Trợ giảng có lối vào Hỏi bằng giọng nói', (tester) async {
      await pumpApp(
        tester,
        backend: aiBackend(),
        location: '/tro-giang',
        extra: VoiceRig().overrides,
      );
      await tester.scrollUntilVisible(
        find.text('Hỏi bằng giọng nói'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      await tester.tap(find.text('Hỏi bằng giọng nói'));
      await tester.pumpAndSettle();
      expect(find.text('Cứ nói, trợ giảng nghe'), findsOneWidget);
    });
  });

  test('thời lượng tối đa khớp backend', () {
    expect(VoiceAskController.maxHold, const Duration(seconds: 60));
    expect(VoiceAskController.minHold, lessThan(const Duration(seconds: 1)));
    unawaited(Future<void>.value());
  });
}
