// Provider thủ công; kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:dio/dio.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_tts/flutter_tts.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/ai_repository.dart';
import 'package:tutorplatform/features/ai/domain/voice_ask.dart';

/// Nối màn hỏi bằng giọng nói với REST + SSE sẵn có của trợ giảng.
class AiVoiceAskBackend implements VoiceAskBackend {
  const new(this._rest, this._chat);

  final AiRepository _rest;
  final AiChatRepository _chat;

  @override
  Future<String> transcribe(Uint8List wav, {CancelToken? cancelToken}) async =>
      (await _rest.transcribe(wav, cancelToken: cancelToken)).text;

  @override
  Future<String> createConversation(String title) async =>
      (await _rest.createConversation(title: title)).id;

  @override
  Stream<AiChunk> ask({
    required String conversationId,
    required String question,
    required AiMode mode,
    CancelToken? cancelToken,
  }) => _chat.ask(
    conversationId: conversationId,
    question: question,
    mode: mode,
    cancelToken: cancelToken,
  );
}

/// Đọc to bằng engine TTS của điện thoại (chạy trên máy, không cần mạng khi
/// đã có giọng tiếng Việt).
class FlutterTtsSpeaker implements VoiceSpeaker {
  new();

  final FlutterTts _tts = FlutterTts();

  static const String language = 'vi-VN';

  @override
  Future<bool> prepare() async {
    final available = await _tts.isLanguageAvailable(language);
    if (available != true) return false;
    await _tts.setLanguage(language);
    // Android: 0.5 là tốc độ thường; chậm nhẹ cho dễ nghe công thức.
    await _tts.setSpeechRate(0.45);
    await _tts.awaitSpeakCompletion(true);
    return true;
  }

  @override
  Future<void> speak(String text) async {
    await _tts.speak(text);
  }

  @override
  Future<void> stop() async {
    await _tts.stop();
  }
}

final voiceAskBackendProvider = Provider<VoiceAskBackend>(
  (ref) => AiVoiceAskBackend(
    ref.watch(aiRepositoryProvider),
    ref.watch(aiChatRepositoryProvider),
  ),
);

final voiceSpeakerProvider = Provider.autoDispose<VoiceSpeaker>((ref) {
  final speaker = FlutterTtsSpeaker();
  ref.onDispose(speaker.stop);
  return speaker;
});

Future<void> voiceHaptic(VoiceHaptic kind) => switch (kind) {
  VoiceHaptic.start => HapticFeedback.mediumImpact(),
  VoiceHaptic.stop => HapticFeedback.lightImpact(),
  VoiceHaptic.answered => HapticFeedback.selectionClick(),
};

final voiceHapticProvider = Provider<Future<void> Function(VoiceHaptic kind)>(
  (ref) => voiceHaptic,
);

/// Đồng hồ đo thời gian giữ nút (test thay bằng đồng hồ giả).
final voiceClockProvider = Provider<DateTime Function()>((ref) => DateTime.now);
