@Tags(['screenshots'])
library;

import 'dart:async';

import 'package:dio/dio.dart' show ResponseBody;
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_http.dart';
import '../support/fonts.dart';
import '../support/homework_fixtures.dart';
import '../support/pump_app.dart';

/// Ảnh Đợt 4 — chụp bài tập, gợi ý từng bước (390x844, sáng + tối): màn đầu,
/// đề AI đọc được (kèm ảnh thật) để sửa, đang soạn gợi ý, đã mở 2/4 gợi ý,
/// xem đáp án, và khi máy chủ chưa có model đọc ảnh.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/chup_bai_tap_screenshots_test.dart
const _out = '../../../docs/screenshots/dot-4-chup-bai-tap';

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    /// Giải mã ảnh thật trước khi chụp (Image.memory giải mã bất đồng bộ).
    Future<void> decode(WidgetTester tester, FakeHomeworkPicker picker) async {
      await tester.runAsync(
        () => precacheImage(
          MemoryImage(picker.bytes!),
          tester.element(find.byType(Scaffold).last),
        ),
      );
      await tester.pumpAndSettle();
    }

    Future<FakeHomeworkPicker> open(
      WidgetTester tester, {
      FutureOr<ResponseBody> Function()? read,
      FutureOr<ResponseBody> Function()? hints,
      FutureOr<ResponseBody> Function()? progress,
    }) async {
      final picker = FakeHomeworkPicker(homeworkSampleImage());
      await pumpApp(
        tester,
        backend: homeworkBackend(read: read, hints: hints, progress: progress),
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(picker),
        brightness: brightness,
      );
      return picker;
    }

    testApp('man-dau $suffix', (tester) async {
      await open(tester);
      await shot('man-dau');
    });

    testApp('de-doc-tu-anh $suffix', (tester) async {
      final picker = await open(tester);
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await decode(tester, picker);
      await shot('de-doc-tu-anh');
    });

    testApp('dang-soan $suffix', (tester) async {
      final reply = Completer<void>();
      final picker = await open(
        tester,
        hints: () async {
          await reply.future;
          return jsonBody(homeworkHintsJson());
        },
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await decode(tester, picker);
      // Giữ phản hồi gợi ý để chụp trạng thái đang soạn.
      unawaited(reply.future.then((_) {}));
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pump();
      await shot('dang-soan');
      reply.complete();
      await tester.pumpAndSettle();
    });

    // Đợt 10: tiến trình thật (đang đối chiếu đề, chế độ nhanh).
    testApp('dang-soan-tien-trinh $suffix', (tester) async {
      final reply = Completer<void>();
      final picker = await open(
        tester,
        hints: () async {
          await reply.future;
          return jsonBody(homeworkHintsJson());
        },
        progress: () => jsonBody(homeworkProgressJson('Verifying')),
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await decode(tester, picker);
      unawaited(reply.future.then((_) {}));
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pump(const Duration(milliseconds: 2150));
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile(
          '../../../docs/screenshots/dot-10/chup-bai-tien-trinh-sau-$suffix.png',
        ),
      );
      reply.complete();
      await tester.pumpAndSettle();
    });

    testApp('goi-y-2-tren-4 $suffix', (tester) async {
      final picker = await open(tester);
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await decode(tester, picker);
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Gợi ý tiếp (2/4)'));
      await tester.pumpAndSettle();
      await shot('goi-y-2-tren-4');
    });

    testApp('xem-dap-an $suffix', (tester) async {
      final picker = await open(tester);
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await decode(tester, picker);
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      for (var i = 2; i <= 4; i++) {
        await tester.tap(find.text('Gợi ý tiếp ($i/4)'));
        await tester.pumpAndSettle();
      }
      await tester.tap(find.text('Xem đáp án'));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Đáp án'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      await tester.pumpAndSettle();
      await shot('xem-dap-an');
    });

    testApp('chua-doc-duoc-anh $suffix', (tester) async {
      final picker = await open(
        tester,
        read: () => problemBody(503, code: 'ai.vision_unavailable'),
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await decode(tester, picker);
      await shot('chua-doc-duoc-anh');
    });
  }
}
