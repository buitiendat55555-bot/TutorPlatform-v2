import 'dart:async';
import 'dart:typed_data';

import 'package:flutter/foundation.dart';

/// Định dạng lời giảng gửi server: PCM 16-bit, 16 kHz, mono (khớp
/// `WavHeader` của backend — server không cần FFmpeg).
const int lectureSampleRate = 16000;
const int lectureBytesPerSecond = lectureSampleRate * 2;

/// Nguồn PCM thô từ micro (gói `record` ở chế độ stream); test thay bằng giả.
abstract class PcmStreamSource {
  /// Mở micro và trả luồng PCM 16-bit 16 kHz mono. Ném nếu không mở được.
  Future<Stream<Uint8List>> start();

  Future<void> stop();
}

/// Tải một khúc WAV lên `POST …/lecture/chunks`. Ném [LectureUploadError].
abstract class LectureUploader {
  Future<void> upload(String sessionId, Uint8List wav);
}

/// Lỗi tải khúc; [retryable] = mất mạng, 429, 503 (thử lại được).
class LectureUploadError implements Exception {
  const new(this.code, {required this.retryable});

  final String? code;
  final bool retryable;

  @override
  String toString() => 'LectureUploadError($code, retryable: $retryable)';
}

/// Bọc PCM 16-bit mono 16 kHz trong tiêu đề WAV 44 byte.
Uint8List wavFromPcm16(Uint8List pcm) {
  final header = ByteData(44);
  void ascii(int offset, String s) {
    for (var i = 0; i < s.length; i++) {
      header.setUint8(offset + i, s.codeUnitAt(i));
    }
  }

  ascii(0, 'RIFF');
  header.setUint32(4, 36 + pcm.length, Endian.little);
  ascii(8, 'WAVE');
  ascii(12, 'fmt ');
  header
    ..setUint32(16, 16, Endian.little)
    ..setUint16(20, 1, Endian.little) // PCM
    ..setUint16(22, 1, Endian.little) // mono
    ..setUint32(24, lectureSampleRate, Endian.little)
    ..setUint32(28, lectureBytesPerSecond, Endian.little)
    ..setUint16(32, 2, Endian.little) // block align
    ..setUint16(34, 16, Endian.little); // bits
  ascii(36, 'data');
  header.setUint32(40, pcm.length, Endian.little);
  return Uint8List(44 + pcm.length)
    ..setRange(0, 44, header.buffer.asUint8List())
    ..setRange(44, 44 + pcm.length, pcm);
}

/// Ghi lời giảng của gia sư (Đợt 2 T3): đọc PCM từ micro, cắt khúc
/// [chunkDuration], tải lần lượt (một khúc một lúc, giữ thứ tự), thử lại khi
/// lỗi tạm thời với độ trễ tăng dần; lỗi không thử lại được (gia sư tắt ghi ở
/// thiết bị khác, hết giờ) ⇒ dừng ghi. Âm thanh chỉ ở bộ nhớ, không ghi tệp.
class LectureRecorderController extends ChangeNotifier {
  new({
    required this._source,
    required this._uploader,
    required this.sessionId,
    this.chunkDuration = const Duration(seconds: 15),
    this.retryDelays = const [
      Duration(seconds: 3),
      Duration(seconds: 6),
      Duration(seconds: 12),
    ],
    this.maxQueued = 8,
  });

  final PcmStreamSource _source;
  final LectureUploader _uploader;
  final String sessionId;
  final Duration chunkDuration;
  final List<Duration> retryDelays;

  /// Khúc chờ tải tối đa (mạng mất lâu ⇒ bỏ khúc cũ nhất, không phình bộ nhớ).
  final int maxQueued;

  final BytesBuilder _buffer = BytesBuilder(copy: false);
  final List<Uint8List> _queue = [];
  StreamSubscription<Uint8List>? _sub;
  bool _recording = false;
  bool _uploading = false;
  bool _disposed = false;
  int _sent = 0;
  int _dropped = 0;
  String? _errorCode;
  bool _failedToStart = false;

  bool get recording => _recording;
  int get sentChunks => _sent;
  int get droppedChunks => _dropped;

  /// Đang có khúc chờ gửi lại vì lỗi mạng tạm thời.
  bool get retrying => _retrying;
  bool _retrying = false;

  /// Lỗi khiến phải dừng ghi (mã server), `null` nếu không có.
  String? get errorCode => _errorCode;

  /// Không mở được micro (máy không cho thu song song với cuộc gọi…).
  bool get failedToStart => _failedToStart;

  int get _chunkBytes =>
      chunkDuration.inMilliseconds * lectureBytesPerSecond ~/ 1000;

  void _notify() {
    if (!_disposed) notifyListeners();
  }

  /// Bắt đầu ghi. `false` nếu không mở được micro.
  Future<bool> start() async {
    if (_recording || _disposed) return _recording;
    _errorCode = null;
    _failedToStart = false;
    try {
      final stream = await _source.start();
      _recording = true;
      _sub = stream.listen(_onData);
      _notify();
      return true;
    } on Object {
      _failedToStart = true;
      _notify();
      return false;
    }
  }

  void _onData(Uint8List data) {
    if (!_recording) return;
    _buffer.add(data);
    if (_buffer.length >= _chunkBytes) _cut();
  }

  void _cut() {
    if (_buffer.isEmpty) return;
    final pcm = _buffer.takeBytes();
    // Lẻ 1 byte (mẫu 16-bit bị cắt đôi) ⇒ bỏ byte cuối cho WAV hợp lệ.
    final even = pcm.length.isOdd
        ? Uint8List.sublistView(pcm, 0, pcm.length - 1)
        : pcm;
    if (even.isEmpty) return;
    if (_queue.length >= maxQueued) {
      _queue.removeAt(0);
      _dropped++;
    }
    _queue.add(wavFromPcm16(even));
    unawaited(_pump());
  }

  Future<void> _pump() async {
    if (_uploading) return;
    _uploading = true;
    try {
      var attempt = 0;
      while (_queue.isNotEmpty && !_disposed) {
        try {
          await _uploader.upload(sessionId, _queue.first);
          _queue.removeAt(0);
          _sent++;
          attempt = 0;
          _retrying = false;
          _notify();
        } on LectureUploadError catch (e) {
          if (!e.retryable) {
            _queue.clear();
            _errorCode = e.code;
            await _halt();
            return;
          }
          if (attempt >= retryDelays.length) {
            // Thử đủ lần: bỏ khúc này, tiếp khúc sau.
            _queue.removeAt(0);
            _dropped++;
            attempt = 0;
            _retrying = false;
            _notify();
            continue;
          }
          _retrying = true;
          _notify();
          await Future<void>.delayed(retryDelays[attempt++]);
        }
      }
    } finally {
      _uploading = false;
    }
  }

  /// Dừng ghi: gửi nốt phần còn trong bộ đệm (nếu ≥ 1 giây).
  Future<void> stop() async {
    if (!_recording) return;
    if (_buffer.length >= lectureBytesPerSecond) {
      _cut();
    } else {
      _buffer.clear();
    }
    await _halt();
  }

  Future<void> _halt() async {
    _recording = false;
    // Không chờ huỷ đăng ký: micro được đóng ngay bên dưới.
    unawaited(_sub?.cancel());
    _sub = null;
    try {
      await _source.stop();
    } on Object {
      // Micro đã đóng.
    }
    _notify();
  }

  @override
  void dispose() {
    _disposed = true;
    _recording = false;
    unawaited(_sub?.cancel());
    unawaited(_source.stop().catchError((Object _) {}));
    super.dispose();
  }
}
