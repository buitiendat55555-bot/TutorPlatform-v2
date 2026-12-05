import 'dart:async';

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

abstract class HomeworkRepository {
  Future<HomeworkPhoto> readPhoto(Uint8List image);

  Future<HomeworkHints> hints(String problem);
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
  );
}

/// Điều phối luồng chụp bài tập; không phụ thuộc widget (test thuần Dart).
class HomeworkController extends ChangeNotifier {
  new({
    required this._repository,
    Future<void> Function(HomeworkHaptic kind)? haptic,
  }) : _haptic = haptic ?? ((_) async {});

  final HomeworkRepository _repository;
  final Future<void> Function(HomeworkHaptic kind) _haptic;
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
    _set(_state.copyWith(stage: HomeworkStage.solving, clearError: true));
    try {
      final hints = await _repository.hints(_state.problem.trim());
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
      _set(_state.copyWith(stage: HomeworkStage.review, error: e));
    }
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
    super.dispose();
  }
}
