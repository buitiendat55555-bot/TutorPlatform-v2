import 'dart:async';
import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/domain/session_review.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';

Map<String, Object?> reviewJson({bool withQuiz = true}) => {
  'flashcards': flashcardsJson(id: 'f-9'),
  'quiz': withQuiz ? quizJson(id: 'q-9') : null,
  'durationMs': 84210,
};

Map<String, Object?> jobJson(
  String step, {
  String id = 'j-1',
  bool withReview = false,
  int queuePosition = 0,
  String? errorCode,
  String? errorMessage,
  bool fastMode = false,
}) => {
  'id': id,
  'sessionId': 's-42',
  'step': step,
  'queuePosition': queuePosition,
  'review': withReview ? reviewJson() : null,
  'errorCode': errorCode,
  'errorMessage': errorMessage,
  'model': 'qwen2.5:7b-instruct',
  'createdAt': '2026-12-05T13:00:00Z',
  'updatedAt': '2026-12-05T13:00:00Z',
  'fastMode': fastMode,
};

SessionReviewJob jobOf(String step, {bool withReview = false}) =>
    SessionReviewJob.fromJson(jobJson(step, withReview: withReview));

/// Kho giả: mỗi lần hỏi trạng thái trả phần tử kế tiếp của [steps].
class _Repo implements SessionReviewRepository {
  final starts = <String>[];
  int polls = 0;
  AppException? error;
  Exception? pollError;
  SessionReviewJob? latestJob;
  Completer<void>? hold;
  List<SessionReviewJob> steps = [];

  @override
  Future<SessionReviewJob> start(String sessionId) async {
    starts.add(sessionId);
    if (error case final e?) throw e;
    if (hold case final h?) await h.future;
    return jobOf('Queued');
  }

  @override
  Future<SessionReviewJob> job(String jobId) async {
    polls++;
    if (pollError case final e?) throw e;
    return steps.removeAt(0);
  }

  @override
  Future<SessionReviewJob?> latest(String sessionId) async => latestJob;
}

const _fast = Duration(milliseconds: 1);

const _path = '/on-buoi-hoc/s-42?title=To%C3%A1n%20%C2%B7%2005%2F12%2F2026';

