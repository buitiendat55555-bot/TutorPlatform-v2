import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:fake_async/fake_async.dart';
import 'package:flutter/material.dart';

import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/data/homework_api.dart';
import 'package:tutorplatform/features/ai/domain/homework.dart';

import '../../support/fake_http.dart';
import '../../support/homework_fixtures.dart';
import '../../support/pump_app.dart';

class _Repo implements HomeworkRepository {
  AppException? readError;
  AppException? hintsError;
  Completer<HomeworkHints>? hold;
  final problems = <String>[];
  final progressIds = <String?>[];
  HomeworkProgress? current;
  int progressCalls = 0;

  @override
  Future<HomeworkPhoto> readPhoto(Uint8List image) async {
    if (readError case final e?) throw e;
    return const HomeworkPhoto(problem: homeworkProblem, durationMs: 1200);
  }

  @override
  Future<HomeworkHints> hints(String problem, {String? progressId}) async {
    problems.add(problem);
    progressIds.add(progressId);
    if (hintsError case final e?) throw e;
    if (hold case final h?) return await h.future;
    return HomeworkHints.fromJson(homeworkHintsJson(problem: problem));
  }

  @override
  Future<HomeworkProgress?> progress(String progressId) async {
    progressCalls++;
    return current;
  }
}

void main() {
  group('HomeworkController', () {
    late _Repo repo;
    late List<HomeworkHaptic> haptics;
    HomeworkController make() => HomeworkController(
      repository: repo,
      haptic: (k) async => haptics.add(k),
    );

    setUp(() {
      repo = _Repo();
      haptics = [];
    });

    test(
      'Đợt 10: đang soạn gợi ý thì đọc tiến trình theo nhịp, xong thì dừng',
      () {
        fakeAsync((async) {
          repo.hold = Completer<HomeworkHints>();
          final c = HomeworkController(
            repository: repo,
            pollInterval: const Duration(seconds: 1),
            progressId: () => 'id-1',
          )..editProblem('Giải phương trình x^2 - 4 = 0');
          unawaited(c.solve());
          async.flushMicrotasks();
          expect(repo.progressIds.single, 'id-1');
          expect(c.state.progress, isNull);

          repo.current = HomeworkProgress.fromJson(
            homeworkProgressJson('Verifying'),
          );
          async.elapse(const Duration(seconds: 1));
          expect(c.state.progress!.phase, HintsPhase.verifying);
          expect(c.state.progress!.fastMode, isTrue);

          repo.hold!.complete(HomeworkHints.fromJson(homeworkHintsJson()));
          async.flushMicrotasks();
          expect(c.state.stage, HomeworkStage.hints);
          final calls = repo.progressCalls;
          async.elapse(const Duration(seconds: 5));
          expect(repo.progressCalls, calls, reason: 'đã dừng đọc tiến trình');
          c.dispose();
        });
      },
    );

    test('newProgressId là GUID v4 hợp lệ, mỗi lần một khác', () {
      final re = RegExp(
        '^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-'
        r'[89ab][0-9a-f]{3}-[0-9a-f]{12}$',
      );
      final a = newProgressId();
      expect(re.hasMatch(a), isTrue, reason: a);
      expect(newProgressId(), isNot(a));
    });

    test('ảnh → đề để sửa → gợi ý mở dần → đáp án chỉ sau bước cuối', () async {
      final c = make();
      await c.readPhoto(fakeJpeg);
      expect(c.state.stage, HomeworkStage.review);
      expect(c.state.problem, homeworkProblem);
      expect(c.state.readMs, 1200);

      c.editProblem('  Giải phương trình x^2 - 4 = 0  ');
      await c.solve();
      expect(repo.problems.single, 'Giải phương trình x^2 - 4 = 0');
      expect(c.state.stage, HomeworkStage.hints);
      expect(c.state.revealed, 1);

      c.showAnswer(); // chưa xem hết gợi ý ⇒ bỏ qua
      expect(c.state.answerShown, isFalse);
      for (var i = 0; i < 5; i++) {
        c.revealNext();
      }
      expect(c.state.revealed, 4);
      expect(c.state.allRevealed, isTrue);
      c.showAnswer();
      expect(c.state.answerShown, isTrue);
      expect(haptics, [
        HomeworkHaptic.picked,
        HomeworkHaptic.reveal,
        HomeworkHaptic.reveal,
        HomeworkHaptic.reveal,
        HomeworkHaptic.reveal,
        HomeworkHaptic.answer,
      ]);

      c.backToProblem();
      expect(c.state.stage, HomeworkStage.review);
      expect(c.state.hints, isNull);
      expect(c.state.image, isNotNull);
      c.dispose();
    });

    test('máy chủ chưa có model đọc ảnh ⇒ chuyển sang gõ đề', () async {
      repo.readError = const AppException(
        status: 503,
        code: 'ai.vision_unavailable',
      );
      final c = make();
      await c.readPhoto(fakeJpeg);
      expect(c.state.stage, HomeworkStage.review);
      expect(c.state.visionUnavailable, isTrue);
      expect(c.state.problem, isEmpty);
      expect(c.state.problemValid, isFalse);
      await c.solve(); // đề rỗng ⇒ không gọi
      expect(repo.problems, isEmpty);
      c.dispose();
    });

    test('lỗi xin gợi ý ⇒ quay về đề kèm lỗi, sửa đề thì xoá lỗi', () async {
      repo.hintsError = const AppException(status: 503, code: 'ai.timeout');
      final c = make()
        ..typeProblem()
        ..editProblem('Tính đạo hàm của y = 3x^4');
      await c.solve();
      expect(c.state.stage, HomeworkStage.review);
      expect(c.state.error, isA<AppException>());
      c.editProblem('Tính đạo hàm của y = 3x^5');
      expect(c.state.error, isNull);
      c.dispose();
    });

    test('đang soạn thì không gửi lần hai; huỷ màn không làm hỏng', () async {
      repo.hold = Completer();
      final c = make()
        ..typeProblem()
        ..editProblem('Tính đạo hàm của y = 3x^4');
      unawaited(c.solve());
      await c.solve();
      expect(repo.problems, hasLength(1));
      c.dispose();
      repo.hold!.complete(HomeworkHints.fromJson(homeworkHintsJson()));
      await Future<void>.delayed(Duration.zero);
    });

    test('fromJson bỏ qua phần tử hỏng', () {
      final h = HomeworkHints.fromJson(const {
        'problem': 'x',
        'requirements': ['a', 1],
        'steps': [
          {'title': 'T', 'hint': 'H'},
          'hỏng',
        ],
      });
      expect(h.requirements, ['a']);
      expect(h.steps.single.title, 'T');
      expect(h.answer, isEmpty);
      // Máy chủ cũ (Đợt 5) không có answerChecked ⇒ coi như chưa kiểm.
      expect(h.answerChecked, isFalse);
      expect(
        HomeworkHints.fromJson(const {'answerChecked': true}).answerChecked,
        isTrue,
      );
    });
  });

  group('Màn Chụp bài tập', () {
    testApp('chụp ảnh → gửi multipart → sửa đề → gợi ý từng bước → đáp án', (
      tester,
    ) async {
      final picker = FakeHomeworkPicker(fakeJpeg);
      var haptics = 0;
      final b = homeworkBackend();
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(picker, onHaptic: () => haptics++),
      );
      expect(find.text('Bí bài nào, chụp lên đây'), findsOneWidget);

      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      expect(picker.sources, [HomeworkImageSource.camera]);
      final upload = b.api.requests.singleWhere(
        (r) => r.path == '/api/ai/homework/read',
      );
      expect(upload.data, isA<Object>());
      expect(find.text('Đề bài'), findsOneWidget);
      expect(find.textContaining('Máy đọc trong 18 giây'), findsOneWidget);
      expect(
        tester.widget<TextField>(find.byType(TextField)).controller!.text,
        homeworkProblem,
      );

      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      final ask = b.api.requests.singleWhere(
        (r) => r.path == '/api/ai/homework/hints',
      );
      expect(
        (ask.data is String ? jsonDecode(ask.data as String) : ask.data) as Map,
        {'problem': homeworkProblem, 'progressId': homeworkProgressId},
      );
      expect(find.text('Xác định hệ số'), findsOneWidget);
      expect(find.text('Tính biệt thức'), findsNothing);
      expect(find.text('Bước 2 · mở khi bạn cần'), findsOneWidget);
      expect(find.text('Xem đáp án'), findsNothing);

      for (var i = 2; i <= 4; i++) {
        await tester.tap(find.text('Gợi ý tiếp ($i/4)'));
        await tester.pumpAndSettle();
      }
      await tester.scrollUntilVisible(
        find.text('Tính tổng hai nghiệm'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Tính tổng hai nghiệm'), findsOneWidget);
      expect(find.text('Đáp án'), findsNothing);
      await tester.tap(find.text('Xem đáp án'));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.text('Đáp án'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Đáp án'), findsOneWidget);
      expect(haptics, greaterThanOrEqualTo(6));
      // Đợt 6: đáp số đã được máy thế lại kiểm tra.
      await tester.scrollUntilVisible(
        find.text(
          'Máy đã giải lại, thế số vào từng câu của đề và kiểm tra đáp số này.',
        ),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.textContaining('Em hãy tự kiểm tra lại'), findsNothing);
      await tester.scrollUntilVisible(
        find.textContaining('soạn trong 31 giây'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.textContaining('soạn trong 31 giây'), findsOneWidget);
    });

    testApp('chưa có model đọc ảnh: báo nhẹ, cho gõ đề và vẫn xin được gợi ý', (
      tester,
    ) async {
      final picker = FakeHomeworkPicker(fakeJpeg);
      final b = homeworkBackend(
        read: () => problemBody(503, code: 'ai.vision_unavailable'),
      );
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(picker),
      );
      await tester.tap(find.text('Chọn ảnh có sẵn'));
      await tester.pumpAndSettle();
      expect(picker.sources, [HomeworkImageSource.gallery]);
      expect(find.textContaining('Máy chủ chưa đọc được ảnh'), findsOneWidget);
      final solve = find.widgetWithText(FilledButton, 'Xin gợi ý từng bước');
      expect(tester.widget<FilledButton>(solve).onPressed, isNull);

      await tester.enterText(find.byType(TextField), 'Giải x^2 - 4 = 0 nhé');
      await tester.pump();
      expect(tester.widget<FilledButton>(solve).onPressed, isNotNull);
      await tester.tap(solve);
      await tester.pumpAndSettle();
      expect(find.text('Xác định hệ số'), findsOneWidget);
    });

    testApp('Đợt 5: chờ gợi ý hiện đồng hồ "Đã chờ … giây" chạy từng giây', (
      tester,
    ) async {
      final reply = Completer<ResponseBody>();
      var now = DateTime.utc(2026, 12, 5, 6);
      await pumpApp(
        tester,
        backend: homeworkBackend(hints: () => reply.future),
        location: '/tro-giang/chup-bai',
        extra: [
          ...homeworkOverrides(FakeHomeworkPicker(fakeJpeg)),
          nowProvider.overrideWithValue(() => now),
        ],
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pump(const Duration(milliseconds: 300));
      expect(find.text('Trợ giảng đang nghĩ các bước…'), findsOneWidget);
      expect(find.text('Đã chờ 0 giây'), findsOneWidget);

      now = now.add(const Duration(seconds: 3));
      await tester.pump(const Duration(seconds: 1));
      expect(find.text('Đã chờ 3 giây'), findsOneWidget);

      reply.complete(jsonBody(homeworkHintsJson()));
      await tester.pumpAndSettle();
      expect(find.text('Xác định hệ số'), findsOneWidget);
      expect(find.textContaining('Đã chờ'), findsNothing);
    });

    testApp('Đợt 10: tiến trình thật — bước đang làm, ước lượng theo chế độ, '
        'quá lâu thì báo', (tester) async {
      final reply = Completer<ResponseBody>();
      var stage = 'Queued';
      var now = DateTime.utc(2026, 12, 11, 6);
      await pumpApp(
        tester,
        backend: homeworkBackend(
          hints: () => reply.future,
          progress: () => jsonBody(homeworkProgressJson(stage)),
        ),
        location: '/tro-giang/chup-bai',
        extra: [
          ...homeworkOverrides(FakeHomeworkPicker(fakeJpeg)),
          nowProvider.overrideWithValue(() => now),
        ],
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pump(const Duration(milliseconds: 300));
      // Chưa đọc được tiến trình: ước lượng chung, các bước đều "chưa tới".
      expect(find.textContaining('Chế độ nhanh'), findsNothing);
      expect(find.text('Viết các bước gợi ý'), findsOneWidget);

      await tester.pump(const Duration(milliseconds: 1500));
      expect(find.text('Đang chờ tới lượt máy AI…'), findsOneWidget);
      expect(find.textContaining('Chế độ nhanh (model 3B)'), findsOneWidget);

      stage = 'Verifying';
      await tester.pump(const Duration(milliseconds: 1500));
      expect(find.text('Đang chờ tới lượt máy AI…'), findsNothing);
      expect(
        find.bySemanticsLabel('Lập phương trình, máy giải và thế lại'),
        findsOneWidget,
      );
      expect(find.text('4 giây'), findsOneWidget);
      expect(
        find.byWidgetPredicate(
          (w) =>
              w is Semantics &&
              w.properties.label == 'Đối chiếu với từng câu của đề' &&
              w.properties.value == 'đang làm',
        ),
        findsOneWidget,
      );

      // Quá 30 s ở chế độ nhanh ⇒ nói rõ máy đang bận, không im lặng.
      expect(find.textContaining('Lâu hơn thường lệ'), findsNothing);
      now = now.add(const Duration(seconds: 31));
      await tester.pump(const Duration(seconds: 1));
      expect(find.textContaining('Lâu hơn thường lệ'), findsOneWidget);

      reply.complete(jsonBody(homeworkHintsJson()));
      await tester.pumpAndSettle();
      expect(find.text('Xác định hệ số'), findsOneWidget);
    });

    testApp('huỷ chọn ảnh: ở lại màn đầu, không gọi API', (tester) async {
      final picker = FakeHomeworkPicker();
      final b = homeworkBackend();
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(picker),
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      expect(find.text('Bí bài nào, chụp lên đây'), findsOneWidget);
      expect(
        b.api.requests.where((r) => r.path.startsWith('/api/ai/homework')),
        isEmpty,
      );
    });

    testApp('gợi ý quá hạn: báo lỗi tiếng Việt ở màn đề, thử lại được', (
      tester,
    ) async {
      var fail = true;
      final b = homeworkBackend(
        hints: () => fail
            ? problemBody(503, code: 'ai.timeout')
            : jsonBody(homeworkHintsJson()),
      );
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(FakeHomeworkPicker()),
      );
      await tester.tap(find.text('Hoặc gõ đề bài'));
      await tester.pumpAndSettle();
      await tester.enterText(find.byType(TextField), 'Tính đạo hàm y = 3x^4');
      await tester.pump();
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      expect(find.byIcon(Icons.error_outline), findsNothing);
      expect(find.text('Đề bài'), findsOneWidget);
      expect(find.textContaining('quá lâu'), findsOneWidget);

      fail = false;
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      expect(find.text('Xác định hệ số'), findsOneWidget);
    });

    testApp('Đợt 6: đáp án chưa kiểm ⇒ nhắc tự thế lại; gõ đề thì mời chụp', (
      tester,
    ) async {
      final b = homeworkBackend(
        hints: () => jsonBody(homeworkHintsJson(answerChecked: false)),
      );
      await pumpApp(
        tester,
        backend: b,
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(FakeHomeworkPicker()),
      );
      await tester.tap(find.text('Hoặc gõ đề bài'));
      await tester.pumpAndSettle();
      // Không có ảnh: không hiện "Chụp lại" (Đợt 5 còn hiện).
      expect(find.text('Chụp lại'), findsNothing);
      expect(find.text('Chụp ảnh đề thay vì gõ'), findsOneWidget);
      await tester.enterText(find.byType(TextField), 'Chứng minh tam giác cân');
      await tester.pump();
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      for (var i = 2; i <= 4; i++) {
        await tester.tap(find.text('Gợi ý tiếp ($i/4)'));
        await tester.pumpAndSettle();
      }
      await tester.tap(find.text('Xem đáp án'));
      await tester.pumpAndSettle();
      await tester.scrollUntilVisible(
        find.textContaining('Em hãy tự kiểm tra lại'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(
        find.text(
          'Máy đã giải lại, thế số vào từng câu của đề và kiểm tra đáp số này.',
        ),
        findsNothing,
      );
    });

    testApp('Đợt 5: có ảnh thì vẫn là "Chụp lại"', (tester) async {
      await pumpApp(
        tester,
        backend: homeworkBackend(),
        location: '/tro-giang/chup-bai',
        extra: homeworkOverrides(FakeHomeworkPicker(fakeJpeg)),
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      // Đề có công thức display giữa dòng (Đợt 10) ⇒ nút ở dưới màn hình.
      await tester.scrollUntilVisible(
        find.text('Chụp lại'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Chụp lại'), findsOneWidget);
      expect(find.text('Chụp ảnh đề thay vì gõ'), findsNothing);
    });

    testApp('màn Trợ giảng có lối vào Chụp bài tập', (tester) async {
      await pumpApp(
        tester,
        backend: homeworkBackend(),
        location: '/tro-giang',
        extra: homeworkOverrides(FakeHomeworkPicker()),
      );
      await tester.tap(find.text('Chụp bài tập'));
      await tester.pumpAndSettle();
      expect(find.text('Bí bài nào, chụp lên đây'), findsOneWidget);
    });
  });
}
