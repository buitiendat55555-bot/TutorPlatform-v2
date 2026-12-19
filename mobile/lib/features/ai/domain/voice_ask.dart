import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/voice_speech.dart';

/// Giọng đọc trên điện thoại (TTS); test thay bằng bản giả.
abstract class VoiceSpeaker {
  /// `false` khi máy không có giọng tiếng Việt.
  Future<bool> prepare();

  /// Đọc xong mới trả về.
  Future<void> speak(String text);

  Future<void> stop();
}

/// Phần backend mà màn hỏi bằng giọng nói cần (Whisper + hội thoại + SSE).
abstract class VoiceAskBackend {
  Future<String> transcribe(Uint8List wav, {CancelToken? cancelToken});

  Future<String> createConversation(String title);

  Stream<AiChunk> ask({
    required String conversationId,
    required String question,
    required AiMode mode,
    CancelToken? cancelToken,
  });
}

enum VoicePhase {
  idle,

  /// Chưa có quyền micro: giải thích trước khi xin.
  rationale,

  /// Bị từ chối vĩnh viễn: chỉ mở được cài đặt.
  blocked,
  listening,
  transcribing,

  /// Đã gửi câu hỏi, chờ chữ đầu tiên.
  thinking,
  answering,
}

enum VoiceTurnStatus { streaming, done, stopped, failed, moderated }

enum VoiceHaptic { start, stop, answered }

class VoiceTurn {
  const new({
    required this.question,
    this.answer = '',
    this.status = VoiceTurnStatus.streaming,
    this.error,
    this.listenMs = 0,
    this.transcribeMs = 0,
    this.firstTokenMs,
  });

  final String question;
  final String answer;
  final VoiceTurnStatus status;
  final Object? error;

  /// Thời lượng câu hỏi đã nói.
  final int listenMs;

  /// Whisper chuyển giọng thành chữ mất bao lâu.
  final int transcribeMs;

  /// Từ lúc gửi câu hỏi tới chữ đầu tiên của câu trả lời.
  final int? firstTokenMs;

  VoiceTurn copyWith({
    String? answer,
    VoiceTurnStatus? status,
    Object? error,
    int? firstTokenMs,
  }) => VoiceTurn(
    question: question,
    answer: answer ?? this.answer,
    status: status ?? this.status,
    error: error ?? this.error,
    listenMs: listenMs,
    transcribeMs: transcribeMs,
    firstTokenMs: firstTokenMs ?? this.firstTokenMs,
  );
}

/// Nhắc nhẹ dưới nút micro.
enum VoiceNotice {
  none,

  /// Thả nút quá sớm.
  tooShort,

  /// Whisper không nghe ra chữ nào.
  notHeard,
}

class VoiceAskState {
  const new({
    this.phase = VoicePhase.idle,
    this.turns = const [],
    this.elapsed = Duration.zero,
    this.level = 0,
    this.mode = AiMode.explain,
    this.muted = false,
    this.speaking = false,
    this.speakingIndex,
    this.voiceMissing = false,
    this.notice = VoiceNotice.none,
    this.error,
  });

  final VoicePhase phase;
  final List<VoiceTurn> turns;
  final Duration elapsed;

  /// Mức âm lượng micro 0..1.
  final double level;
  final AiMode mode;
  final bool muted;
  final bool speaking;

  /// Lượt đang được đọc to.
  final int? speakingIndex;

  /// Máy chưa cài giọng đọc tiếng Việt.
  final bool voiceMissing;
  final VoiceNotice notice;

  /// Lỗi ghi âm/chuyển giọng (lỗi trả lời nằm trong từng lượt).
  final Object? error;

  bool get busy =>
      phase == VoicePhase.transcribing ||
      phase == VoicePhase.thinking ||
      phase == VoicePhase.answering;

  VoiceAskState copyWith({
    VoicePhase? phase,
    List<VoiceTurn>? turns,
    Duration? elapsed,
    double? level,
    AiMode? mode,
    bool? muted,
    bool? speaking,
    int? Function()? speakingIndex,
    bool? voiceMissing,
    VoiceNotice? notice,
    Object? Function()? error,
  }) => VoiceAskState(
    phase: phase ?? this.phase,
    turns: turns ?? this.turns,
    elapsed: elapsed ?? this.elapsed,
    level: level ?? this.level,
    mode: mode ?? this.mode,
    muted: muted ?? this.muted,
    speaking: speaking ?? this.speaking,
    speakingIndex: speakingIndex == null ? this.speakingIndex : speakingIndex(),
    voiceMissing: voiceMissing ?? this.voiceMissing,
    notice: notice ?? this.notice,
    error: error == null ? this.error : error(),
  );
}

