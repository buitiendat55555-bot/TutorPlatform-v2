// Provider thủ công; kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';
import 'dart:io';
import 'dart:typed_data';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:record/record.dart';

/// Ghi âm một câu hỏi: WAV PCM 16-bit, 16 kHz, mono (đúng định dạng backend
/// nhận, `docs/ai-contract.md` mục 9). Test thay bằng bản giả.
abstract class VoiceRecorder {
  /// Bắt đầu ghi ra tệp tạm. Ném nếu không mở được micro.
  Future<void> start();

  /// Mức âm lượng 0..1 theo chu kỳ [interval] trong lúc ghi.
  Stream<double> levels(Duration interval);

  /// Dừng và trả nội dung WAV; xoá tệp tạm. `null` nếu không có dữ liệu.
  Future<Uint8List?> stop();

  /// Bỏ bản ghi, xoá tệp tạm.
  Future<void> cancel();

  Future<void> dispose();
}

/// Cài đặt bằng gói `record`.
class RecordVoiceRecorder implements VoiceRecorder {
  new() : _recorder = AudioRecorder();

  final AudioRecorder _recorder;
  String? _path;

  @override
  Future<void> start() async {
    final path =
        '${Directory.systemTemp.path}/cau-hoi-'
        '${DateTime.now().microsecondsSinceEpoch}.wav';
    _path = path;
    await _recorder.start(
      const RecordConfig(
        encoder: AudioEncoder.wav,
        sampleRate: 16000,
        numChannels: 1,
      ),
      path: path,
    );
  }

  @override
  Stream<double> levels(Duration interval) =>
      _recorder.onAmplitudeChanged(interval).map((a) {
        // dBFS: -45 (yên lặng) .. 0 (to nhất) ⇒ 0..1.
        final db = a.current.isFinite ? a.current : -45.0;
        return ((db + 45) / 45).clamp(0.0, 1.0);
      });

  @override
  Future<Uint8List?> stop() async {
    final stopped = await _recorder.stop();
    final path = stopped ?? _path;
    _path = null;
    if (path == null) return null;
    final file = File(path);
    try {
      if (!file.existsSync()) return null;
      return await file.readAsBytes();
    } finally {
      await _delete(file);
    }
  }

  @override
  Future<void> cancel() async {
    final path = _path;
    _path = null;
    try {
      await _recorder.cancel();
    } finally {
      if (path != null) await _delete(File(path));
    }
  }

  static Future<void> _delete(File file) async {
    try {
      if (file.existsSync()) await file.delete();
    } on FileSystemException {
      // Tệp tạm, hệ điều hành sẽ dọn.
    }
  }

  @override
  Future<void> dispose() => _recorder.dispose();
}

final voiceRecorderProvider = Provider.autoDispose<VoiceRecorder>((ref) {
  final recorder = RecordVoiceRecorder();
  ref.onDispose(() => unawaited(recorder.dispose()));
  return recorder;
});
