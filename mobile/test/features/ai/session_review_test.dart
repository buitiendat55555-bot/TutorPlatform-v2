import 'dart:async';
import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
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

class _Repo implements SessionReviewRepository {
  final calls = <String>[];
  Completer<SessionReview>? hold;
  AppException? error;

  @override
  Future<SessionReview> create(String sessionId) async {
    calls.add(sessionId);
    if (error case final e?) throw e;
    if (hold case final h?) return await h.future;
    return SessionReview.fromJson(reviewJson());
  }
}

const _path = '/on-buoi-hoc/s-42?title=To%C3%A1n%20%C2%B7%2005%2F12%2F2026';

void main() {
  group('SessionReviewController', () {
    test('giới thiệu → đang soạn → xong; không gửi hai lần', () async {
      final repo = _Repo()..hold = Completer();
      final c = SessionReviewController(repository: repo, sessionId: 's-42');
      final first = c.create();
      expect(c.state.stage, SessionReviewStage.generating);
      expect(c.state.startedAt, isNotNull);
      await c.create();
      expect(repo.calls, ['s-42']);
      repo.hold!.complete(SessionReview.fromJson(reviewJson()));
      await first;
      expect(c.state.stage, SessionReviewStage.done);
      expect(c.state.review!.cardCount, 2);
      expect(c.state.review!.questionCount, 2);
      c.dispose();
    });

    test('lỗi ⇒ về giới thiệu kèm lỗi, thử lại được', () async {
      final repo = _Repo()
        ..error = const AppException(status: 400, code: 'ai.review_no_lecture');
      final c = SessionReviewController(repository: repo, sessionId: 's-1');
      await c.create();
      expect(c.state.stage, SessionReviewStage.intro);
      expect(c.state.error, isA<AppException>());
      repo.error = null;
      await c.create();
      expect(c.state.stage, SessionReviewStage.done);
      expect(c.state.error, isNull);
    });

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
        ..on('POST /api/ai/session-reviews', (_) => reply.future)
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
      final sent = b.api.requests.singleWhere(
        (r) => r.path == '/api/ai/session-reviews',
      );
      expect(
        (sent.data is String ? jsonDecode(sent.data as String) : sent.data)
            as Map,
        {'sessionId': 's-42'},
      );

      now = now.add(const Duration(seconds: 5));
      await tester.pump(const Duration(seconds: 1));
      expect(find.text('Đã chờ 5 giây'), findsOneWidget);

      reply.complete(jsonBody(reviewJson()));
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
          'POST /api/ai/session-reviews',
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
          'POST /api/ai/session-reviews',
          (_) => jsonBody(reviewJson(withQuiz: false)),
        );
      await pumpApp(tester, backend: b, location: _path);
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      expect(find.text('2 thẻ ghi nhớ'), findsOneWidget);
      expect(find.textContaining('câu trắc nghiệm'), findsNothing);
      expect(find.textContaining('chưa soạn được câu hỏi'), findsOneWidget);
    });

    testApp('gia sư không vào được màn bài ôn (chỉ học viên)', (tester) async {
      final b = aiBackend(role: 'Tutor');
      await pumpApp(tester, backend: b, location: _path);
      expect(find.text('Ôn lại buổi học này'), findsNothing);
    });
  });
}