/// Giữ nút để nói: ghi âm ⇒ Whisper (máy chủ của lớp) ⇒ gửi câu hỏi ⇒ chữ
/// stream ra màn hình và được đọc to từng câu ngay khi câu đó trọn.
class VoiceAskController extends ChangeNotifier {
  new({
    required this._recorder,
    required this._permissions,
    required this._backend,
    required this._speaker,
    required this._lexicon,
    required this._conversationTitle,
    Future<void> Function(VoiceHaptic kind)? haptic,
    DateTime Function()? now,
  }) : _haptic = haptic ?? ((_) async {}),
       _now = now ?? DateTime.now;

  /// Thả nút sớm hơn thế này coi như bấm nhầm.
  static const Duration minHold = Duration(milliseconds: 700);

  /// Backend nhận tối đa 60 giây.
  static const Duration maxHold = Duration(seconds: 60);

  final VoiceRecorder _recorder;
  final PermissionGateway _permissions;
  final VoiceAskBackend _backend;
  final VoiceSpeaker _speaker;
  final SpeechLexicon _lexicon;

  /// Tiêu đề hội thoại tạo cho các câu hỏi bằng giọng nói.
  final String _conversationTitle;
  final Future<void> Function(VoiceHaptic kind) _haptic;
  final DateTime Function() _now;

  var _state = const VoiceAskState();
  VoiceAskState get state => _state;

  String? _conversationId;
  late DateTime _pressedAt;
  bool _held = false;
  bool _disposed = false;
  Timer? _ticker;
  StreamSubscription<double>? _levels;
  StreamSubscription<AiChunk>? _answer;
  CancelToken? _token;
  bool? _voiceReady;

  final List<String> _queue = [];
  bool _pumping = false;
  int _speechEpoch = 0;
  var _splitter = SentenceSplitter();

  void _set(VoiceAskState next) {
    if (_disposed) return;
    _state = next;
    notifyListeners();
  }

  // ---- Micro ----

  /// Ngón tay chạm nút micro.
  Future<void> pressStart() async {
    if (_state.phase == VoicePhase.transcribing ||
        _state.phase == VoicePhase.listening) {
      return;
    }
    _held = true;
    // Nói chen: dừng giọng đọc và câu trả lời đang chạy.
    await _interrupt();
    final status = await _permissions.status(MediaPermission.microphone);
    if (_disposed) return;
    switch (status) {
      case PermissionResult.granted:
        // Người dùng có thể đã thả tay trong lúc kiểm tra quyền.
        if (!_held) return;
        await _startRecording();
      case PermissionResult.denied:
        _held = false;
        _set(_state.copyWith(phase: VoicePhase.rationale));
      case PermissionResult.permanentlyDenied:
        _held = false;
        _set(_state.copyWith(phase: VoicePhase.blocked));
    }
  }

  /// Người dùng đồng ý sau khi đọc lý do ⇒ xin quyền hệ thống. Có quyền thì
  /// quay về chờ giữ nút (không tự ghi khi tay không còn trên nút).
  Future<void> allowMicrophone() async {
    final r = await _permissions.request(MediaPermission.microphone);
    _set(
      _state.copyWith(
        phase: switch (r) {
          PermissionResult.granted => VoicePhase.idle,
          PermissionResult.denied => VoicePhase.rationale,
          PermissionResult.permanentlyDenied => VoicePhase.blocked,
        },
      ),
    );
  }

  Future<bool> openSettings() => _permissions.openSettings();

  void dismissPermission() => _set(_state.copyWith(phase: VoicePhase.idle));

  Future<void> _startRecording() async {
    try {
      await _recorder.start();
    } on Object catch (e) {
      _set(_state.copyWith(phase: VoicePhase.idle, error: () => e));
      return;
    }
    if (_disposed) {
      unawaited(_recorder.cancel());
      return;
    }
    if (!_held) {
      // Thả tay trước khi micro kịp mở.
      await _recorder.cancel();
      _set(_state.copyWith(notice: VoiceNotice.tooShort));
      return;
    }
    _pressedAt = _now();
    unawaited(_haptic(VoiceHaptic.start));
    _set(
      _state.copyWith(
        phase: VoicePhase.listening,
        elapsed: Duration.zero,
        level: 0,
        notice: VoiceNotice.none,
        error: () => null,
      ),
    );
    _levels = _recorder.levels(const Duration(milliseconds: 100)).listen((v) {
      if (_state.phase == VoicePhase.listening) {
        _set(_state.copyWith(level: v));
      }
    }, onError: (Object _) {});
    _ticker = Timer.periodic(const Duration(milliseconds: 250), (_) {
      if (_state.phase != VoicePhase.listening) return;
      final e = _now().difference(_pressedAt);
      _set(_state.copyWith(elapsed: e));
      if (e >= maxHold) unawaited(pressEnd());
    });
  }

