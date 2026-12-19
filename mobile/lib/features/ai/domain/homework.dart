import 'dart:async';
import 'dart:math';

import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/network/api_exception.dart';

/// Đề bài đọc từ ảnh (`POST /api/ai/homework/read`).
@immutable
class HomeworkPhoto {
  const new({required this.problem, required this.durationMs});

  factory fromJson(Map<String, Object?> json) => HomeworkPhoto(
    problem: (json['problem'] as String?) ?? '',
    durationMs: (json['durationMs'] as num?)?.toInt() ?? 0,
  );

  final String problem;
  final int durationMs;
}

@immutable
class HomeworkStep {
  const new({required this.title, required this.hint});

  final String title;
  final String hint;
}

/// Bộ gợi ý từng bước (`POST /api/ai/homework/hints`).
@immutable
class HomeworkHints {
  const new({
    required this.problem,
    required this.requirements,
    required this.steps,
    required this.answer,
    required this.durationMs,
    this.answerChecked = false,
  });

  factory fromJson(Map<String, Object?> json) {
    List<Object?> list(String key) => (json[key] as List?) ?? const [];
    return HomeworkHints(
      problem: (json['problem'] as String?) ?? '',
      requirements: [...list('requirements').whereType<String>()],
      steps: [
        for (final s in list('steps').whereType<Map<Object?, Object?>>())
          HomeworkStep(
            title: (s['title'] as String?) ?? '',
            hint: (s['hint'] as String?) ?? '',
          ),
      ],
      answer: (json['answer'] as String?) ?? '',
      durationMs: (json['durationMs'] as num?)?.toInt() ?? 0,
      answerChecked: json['answerChecked'] == true,
    );
  }

  final String problem;
  final List<String> requirements;
  final List<HomeworkStep> steps;
  final String answer;
  final int durationMs;

  /// Đợt 6–7: máy chủ đã giải lại bằng máy tính, thế số kiểm tra và đối chiếu
  /// từng câu dữ kiện của đề. Máy chủ cũ (thiếu trường) ⇒ `false` (chưa kiểm).
  final bool answerChecked;
}

/// Bước máy chủ đang làm khi soạn gợi ý (Đợt 10,
/// `GET /api/ai/homework/hints/progress/{id}`).
enum HintsPhase { queued, planning, verifying, writing, done, failed }

/// Tiến trình thật của một lần xin gợi ý. [fastMode]: máy chủ chạy chế độ
/// demo nhanh (model 3B) ⇒ app ước lượng thời gian theo đúng chế độ.
@immutable
class HomeworkProgress {
  const new({
    required this.phase,
    required this.elapsedMs,
    required this.stageElapsedMs,
    required this.fastMode,
  });

  factory fromJson(Map<String, Object?> json) => HomeworkProgress(
    phase: switch (json['stage']) {
      'Planning' => HintsPhase.planning,
      'Verifying' => HintsPhase.verifying,
      'Writing' => HintsPhase.writing,
      'Done' => HintsPhase.done,
      'Failed' => HintsPhase.failed,
      _ => HintsPhase.queued,
    },
    elapsedMs: (json['elapsedMs'] as num?)?.toInt() ?? 0,
    stageElapsedMs: (json['stageElapsedMs'] as num?)?.toInt() ?? 0,
    fastMode: json['fastMode'] == true,
  );

  final HintsPhase phase;
  final int elapsedMs;
  final int stageElapsedMs;
  final bool fastMode;
}

/// Id ngẫu nhiên dạng GUID v4 để đọc tiến trình (máy chủ ràng `{id:guid}`).
String newProgressId([Random? random]) {
  final r = random ?? Random.secure();
  final b = List<int>.generate(16, (_) => r.nextInt(256));
  b[6] = (b[6] & 0x0f) | 0x40;
  b[8] = (b[8] & 0x3f) | 0x80;
  final h = [for (final x in b) x.toRadixString(16).padLeft(2, '0')].join();
  return '${h.substring(0, 8)}-${h.substring(8, 12)}-${h.substring(12, 16)}-'
      '${h.substring(16, 20)}-${h.substring(20)}';
}

