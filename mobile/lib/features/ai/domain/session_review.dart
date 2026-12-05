import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';

/// Bài ôn sinh từ lời giảng + tóm tắt của MỘT buổi học (Đợt 7,
/// `POST /api/ai/session-reviews`): một bộ thẻ ghi nhớ và (nếu soạn được) một
/// bài trắc nghiệm ngắn. Cả hai là `StudyItem` thường nên mở bằng màn thẻ/quiz
/// sẵn có và nằm trong "Nội dung ôn tập".
@immutable
class SessionReview {
  const new({
    required this.flashcards,
    required this.quiz,
    required this.durationMs,
  });

  factory fromJson(Map<String, Object?> json) => SessionReview(
    flashcards: StudyItem.fromJson(
      (json['flashcards']! as Map).cast<String, Object?>(),
    ),
    quiz: switch (json['quiz']) {
      final Map<Object?, Object?> q => StudyItem.fromJson(
        q.cast<String, Object?>(),
      ),
      _ => null,
    },
    durationMs: (json['durationMs'] as num?)?.toInt() ?? 0,
  );

  final StudyItem flashcards;

  /// `null` khi model không soạn được câu hỏi đạt yêu cầu (thẻ vẫn dùng được).
  final StudyItem? quiz;
  final int durationMs;

  int get cardCount => flashcards.flashcards?.cards.length ?? 0;
  int get questionCount => quiz?.quiz?.questions.length ?? 0;
}

abstract class SessionReviewRepository {
  /// [sessionId]: id buổi 1-1 (`BookingSession`) hoặc id lớp học nhóm.
  Future<SessionReview> create(String sessionId);
}

enum SessionReviewStage { intro, generating, done }

@immutable
class SessionReviewState {
  const new({
    this.stage = SessionReviewStage.intro,
    this.review,
    this.error,
    this.startedAt,
  });

  final SessionReviewStage stage;
  final SessionReview? review;

  /// Lỗi lần tạo gần nhất (hiện ở màn giới thiệu, cho thử lại).
  final Object? error;

  /// Lúc bấm tạo — đồng hồ "Đã chờ … giây" tính từ đây.
  final DateTime? startedAt;
}

/// Luồng màn "Bài ôn từ buổi học": giới thiệu → đang soạn → xong. Lỗi quay
/// về giới thiệu kèm lỗi để thử lại. Không gửi hai yêu cầu cùng lúc.
class SessionReviewController extends ChangeNotifier {
  new({
    required this._repository,
    required this.sessionId,
    DateTime Function()? now,
  }) : _now = now ?? DateTime.now;

  final SessionReviewRepository _repository;
  final String sessionId;
  final DateTime Function() _now;
  var _state = const SessionReviewState();
  var _disposed = false;

  SessionReviewState get state => _state;

  void _set(SessionReviewState next) {
    if (_disposed) return;
    _state = next;
    notifyListeners();
  }

  Future<void> create() async {
    if (_state.stage == SessionReviewStage.generating) return;
    _set(
      SessionReviewState(
        stage: SessionReviewStage.generating,
        startedAt: _now(),
      ),
    );
    try {
      final review = await _repository.create(sessionId);
      _set(SessionReviewState(stage: SessionReviewStage.done, review: review));
    } on Object catch (e) {
      _set(SessionReviewState(error: e));
    }
  }

  @override
  void dispose() {
    _disposed = true;
    super.dispose();
  }
}
