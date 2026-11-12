// Provider thủ công; kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';

import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';

/// Thời lượng ghi tối đa (backend nhận ≤ 60 giây).
const Duration maxRecording = Duration(seconds: 60);

/// Whisper không nghe ra chữ nào.
class EmptyTranscription implements Exception {
  const new();
}

enum RecordPhase {
  /// Chưa có quyền micro, giải thích lý do trước khi xin.
  rationale,

  /// Vừa bị từ chối (hỏi lại được).
  denied,

  /// Từ chối vĩnh viễn: chỉ mở được cài đặt.
  permanentlyDenied,
  recording,
  transcribing,
  failed,
}

class RecordState {
  const new({
    required this.phase,
    this.elapsed = Duration.zero,
    this.level = 0,
    this.error,
  });

  final RecordPhase phase;
  final Duration elapsed;

  /// Mức âm lượng 0..1.
  final double level;
  final Object? error;

  RecordState copyWith({
    RecordPhase? phase,
    Duration? elapsed,
    double? level,
  }) => RecordState(
    phase: phase ?? this.phase,
    elapsed: elapsed ?? this.elapsed,
    level: level ?? this.level,
    error: error,
  );
}

/// Quy trình ghi âm một câu hỏi: kiểm tra quyền (có rationale) ⇒ ghi ⇒ gửi
/// `POST /api/ai/transcriptions`. Kết quả (văn bản) trả qua [finish]; màn
/// hình điền vào ô nhập chứ không tự gửi.
class RecordController extends Notifier<RecordState> {
  Timer? _ticker;
  StreamSubscription<double>? _levels;
  bool _closed = false;

  @override
  RecordState build() {
    ref.onDispose(() {
      _closed = true;
      _ticker?.cancel();
      unawaited(_levels?.cancel());
    });
    return const RecordState(phase: RecordPhase.rationale);
  }

  PermissionGateway get _gateway => ref.read(permissionGatewayProvider);

  /// Lần mở sheet: đã có quyền ⇒ ghi ngay; chưa hỏi ⇒ rationale.
  Future<void> begin() async {
    final status = await _gateway.status(MediaPermission.microphone);
    await _apply(status, askedBefore: false);
  }

  /// Người dùng đồng ý sau khi đọc lý do ⇒ xin quyền hệ thống.
  Future<void> allow() async {
    final result = await _gateway.request(MediaPermission.microphone);
    await _apply(result, askedBefore: true);
  }

  Future<bool> openSettings() => _gateway.openSettings();

  Future<void> _apply(PermissionResult r, {required bool askedBefore}) async {
    if (_closed) return;
    switch (r) {
      case PermissionResult.granted:
        await _start();
      case PermissionResult.denied:
        state = RecordState(
          phase: askedBefore ? RecordPhase.denied : RecordPhase.rationale,
        );
      case PermissionResult.permanentlyDenied:
        state = const RecordState(phase: RecordPhase.permanentlyDenied);
    }
  }

  Future<void> _start() async {
    final recorder = ref.read(voiceRecorderProvider);
    try {
      await recorder.start();
    } on Object catch (e) {
      if (_closed) return;
      state = RecordState(phase: RecordPhase.failed, error: e);
      return;
    }
    if (_closed) return;
    unawaited(HapticFeedback.lightImpact());
    state = const RecordState(phase: RecordPhase.recording);
    _levels = recorder.levels(const Duration(milliseconds: 120)).listen((v) {
      if (state.phase == RecordPhase.recording) {
        state = state.copyWith(level: v);
      }
    }, onError: (Object _) {});
    _ticker = Timer.periodic(const Duration(seconds: 1), (_) {
      if (state.phase != RecordPhase.recording) return;
      final next = state.elapsed + const Duration(seconds: 1);
      state = state.copyWith(elapsed: next);
      if (next >= maxRecording) unawaited(finish());
    });
  }

  /// Dừng ghi và chuyển thành chữ; trả văn bản (`null` nếu lỗi/rỗng, khi đó
  /// `state` mô tả lỗi).
  Future<String?> finish() async {
    if (state.phase != RecordPhase.recording) return null;
    _ticker?.cancel();
    unawaited(_levels?.cancel());
    state = state.copyWith(phase: RecordPhase.transcribing);
    unawaited(HapticFeedback.lightImpact());
    try {
      final wav = await ref.read(voiceRecorderProvider).stop();
      if (wav == null || wav.isEmpty) {
        throw StateError('empty recording');
      }
      final result = await ref.read(aiRepositoryProvider).transcribe(wav);
      final text = result.text.trim();
      if (text.isEmpty) throw const EmptyTranscription();
      return text;
    } on Object catch (e) {
      if (!_closed) state = RecordState(phase: RecordPhase.failed, error: e);
      return null;
    }
  }

  /// Huỷ bản ghi (nút Huỷ hoặc đóng sheet).
  Future<void> cancel() async {
    _ticker?.cancel();
    unawaited(_levels?.cancel());
    if (state.phase == RecordPhase.recording ||
        state.phase == RecordPhase.transcribing) {
      await ref.read(voiceRecorderProvider).cancel();
    }
  }
}

final recordControllerProvider =
    NotifierProvider.autoDispose<RecordController, RecordState>(
      RecordController.new,
    );
