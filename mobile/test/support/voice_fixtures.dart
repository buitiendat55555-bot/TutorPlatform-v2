import 'dart:async';
import 'dart:typed_data';
import 'dart:ui' show Locale;

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/data/voice_ask_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/voice_ask.dart';
import 'package:tutorplatform/features/ai/domain/voice_speech.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

import 'fake_ai.dart';
import 'fake_webrtc.dart';

// Fixture "Hỏi bằng giọng nói" (Đợt 4 B3).

/// Bảng phát âm thật trong ARB tiếng Việt.
final SpeechLexicon viLexicon = SpeechLexicon.parse(
  lookupAppStrings(const Locale('vi')).speechLexicon,
);

const voiceQuestion = 'Đạo hàm của x bình phương là gì, giải thích giúp em';

const voiceAnswer =
    r'Đạo hàm của $x^2$ là $2x$. Ta dùng quy tắc đạo hàm của $x^n$ là '
    r'$n x^{n-1}$ với $n = 2$.'
    '\n'
    r'Ví dụ tại $x = 3$ thì độ dốc bằng $6$.';

/// Backend giả: chép lời trả [transcript]; mỗi lần hỏi mở một luồng do test
/// điều khiển qua [answers].
class FakeVoiceBackend implements VoiceAskBackend {
  String transcript = voiceQuestion;
  Exception? transcribeError;
  Completer<void>? holdTranscribe;
  int conversations = 0;
  final questions = <String>[];
  final modes = <AiMode>[];
  final answers = <StreamController<AiChunk>>[];
  final tokens = <CancelToken?>[];

  /// Tự trả lời [voiceAnswer] ngay (`false`: test tự đẩy mảnh).
  bool autoAnswer = true;

  @override
  Future<String> transcribe(Uint8List wav, {CancelToken? cancelToken}) async {
    if (holdTranscribe case final h?) await h.future;
    if (transcribeError case final e?) throw e;
    return transcript;
  }

  @override
  Future<String> createConversation(String title) async {
    conversations++;
    return 'c-voice';
  }

  @override
  Stream<AiChunk> ask({
    required String conversationId,
    required String question,
    required AiMode mode,
    CancelToken? cancelToken,
  }) {
    questions.add(question);
    modes.add(mode);
    tokens.add(cancelToken);
    final c = StreamController<AiChunk>();
    answers.add(c);
    if (autoAnswer) {
      scheduleMicrotask(() async {
        c
          ..add(const AiMetaChunk(mode: AiMode.explain))
          ..add(const AiTextChunk(voiceAnswer))
          ..add(const AiDoneChunk(ttftMs: 9300));
        await c.close();
      });
    }
    return c.stream;
  }
}

/// Giọng đọc giả: ghi lại những gì được đọc.
class FakeSpeaker implements VoiceSpeaker {
  new({this.available = true});

  bool available;
  final spoken = <String>[];
  int stops = 0;

  /// Giữ câu đang đọc cho tới khi test gọi `complete` (mặc định đọc tức thì).
  Completer<void>? hold;

  @override
  Future<bool> prepare() async => available;

  @override
  Future<void> speak(String text) async {
    spoken.add(text);
    if (hold case final h?) await h.future;
  }

  @override
  Future<void> stop() async {
    stops++;
    final h = hold;
    if (h != null && !h.isCompleted) h.complete();
  }
}

/// Đồng hồ giả, test tự tiến.
class FakeClock {
  DateTime value = DateTime.utc(2026, 12, 4, 9);

  DateTime call() => value;

  void advance(Duration d) => value = value.add(d);
}

class VoiceRig {
  final recorder = FakeVoiceRecorder();
  final permissions = FakePermissionGateway(
    microphone: PermissionResult.granted,
  );
  final backend = FakeVoiceBackend();
  final speaker = FakeSpeaker();
  final clock = FakeClock();
  final haptics = <VoiceHaptic>[];

  List<Override> get overrides => [
    voiceRecorderProvider.overrideWithValue(recorder),
    permissionGatewayProvider.overrideWithValue(permissions),
    voiceAskBackendProvider.overrideWithValue(backend),
    voiceSpeakerProvider.overrideWithValue(speaker),
    voiceClockProvider.overrideWithValue(clock.call),
    voiceHapticProvider.overrideWithValue((k) async => haptics.add(k)),
  ];

  VoiceAskController controller() => VoiceAskController(
    recorder: recorder,
    permissions: permissions,
    backend: backend,
    speaker: speaker,
    lexicon: viLexicon,
    conversationTitle: 'Hỏi bằng giọng nói',
    haptic: (k) async => haptics.add(k),
    now: clock.call,
  );
}