abstract class HomeworkRepository {
  Future<HomeworkPhoto> readPhoto(Uint8List image);

  /// [progressId]: id để đọc tiến trình qua [progress] trong lúc chờ.
  Future<HomeworkHints> hints(String problem, {String? progressId});

  /// Tiến trình của lần xin gợi ý [progressId]; `null` khi chưa có/không đọc
  /// được (máy chủ cũ, hết hạn, mất mạng) — app giữ ước lượng chung.
  Future<HomeworkProgress?> progress(String progressId);
}

/// Giới hạn khớp backend (`HomeworkLimits`).
abstract final class HomeworkRules {
  static const problemMin = 8;
  static const problemMax = 2000;
}

enum HomeworkStage { start, reading, review, solving, hints }

enum HomeworkHaptic { picked, reveal, answer }

/// Trạng thái màn "Chụp bài tập": ảnh → đề (xem/sửa) → gợi ý mở dần → đáp án.
@immutable
class HomeworkState {
  const new({
    this.stage = HomeworkStage.start,
    this.image,
    this.problem = '',
    this.readMs,
    this.visionUnavailable = false,
    this.hints,
    this.revealed = 0,
    this.answerShown = false,
    this.error,
    this.progress,
  });

  final HomeworkStage stage;
  final Uint8List? image;
  final String problem;
  final int? readMs;

  /// Máy chủ chưa có model đọc ảnh: chuyển sang cho người dùng tự gõ đề.
  final bool visionUnavailable;
  final HomeworkHints? hints;

  /// Số bước gợi ý đã mở (bước 1 mở sẵn khi có gợi ý).
  final int revealed;
  final bool answerShown;
  final Object? error;

  /// Tiến trình thật khi đang soạn gợi ý (Đợt 10); `null` = chưa biết.
  final HomeworkProgress? progress;

  bool get allRevealed => hints != null && revealed >= hints!.steps.length;

  bool get problemValid {
    final n = problem.trim().length;
    return n >= HomeworkRules.problemMin && n <= HomeworkRules.problemMax;
  }

  HomeworkState copyWith({
    HomeworkStage? stage,
    Uint8List? image,
    bool clearImage = false,
    String? problem,
    int? readMs,
    bool? visionUnavailable,
    HomeworkHints? hints,
    bool clearHints = false,
    int? revealed,
    bool? answerShown,
    Object? error,
    bool clearError = false,
    HomeworkProgress? progress,
    bool clearProgress = false,
  }) => HomeworkState(
    stage: stage ?? this.stage,
    image: clearImage ? null : image ?? this.image,
    problem: problem ?? this.problem,
    readMs: readMs ?? this.readMs,
    visionUnavailable: visionUnavailable ?? this.visionUnavailable,
    hints: clearHints ? null : hints ?? this.hints,
    revealed: revealed ?? this.revealed,
    answerShown: answerShown ?? this.answerShown,
    error: clearError ? null : error ?? this.error,
    progress: clearProgress ? null : progress ?? this.progress,
  );
}

/// Điều phối luồng chụp bài tập; không phụ thuộc widget (test thuần Dart).
class HomeworkController extends ChangeNotifier {
  new({
    required this._repository,
    Future<void> Function(HomeworkHaptic kind)? haptic,
    this.pollInterval = const Duration(milliseconds: 1500),
    String Function()? progressId,
  }) : _haptic = haptic ?? ((_) async {}),
       _progressId = progressId ?? newProgressId;

  final HomeworkRepository _repository;
  final Future<void> Function(HomeworkHaptic kind) _haptic;
  final String Function() _progressId;

