import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';

/// Bài ôn sinh từ lời giảng + tóm tắt của MỘT buổi học (Đợt 7,
/// `/api/ai/session-reviews/jobs`, chạy nền từ Đợt 8): một bộ thẻ ghi nhớ và (nếu soạn được) một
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

/// Bước của việc soạn bài ôn chạy nền (Đợt 8, `SessionReviewStep`).
enum ReviewStep {
  queued,
  reading,
  flashcards,
  quiz,
  done,
  failed;

  static ReviewStep parse(Object? value) => switch (value) {
    'Reading' => reading,
    'Flashcards' => flashcards,
    'Quiz' => quiz,
    'Done' => done,
    'Failed' => failed,
    _ => queued,
  };

  bool get finished => this == done || this == failed;
}

/// Trạng thái một việc soạn bài ôn (`SessionReviewJobDto`): máy chủ soạn
/// nền, app hỏi lại mỗi vài giây; rời màn rồi quay lại vẫn nối tiếp được.
@immutable
class SessionReviewJob {
  const new({
    required this.id,
    required this.step,
    this.queuePosition = 0,
    this.review,
    this.errorCode,
    this.errorMessage,
    this.createdAt,
    this.fastMode = false,
  });

  factory fromJson(Map<String, Object?> json) => SessionReviewJob(
    id: json['id']! as String,
    step: ReviewStep.parse(json['step']),
    queuePosition: (json['queuePosition'] as num?)?.toInt() ?? 0,
    review: switch (json['review']) {
      final Map<Object?, Object?> r => SessionReview.fromJson(
        r.cast<String, Object?>(),
      ),
      _ => null,
    },
    errorCode: json['errorCode'] as String?,
    errorMessage: json['errorMessage'] as String?,
    fastMode: json['fastMode'] == true,
    createdAt: switch (json['createdAt']) {
      final String t => DateTime.tryParse(t),
      _ => null,
    },
  );

  final String id;
  final ReviewStep step;

  /// Số bài ôn đứng trước (chỉ khi [step] = queued).
  final int queuePosition;
  final SessionReview? review;
  final String? errorCode;
  final String? errorMessage;
  final DateTime? createdAt;

  /// Đợt 10: máy chủ soạn bằng model 3B của chế độ demo nhanh.
  final bool fastMode;

  /// Lỗi của việc đã hỏng, dạng [AppException] để dùng chung `errorMessage`.
  AppException get failure =>
      AppException(status: 400, code: errorCode, detail: errorMessage);
}

abstract class SessionReviewRepository {
  /// Bắt đầu soạn nền cho [sessionId] (buổi 1-1 hoặc lớp nhóm). Đang có việc
  /// cho buổi này thì máy chủ trả lại việc đó.
  Future<SessionReviewJob> start(String sessionId);

  Future<SessionReviewJob> job(String jobId);

  /// Việc mới nhất của tôi cho buổi này; `null` nếu chưa từng tạo/đã hết hạn.
  Future<SessionReviewJob?> latest(String sessionId);
}

enum SessionReviewStage { intro, generating, done }

@immutable
class SessionReviewState {
  const new({
    this.stage = SessionReviewStage.intro,
    this.review,
    this.error,
    this.startedAt,
    this.step = ReviewStep.queued,
    this.queuePosition = 0,
    this.fastMode = false,
  });

  final SessionReviewStage stage;
  final SessionReview? review;

  /// Lỗi lần tạo gần nhất (hiện ở màn giới thiệu, cho thử lại).
  final Object? error;

  /// Lúc bắt đầu soạn — đồng hồ "Đã chờ … giây" tính từ đây.
  final DateTime? startedAt;

  /// Bước máy chủ đang làm (khi [stage] = generating).
  final ReviewStep step;
  final int queuePosition;

  /// Chế độ nhanh (3B) ⇒ ước lượng 10–40 giây thay vì 1–3 phút.
  final bool fastMode;
}