  void _stopMeters() {
    _ticker?.cancel();
    _ticker = null;
    unawaited(_levels?.cancel());
    _levels = null;
  }

  /// Ngón tay rời nút: đủ lâu thì gửi, quá ngắn thì nhắc giữ lâu hơn.
  Future<void> pressEnd() async {
    _held = false;
    if (_state.phase != VoicePhase.listening) return;
    _stopMeters();
    final held = _now().difference(_pressedAt);
    if (held < minHold) {
      await _recorder.cancel();
      _set(
        _state.copyWith(
          phase: VoicePhase.idle,
          level: 0,
          notice: VoiceNotice.tooShort,
        ),
      );
      return;
    }
    unawaited(_haptic(VoiceHaptic.stop));
    _set(_state.copyWith(phase: VoicePhase.transcribing, level: 0));
    final started = _now();
    String question;
    try {
      final wav = await _recorder.stop();
      if (wav == null || wav.isEmpty) throw StateError('empty recording');
      _token = CancelToken();
      question = (await _backend.transcribe(wav, cancelToken: _token)).trim();
    } on Object catch (e) {
      if (_disposed || _isCancel(e)) return;
      _set(_state.copyWith(phase: VoicePhase.idle, error: () => e));
      return;
    }
    if (_disposed) return;
    if (question.isEmpty) {
      _set(
        _state.copyWith(phase: VoicePhase.idle, notice: VoiceNotice.notHeard),
      );
      return;
    }
    await _ask(
      question,
      listenMs: held.inMilliseconds,
      transcribeMs: _now().difference(started).inMilliseconds,
    );
  }

  /// Kéo tay ra khỏi nút: huỷ, không gửi gì.
  Future<void> pressCancel() async {
    _held = false;
    if (_state.phase != VoicePhase.listening) return;
    _stopMeters();
    await _recorder.cancel();
    _set(_state.copyWith(phase: VoicePhase.idle, level: 0));
  }

  // ---- Hỏi và trả lời ----

  Future<void> _ask(
    String question, {
    required int listenMs,
    required int transcribeMs,
  }) async {
    final turns = [
      ..._state.turns,
      VoiceTurn(
        question: question,
        listenMs: listenMs,
        transcribeMs: transcribeMs,
      ),
    ];
    final index = turns.length - 1;
    _set(
      _state.copyWith(
        phase: VoicePhase.thinking,
        turns: turns,
        notice: VoiceNotice.none,
      ),
    );
    final sent = _now();
    try {
      _conversationId ??= await _backend.createConversation(_conversationTitle);
    } on Object catch (e) {
      _finishTurn(index, VoiceTurnStatus.failed, error: e);
      return;
    }
    if (_disposed) return;
    _splitter = SentenceSplitter();
    final token = _token = CancelToken();
    _answer = _backend
        .ask(
          conversationId: _conversationId!,
          question: question,
          mode: _state.mode,
          cancelToken: token,
        )
        .listen(
          (chunk) => _onChunk(index, chunk, sent),
          onError: (Object e) {
            final stopped = _isCancel(e);
            _finishTurn(
              index,
              stopped ? VoiceTurnStatus.stopped : VoiceTurnStatus.failed,
              error: stopped ? null : e,
            );
          },
          onDone: () {
            if (_turn(index)?.status == VoiceTurnStatus.streaming) {
              _finishTurn(
                index,
                VoiceTurnStatus.failed,
                error: const AppException(status: 503, code: 'ai.unavailable'),
              );
            }
          },
          cancelOnError: true,
        );
  }

  VoiceTurn? _turn(int i) => i < _state.turns.length ? _state.turns[i] : null;

  void _updateTurn(int i, VoiceTurn Function(VoiceTurn t) change) {
    final t = _turn(i);
    if (t == null) return;
    final turns = [..._state.turns];
    turns[i] = change(t);
    _set(_state.copyWith(turns: turns));
  }