  /// Nhịp đọc tiến trình khi đang soạn gợi ý.
  final Duration pollInterval;
  Timer? _poll;
  var _state = const HomeworkState();
  var _disposed = false;

  HomeworkState get state => _state;

  void _set(HomeworkState next) {
    if (_disposed) return;
    _state = next;
    notifyListeners();
  }

  /// Gửi ảnh vừa chụp/chọn để đọc đề.
  Future<void> readPhoto(Uint8List image) async {
    unawaited(_haptic(HomeworkHaptic.picked));
    _set(HomeworkState(stage: HomeworkStage.reading, image: image));
    try {
      final photo = await _repository.readPhoto(image);
      _set(
        _state.copyWith(
          stage: HomeworkStage.review,
          problem: photo.problem,
          readMs: photo.durationMs,
        ),
      );
    } on Object catch (e) {
      final code = e is AppException ? e.code : null;
      _set(
        _state.copyWith(
          stage: HomeworkStage.review,
          problem: '',
          visionUnavailable: code == 'ai.vision_unavailable',
          error: e,
        ),
      );
    }
  }

  /// Bỏ qua ảnh, tự gõ đề.
  void typeProblem() => _set(const HomeworkState(stage: HomeworkStage.review));

  void editProblem(String text) {
    if (text == _state.problem) return;
    _set(_state.copyWith(problem: text, clearError: true));
  }

  Future<void> solve() async {
    if (!_state.problemValid || _state.stage == HomeworkStage.solving) return;
    _set(
      _state.copyWith(
        stage: HomeworkStage.solving,
        clearError: true,
        clearProgress: true,
      ),
    );
    final id = _progressId();
    _startPolling(id);
    try {
      final hints = await _repository.hints(
        _state.problem.trim(),
        progressId: id,
      );
      _stopPolling();
      _set(
        _state.copyWith(
          stage: HomeworkStage.hints,
          hints: hints,
          revealed: hints.steps.isEmpty ? 0 : 1,
          answerShown: false,
        ),
      );
      unawaited(_haptic(HomeworkHaptic.reveal));
    } on Object catch (e) {
      _stopPolling();
      _set(_state.copyWith(stage: HomeworkStage.review, error: e));
    }
  }

  void _startPolling(String id) {
    _stopPolling();
    var busy = false;
    _poll = Timer.periodic(pollInterval, (_) async {
      if (busy) return;
      busy = true;
      try {
        final p = await _repository.progress(id);
        // Kết quả về muộn sau khi đã có gợi ý ⇒ bỏ.
        final waiting = _poll != null && _state.stage == HomeworkStage.solving;
        if (p != null && waiting) {
          _set(_state.copyWith(progress: p));
        }
      } on Object {
        // Đọc tiến trình chỉ để hiển thị: lỗi thì giữ ước lượng chung.
      } finally {
        busy = false;
      }
    });
  }

  void _stopPolling() {
    _poll?.cancel();
    _poll = null;
  }

  void revealNext() {
    final hints = _state.hints;
    if (hints == null || _state.allRevealed) return;
    _set(_state.copyWith(revealed: _state.revealed + 1));
    unawaited(_haptic(HomeworkHaptic.reveal));
  }

  void showAnswer() {
    if (!_state.allRevealed || _state.answerShown) return;
    _set(_state.copyWith(answerShown: true));
    unawaited(_haptic(HomeworkHaptic.answer));
  }

  /// Về màn đề để sửa rồi xin gợi ý lại (giữ ảnh).
  void backToProblem() => _set(
    _state.copyWith(
      stage: HomeworkStage.review,
      clearHints: true,
      revealed: 0,
      answerShown: false,
      clearError: true,
    ),
  );

  void reset() => _set(const HomeworkState());

  void dismissError() => _set(_state.copyWith(clearError: true));

  @override
  void dispose() {
    _disposed = true;
    _stopPolling();
    super.dispose();
  }
}