void main() {
  group('SessionReviewController', () {
    test(
      'tạo → theo từng bước của máy chủ → xong; không gửi hai lần',
      () async {
        final repo = _Repo()
          ..hold = Completer()
          ..steps = [
            jobOf('Reading'),
            jobOf('Flashcards'),
            jobOf('Quiz'),
            jobOf('Done', withReview: true),
          ];
        final c = SessionReviewController(
          repository: repo,
          sessionId: 's-42',
          pollInterval: _fast,
        );
        final seen = <ReviewStep>[];
        c.addListener(() => seen.add(c.state.step));
        final first = c.create();
        expect(c.state.stage, SessionReviewStage.generating);
        expect(c.state.startedAt, isNotNull);
        await c.create();
        expect(repo.starts, ['s-42']);
        repo.hold!.complete();
        await first;
        expect(c.state.stage, SessionReviewStage.done);
        expect(c.state.review!.cardCount, 2);
        expect(
          seen,
          containsAllInOrder([
            ReviewStep.queued,
            ReviewStep.reading,
            ReviewStep.flashcards,
            ReviewStep.quiz,
          ]),
        );
        c.dispose();
      },
    );

    test('lỗi khi bắt đầu ⇒ về giới thiệu kèm lỗi, thử lại được', () async {
      final repo = _Repo()
        ..error = const AppException(status: 400, code: 'ai.review_no_lecture');
      final c = SessionReviewController(
        repository: repo,
        sessionId: 's-1',
        pollInterval: _fast,
      );
      await c.create();
      expect(c.state.stage, SessionReviewStage.intro);
      expect(c.state.error, isA<AppException>());
      repo
        ..error = null
        ..steps = [jobOf('Done', withReview: true)];
      await c.create();
      expect(c.state.stage, SessionReviewStage.done);
      expect(c.state.error, isNull);
    });

    test(
      'máy chủ khởi động lại (404 việc) ⇒ dừng hỏi ngay, báo lý do',
      () async {
        final repo = _Repo()
          ..pollError = const AppException(
            status: 404,
            code: 'ai.review_job_not_found',
          );
        final c = SessionReviewController(
          repository: repo,
          sessionId: 's-1',
          pollInterval: _fast,
        );
        await c.create();
        expect(repo.polls, 1, reason: 'không thử lại vô ích');
        expect(c.state.stage, SessionReviewStage.intro);
        expect(errorMessage(c.state.error!), contains('khởi động lại'));
      },
    );

    test('việc hỏng ở máy chủ ⇒ lỗi kèm lý do để thử lại', () async {
      final repo = _Repo()
        ..steps = [
          SessionReviewJob.fromJson(
            jobJson(
              'Failed',
              errorCode: 'ai.timeout',
              errorMessage: 'Trợ giảng phản hồi quá lâu.',
            ),
          ),
        ];
      final c = SessionReviewController(
        repository: repo,
        sessionId: 's-1',
        pollInterval: _fast,
      );
      await c.create();
      expect(c.state.stage, SessionReviewStage.intro);
      expect((c.state.error! as AppException).code, 'ai.timeout');
    });

    test('mở lại màn: nối tiếp việc đang chạy, rồi xong', () async {
      final repo = _Repo()
        ..latestJob = jobOf('Flashcards')
        ..steps = [jobOf('Quiz'), jobOf('Done', withReview: true)];
      final c = SessionReviewController(
        repository: repo,
        sessionId: 's-42',
        pollInterval: _fast,
      );
      final resumed = c.resume();
      expect(repo.starts, isEmpty);
      await resumed;
      expect(c.state.stage, SessionReviewStage.done);
      expect(repo.starts, isEmpty, reason: 'không soạn lại');
    });

    test('mở lại màn: chưa có việc / việc cũ hỏng ⇒ ở giới thiệu', () async {
      final repo = _Repo();
      final c = SessionReviewController(repository: repo, sessionId: 's-42');
      await c.resume();
      expect(c.state.stage, SessionReviewStage.intro);
      repo.latestJob = jobOf('Failed');
      await c.resume();
      expect(c.state.stage, SessionReviewStage.intro);
      expect(c.state.error, isNull);
    });

    test(
      'mất mạng khi hỏi trạng thái: thử lại, quá 5 lần thì báo lỗi',
      () async {
        final repo = _Repo()..pollError = const AppException.network();
        final c = SessionReviewController(
          repository: repo,
          sessionId: 's-42',
          pollInterval: _fast,
        );
        await c.create();
        expect(repo.polls, SessionReviewController.maxPollFailures);
        expect(c.state.stage, SessionReviewStage.intro);
        expect((c.state.error! as AppException).isNetworkError, isTrue);
      },
    );

    test('fromJson: quiz null vẫn có thẻ', () {
      final r = SessionReview.fromJson(reviewJson(withQuiz: false));
      expect(r.quiz, isNull);
      expect(r.questionCount, 0);
      expect(r.cardCount, 2);
      expect(r.durationMs, 84210);
    });
  });

  group('Màn Ôn lại buổi học', () {
    testApp('bấm tạo → chờ có đồng hồ → hai thẻ kết quả → mở bộ thẻ', (
      tester,
    ) async {
      final reply = Completer<ResponseBody>();
      var now = DateTime.utc(2026, 12, 5, 13);
      final b = aiBackend()
        ..on(
          'POST /api/ai/session-reviews/jobs',
          (_) => jsonBody(jobJson('Queued', queuePosition: 1)),
        )
        ..on('GET /api/ai/session-reviews/jobs/j-1', (_) => reply.future)
        ..on(
          'GET /api/ai/study-items/f-9',
          (_) => jsonBody(flashcardsJson(id: 'f-9')),
        );
      await pumpApp(
        tester,
        backend: b,
        location: _path,
        extra: [nowProvider.overrideWithValue(() => now)],
      );
      expect(find.text('Ôn lại buổi học này'), findsOneWidget);
      expect(find.text('Toán · 05/12/2026'), findsOneWidget);
      expect(find.text('5–10 thẻ ghi nhớ'), findsOneWidget);

      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pump(const Duration(milliseconds: 300));
      expect(find.text('Trợ giảng đang soạn bài ôn…'), findsOneWidget);
      expect(find.text('Đã chờ 0 giây'), findsOneWidget);
      // Máy chủ báo đang chờ lượt sau một bài ôn khác.
      expect(
        find.text('Đang chờ lượt: còn 1 bài ôn trước bạn'),
        findsOneWidget,
      );
      final sent = b.api.requests.singleWhere(
        (r) => r.path == '/api/ai/session-reviews/jobs',
      );
      expect(
        (sent.data is String ? jsonDecode(sent.data as String) : sent.data)
            as Map,
        {'sessionId': 's-42'},
      );

      now = now.add(const Duration(seconds: 5));
      await tester.pump(const Duration(seconds: 1));
      expect(find.text('Đã chờ 5 giây'), findsOneWidget);
      expect(find.text('Đọc lời giảng và tóm tắt buổi học'), findsOneWidget);

      reply.complete(jsonBody(jobJson('Done', withReview: true)));
      // Lần hỏi trạng thái kế tiếp (mỗi 2 giây) nhận kết quả.
      await tester.pump(const Duration(seconds: 2));
      await tester.pumpAndSettle();
      expect(find.text('Bài ôn đã sẵn sàng'), findsOneWidget);
      expect(
        find.text('Soạn trong 84 giây từ chính buổi học của bạn.'),
        findsOneWidget,
      );
      expect(find.text('2 thẻ ghi nhớ'), findsOneWidget);
      expect(find.text('Đạo hàm là gì?'), findsOneWidget);
      expect(find.text('2 câu trắc nghiệm'), findsOneWidget);
      // Ký hiệu mũ trơn của model hiển thị thành chữ số trên (prettyMath).
      expect(find.text('Đạo hàm của x² là?'), findsOneWidget);

      await tester.tap(find.text('Lật thẻ ôn ngay'));
      await tester.pumpAndSettle();
      expect(
        b.api.requests.where((r) => r.path == '/api/ai/study-items/f-9'),
        isNotEmpty,
      );
    });

    testApp('không có lời giảng: báo tiếng Việt, ở lại để thử lại', (
      tester,
    ) async {
      final b = aiBackend()
        ..on(
          'POST /api/ai/session-reviews/jobs',
          (_) => problemBody(400, code: 'ai.review_no_lecture'),
        );
      await pumpApp(tester, backend: b, location: _path);
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      expect(find.textContaining('chưa có lời giảng'), findsOneWidget);
      expect(find.text('Tạo bài ôn từ buổi này'), findsOneWidget);
    });

    testApp('chưa soạn được quiz: vẫn mở thẻ, có lời giải thích', (
      tester,
    ) async {
      final b = aiBackend()
        ..on(
          'POST /api/ai/session-reviews/jobs',
          (_) => jsonBody(
            jobJson('Done')..['review'] = reviewJson(withQuiz: false),
          ),
        );
      await pumpApp(tester, backend: b, location: _path);
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      expect(find.text('2 thẻ ghi nhớ'), findsOneWidget);
      expect(find.textContaining('câu trắc nghiệm'), findsNothing);
      expect(find.textContaining('chưa soạn được câu hỏi'), findsOneWidget);
    });

    testApp('mở lại màn khi đang soạn: hiện bước hiện tại, không tạo lại', (
      tester,
    ) async {
      final b = aiBackend()
        ..on(
          'GET /api/ai/session-reviews/jobs/latest',
          (_) => jsonBody(jobJson('Quiz')),
        )
        ..on(
          'GET /api/ai/session-reviews/jobs/j-1',
          (_) => jsonBody(jobJson('Quiz')),
        );
      await pumpApp(tester, backend: b, location: _path);
      await tester.pump(const Duration(milliseconds: 300));
      expect(find.text('Trợ giảng đang soạn bài ôn…'), findsOneWidget);
      // Bước đang làm in đậm (tắt chuyển động trong test ⇒ không có vòng quay).
      final quiz = tester.widget<Text>(find.text('Soạn câu hỏi trắc nghiệm'));
      expect(quiz.style?.fontWeight, FontWeight.w600);
      expect(b.api.count('/api/ai/session-reviews/jobs'), 0);
      expect(find.textContaining('Thường mất 1–3 phút'), findsOneWidget);
      expect(find.textContaining('rời màn này'), findsOneWidget);
    });

    testApp(
      'Đợt 10: chế độ nhanh (3B) ⇒ ước lượng 10–40 giây, không phải 1–3 phút',
      (tester) async {
        final b = aiBackend()
          ..on(
            'GET /api/ai/session-reviews/jobs/latest',
            (_) => jsonBody(jobJson('Flashcards', fastMode: true)),
          )
          ..on(
            'GET /api/ai/session-reviews/jobs/j-1',
            (_) => jsonBody(jobJson('Flashcards', fastMode: true)),
          );
        await pumpApp(tester, backend: b, location: _path);
        await tester.pump(const Duration(milliseconds: 300));
        expect(find.textContaining('thường 10–40 giây'), findsOneWidget);
        expect(find.textContaining('1–3 phút'), findsNothing);
      },
    );

    testApp('việc hỏng ở máy chủ: báo lý do, cho thử lại', (tester) async {
      final b = aiBackend()
        ..on(
          'GET /api/ai/session-reviews/jobs/latest',
          (_) => problemBody(404, code: 'ai.review_job_not_found'),
        )
        ..on(
          'POST /api/ai/session-reviews/jobs',
          (_) => jsonBody(
            jobJson(
              'Failed',
              errorCode: 'ai.unavailable_x',
              errorMessage: 'Máy trợ giảng đang tắt.',
            ),
          ),
        );
      await pumpApp(tester, backend: b, location: _path);
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      expect(find.text('Máy trợ giảng đang tắt.'), findsOneWidget);
      expect(find.text('Tạo bài ôn từ buổi này'), findsOneWidget);
    });

    testApp('gia sư không vào được màn bài ôn (chỉ học viên)', (tester) async {
      final b = aiBackend(role: 'Tutor');
      await pumpApp(tester, backend: b, location: _path);
      expect(find.text('Ôn lại buổi học này'), findsNothing);
    });
  });
}