  void _onChunk(int index, AiChunk chunk, DateTime sent) {
    switch (chunk) {
      case AiTextChunk(:final text):
        final first = _turn(index)?.answer.isEmpty ?? false;
        _updateTurn(
          index,
          (t) => t.copyWith(
            answer: t.answer + text,
            firstTokenMs: first ? _now().difference(sent).inMilliseconds : null,
          ),
        );
        if (_state.phase == VoicePhase.thinking) {
          _set(_state.copyWith(phase: VoicePhase.answering));
        }
        _enqueue(index, _splitter.add(text));
      case AiDoneChunk():
        _enqueue(index, [_splitter.flush()]);
        _finishTurn(index, VoiceTurnStatus.done);
        unawaited(_haptic(VoiceHaptic.answered));
      case AiModeratedChunk(:final replacement):
        _stopSpeech();
        _updateTurn(index, (t) => t.copyWith(answer: replacement));
        _finishTurn(index, VoiceTurnStatus.moderated);
      case AiErrorChunk(:final code):
        _finishTurn(
          index,
          VoiceTurnStatus.failed,
          error: AppException(status: 503, code: code),
        );
      case AiMetaChunk() || AiCitationChunk():
        break;
    }
  }

  void _finishTurn(int index, VoiceTurnStatus status, {Object? error}) {
    _updateTurn(index, (t) => t.copyWith(status: status, error: error));
    _answer = null;
    _token = null;
    if (_state.phase == VoicePhase.thinking ||
        _state.phase == VoicePhase.answering) {
      _set(_state.copyWith(phase: VoicePhase.idle));
    }
  }

  /// Dừng câu trả lời đang chạy và giọng đọc (nút Dừng, hoặc nói chen).
  Future<void> _interrupt() async {
    _stopSpeech();
    final token = _token;
    if (token != null && !token.isCancelled) token.cancel('interrupt');
    final sub = _answer;
    _answer = null;
    if (sub != null) {
      await sub.cancel();
      for (var i = 0; i < _state.turns.length; i++) {
        if (_state.turns[i].status == VoiceTurnStatus.streaming) {
          _finishTurn(i, VoiceTurnStatus.stopped);
        }
      }
    }
  }

  Future<void> stop() async {
    await _interrupt();
    _set(_state.copyWith(phase: VoicePhase.idle));
  }

  void setMode(AiMode mode) {
    if (_state.busy) return;
    _set(_state.copyWith(mode: mode));
  }

  // ---- Đọc to ----

  void toggleMute() {
    final muted = !_state.muted;
    if (muted) _stopSpeech();
    _set(_state.copyWith(muted: muted));
  }

  /// Đọc lại toàn bộ câu trả lời của một lượt.
  void replay(int index) {
    final t = _turn(index);
    if (t == null || t.answer.isEmpty) return;
    _stopSpeech();
    if (_state.muted) _set(_state.copyWith(muted: false));
    _enqueue(index, [t.answer]);
  }

  void stopSpeaking() => _stopSpeech();

  void _enqueue(int index, List<String> pieces) {
    if (_state.muted || _state.voiceMissing) return;
    for (final p in pieces) {
      final spoken = spokenText(p, _lexicon);
      if (spoken.isNotEmpty) _queue.add(spoken);
    }
    if (_queue.isEmpty) return;
    if (_state.speakingIndex != index) {
      _set(_state.copyWith(speakingIndex: () => index));
    }
    unawaited(_pump());
  }

  Future<void> _pump() async {
    if (_pumping) return;
    _pumping = true;
    final epoch = _speechEpoch;
    try {
      _voiceReady ??= await _speaker.prepare();
      if (_voiceReady != true) {
        _queue.clear();
        _set(_state.copyWith(voiceMissing: true, speakingIndex: () => null));
        return;
      }
      _set(_state.copyWith(speaking: true));
      while (_queue.isNotEmpty && epoch == _speechEpoch && !_disposed) {
        await _speaker.speak(_queue.removeAt(0));
      }
    } on Object {
      _queue.clear();
    } finally {
      _pumping = false;
      if (epoch == _speechEpoch) {
        _set(_state.copyWith(speaking: false, speakingIndex: () => null));
      }
    }
    // Có câu mới vào hàng sau khi vòng cũ bị dừng.
    if (_queue.isNotEmpty && !_disposed) unawaited(_pump());
  }

  void _stopSpeech() {
    _speechEpoch++;
    _queue.clear();
    if (_state.speaking || _pumping) unawaited(_speaker.stop());
    _set(_state.copyWith(speaking: false, speakingIndex: () => null));
  }

  void dismissNotice() =>
      _set(_state.copyWith(notice: VoiceNotice.none, error: () => null));

  static bool _isCancel(Object e) =>
      e is DioException && CancelToken.isCancel(e);

  @override
  void dispose() {
    _disposed = true;
    _stopMeters();
    _token?.cancel('dispose');
    unawaited(_answer?.cancel());
    _queue.clear();
    _speechEpoch++;
    unawaited(_speaker.stop());
    if (_state.phase == VoicePhase.listening) unawaited(_recorder.cancel());
    super.dispose();
  }
}
