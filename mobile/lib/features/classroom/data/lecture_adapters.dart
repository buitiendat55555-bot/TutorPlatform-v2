import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:record/record.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';

/// Micro qua gói `record` ở chế độ stream PCM 16-bit 16 kHz mono. Thu song
/// song với cuộc gọi WebRTC phụ thuộc từng máy Android (kế hoạch Đợt 2, T0):
/// máy không cho ⇒ [start] ném hoặc luồng im lặng.
class RecordPcmStreamSource implements PcmStreamSource {
  AudioRecorder? _recorder;

  @override
  Future<Stream<Uint8List>> start() async {
    final recorder = _recorder = AudioRecorder();
    if (!await recorder.hasPermission()) {
      throw StateError('microphone permission denied');
    }
    return await recorder.startStream(
      const RecordConfig(
        encoder: AudioEncoder.pcm16bits,
        sampleRate: lectureSampleRate,
        numChannels: 1,
        // Giữ xử lý giọng nói của hệ thống cho rõ tiếng trong lớp.
        echoCancel: true,
        noiseSuppress: true,
      ),
    );
  }

  @override
  Future<void> stop() async {
    final recorder = _recorder;
    _recorder = null;
    if (recorder == null) return;
    try {
      await recorder.stop();
    } finally {
      await recorder.dispose();
    }
  }
}

/// Tải khúc qua REST (multipart `file`). 429/503/mất mạng ⇒ thử lại được.
class DioLectureUploader implements LectureUploader {
  new(this._dio);

  final Dio _dio;

  @override
  Future<void> upload(String sessionId, Uint8List wav) async {
    try {
      await _dio.post<Object?>(
        '/api/classroom/sessions/$sessionId/lecture/chunks',
        data: FormData.fromMap({
          'file': MultipartFile.fromBytes(wav, filename: 'khuc.wav'),
        }),
      );
    } on DioException catch (e) {
      final status = e.response?.statusCode;
      final code = AppException.from(e).code;
      final retryable =
          status == null || status == 429 || status == 503 || status >= 500;
      throw LectureUploadError(code, retryable: retryable);
    }
  }
}