/// Luồng màn "Bài ôn từ buổi học": giới thiệu → đang soạn (theo từng bước của
/// máy chủ) → xong. Mở màn thì nối tiếp việc mới nhất của buổi (đang chạy hoặc
/// đã xong). Lỗi quay về giới thiệu kèm lỗi để thử lại. Mất mạng khi hỏi trạng
/// thái thì thử lại; [maxPollFailures] lần liền thì báo lỗi (việc vẫn chạy ở
/// máy chủ, mở lại màn sẽ nối tiếp).
class SessionReviewController extends ChangeNotifier {
  new({
    required this._repository,
    required this.sessionId,
    DateTime Function()? now,
    this.pollInterval = const Duration(seconds: 2),
  }) : _now = now ?? DateTime.now;

  static const maxPollFailures = 5;

  final SessionReviewRepository _repository;
  final String sessionId;
  final DateTime Function() _now;
  final Duration pollInterval;
  var _state = const SessionReviewState();
  var _disposed = false;
  var _busy = false;

  SessionReviewState get state => _state;

  void _set(SessionReviewState next) {
    if (_disposed) return;
    _state = next;
    notifyListeners();
  }

  /// Mở màn: có việc đang chạy thì hiện tiến trình, đã xong thì hiện kết quả.
  /// Lỗi khi hỏi (mạng) thì ở lại màn giới thiệu, không báo lỗi.
  Future<void> resume() async {
    if (_busy) return;
    _busy = true;
    try {
      final job = await _repository.latest(sessionId);
      if (job == null || job.step == ReviewStep.failed) return;
      await _follow(job);
    } on Object {
      // Không chặn người học: vẫn bấm "Tạo bài ôn" được.
    } finally {
      _busy = false;
    }
  }

  Future<void> create() async {
    if (_busy || _state.stage == SessionReviewStage.generating) return;
    _busy = true;
    _set(
      SessionReviewState(
        stage: SessionReviewStage.generating,
        startedAt: _now(),
      ),
    );
    try {
      await _follow(await _repository.start(sessionId));
    } on Object catch (e) {
      _set(SessionReviewState(error: e));
    } finally {
      _busy = false;
    }
  }

  Future<void> _follow(SessionReviewJob first) async {
    var job = first;
    final startedAt = _state.startedAt ?? job.createdAt?.toLocal() ?? _now();
    var failures = 0;
    while (!_disposed) {
      switch (job.step) {
        case ReviewStep.done when job.review != null:
          _set(
            SessionReviewState(
              stage: SessionReviewStage.done,
              review: job.review,
            ),
          );
          return;
        case ReviewStep.done || ReviewStep.failed:
          _set(SessionReviewState(error: job.failure));
          return;
        case ReviewStep.queued ||
            ReviewStep.reading ||
            ReviewStep.flashcards ||
            ReviewStep.quiz:
          _set(
            SessionReviewState(
              stage: SessionReviewStage.generating,
              startedAt: startedAt,
              step: job.step,
              queuePosition: job.queuePosition,
              fastMode: job.fastMode,
            ),
          );
      }
      if (!await _wait()) return;
      try {
        job = await _repository.job(job.id);
        failures = 0;
      } on Object catch (e) {
        // 404: máy chủ khởi động lại làm mất việc (hàng đợi trong bộ nhớ) ⇒
        // báo ngay để bấm tạo lại, không thử thêm vô ích.
        if (e is AppException && e.code == 'ai.review_job_not_found') {
          _set(SessionReviewState(error: e));
          return;
        }
        // Việc vẫn chạy ở máy chủ; mở lại màn sẽ nối tiếp.
        if (++failures >= maxPollFailures) {
          _set(SessionReviewState(error: e));
          return;
        }
      }
    }
  }

  Timer? _timer;
  Completer<bool>? _waiting;

  /// Chờ [pollInterval]; rời màn (dispose) thì huỷ ngay, trả `false`.
  Future<bool> _wait() {
    final waiting = _waiting = Completer<bool>();
    _timer = Timer(pollInterval, () => waiting.complete(true));
    return waiting.future;
  }

  @override
  void dispose() {
    _disposed = true;
    _timer?.cancel();
    if (_waiting case final w? when !w.isCompleted) w.complete(false);
    super.dispose();
  }
}
