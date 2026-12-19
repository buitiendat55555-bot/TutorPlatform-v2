@Tags(['screenshots'])
library;

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

import '../support/fake_ai.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/voice_fixtures.dart';

/// Ảnh Đợt 4 — hỏi bằng giọng nói (390x844, sáng + tối): màn đầu, đang
/// nghe, đang nghĩ, đang trả lời + đọc to, xin quyền micro.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/hoi_bang_giong_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-4-hoi-bang-giong';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<VoiceRig> open(WidgetTester tester, [VoiceRig? rig]) async {
      final r = rig ?? VoiceRig();
      await pumpApp(
        tester,
        backend: aiBackend(),
        location: '/tro-giang/hoi-bang-giong',
        extra: r.overrides,
        brightness: brightness,
      );
      return r;
    }

    Finder mic() => find.bySemanticsLabel('Giữ để nói câu hỏi');

    testApp('man-dau $suffix', (tester) async {
      await open(tester);
      await shot('man-dau');
    });

    testApp('dang-nghe $suffix', (tester) async {
      final rig = await open(tester);
      final g = await tester.startGesture(tester.getCenter(mic()));
      await tester.pump();
      rig.recorder.levelsController.add(0.7);
      rig.clock.advance(const Duration(seconds: 4));
      await tester.pump(const Duration(milliseconds: 300));
      await tester.pump(const Duration(milliseconds: 300));
      await shot('dang-nghe');
      await g.moveBy(const Offset(0, -200));
      await g.up();
      await tester.pumpAndSettle();
    });

    testApp('dang-nghi $suffix', (tester) async {
      final rig = VoiceRig();
      rig.backend.autoAnswer = false;
      await open(tester, rig);
      final g = await tester.startGesture(tester.getCenter(mic()));
      await tester.pump();
      rig.clock.advance(const Duration(seconds: 3));
      await g.up();
      await tester.pump();
      await tester.pump(const Duration(milliseconds: 300));
      await shot('dang-nghi');
      await rig.backend.answers.single.close();
      await tester.pumpAndSettle();
    });

    testApp('dang-doc $suffix', (tester) async {
      final rig = VoiceRig();
      rig.backend.autoAnswer = false;
      rig.speaker.hold = Completer();
      await open(tester, rig);
      final g = await tester.startGesture(tester.getCenter(mic()));
      await tester.pump();
      rig.clock.advance(const Duration(seconds: 4));
      await g.up();
      await tester.pump();
      rig.clock.advance(const Duration(milliseconds: 9300));
      rig.backend.answers.single
        ..add(const AiTextChunk(voiceAnswer))
        ..add(const AiDoneChunk());
      await tester.pump();
      await tester.pump(const Duration(milliseconds: 300));
      await shot('dang-doc');
      rig.speaker.hold!.complete();
      await rig.backend.answers.single.close();
      await tester.pumpAndSettle();
    });

    testApp('xin-quyen-micro $suffix', (tester) async {
      final rig = VoiceRig();
      rig.permissions.microphone = PermissionResult.denied;
      await open(tester, rig);
      final g = await tester.startGesture(tester.getCenter(mic()));
      await tester.pump();
      await g.up();
      await tester.pumpAndSettle();
      await shot('xin-quyen-micro');
    });
  }
}
