import 'dart:async';
import 'dart:math' as math;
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

/// Ngưỡng RMS coi là im lặng (~-50 dBFS), khớp `SpeechGuards.SilenceRms` của
/// backend. Micro máy ảo Android chưa nối micro laptop trả toàn số 0.
const double lectureSilenceRms = 0.003;

/// Căn trung bình bình phương của PCM 16-bit little-endian, thang [0, 1].
double pcm16Rms(Uint8List pcm) {
  final count = pcm.length ~/ 2;
  if (count == 0) return 0;
  final data = ByteData.sublistView(pcm);
  var sum = 0.0;
  for (var i = 0; i < count; i++) {
    final s = data.getInt16(i * 2, Endian.little) / 32768;
    sum += s * s;
  }
  return math.sqrt(sum / count);
}

/// Lấy phần PCM của tệp WAV PCM 16-bit 16 kHz mono (đi qua các chunk tới
/// `data`). Ném [FormatException] nếu khác định dạng.
Uint8List pcmFromWav(Uint8List wav) {
  String tag(int o) => String.fromCharCodes(wav.sublist(o, o + 4));
  if (wav.length < 44 || tag(0) != 'RIFF' || tag(8) != 'WAVE') {
    throw const FormatException('not a WAV file');
  }
  final data = ByteData.sublistView(wav);
  var offset = 12;
  var formatOk = false;
  while (offset + 8 <= wav.length) {
    final id = tag(offset);
    final size = data.getUint32(offset + 4, Endian.little);
    final body = offset + 8;
    if (id == 'fmt ' && body + 16 <= wav.length) {
      formatOk =
          data.getUint16(body, Endian.little) == 1 &&
          data.getUint16(body + 2, Endian.little) == 1 &&
          data.getUint32(body + 4, Endian.little) == lectureSampleRate &&
          data.getUint16(body + 14, Endian.little) == 16;
    } else if (id == 'data') {
      if (!formatOk) {
        throw const FormatException('WAV must be PCM16 16 kHz mono');
      }
      final end = math.min(body + size, wav.length) & ~1;
      return Uint8List.sublistView(wav, body, end);
    }
    offset = body + size + (size & 1);
  }
  throw const FormatException('WAV has no data chunk');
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
    this.silenceProbe = const Duration(seconds: 5),
  });

  PcmStreamSource _source;

  /// Sau chừng này âm thanh liên tục dưới [lectureSilenceRms] ⇒ báo micro im
  /// lặng (sớm hơn một khúc 15 giây).
  final Duration silenceProbe;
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

  /// Micro đang không thu được tiếng (máy ảo chưa nối micro laptop, mic bị
  /// tắt): khúc im lặng KHÔNG được gửi (Whisper gặp im lặng hay "bịa" câu).
  bool get micSilent => _micSilent;
  bool _micSilent = false;

  /// Số khúc im lặng đã bỏ, không gửi.
  int get silentChunks => _silentChunks;
  int _silentChunks = 0;

  double _probeSum = 0;
  int _probeSamples = 0;

  int get _probeTarget =>
      silenceProbe.inMilliseconds * lectureSampleRate ~/ 1000;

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
    _micSilent = false;
    _probeSum = 0;
    _probeSamples = 0;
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
    _probe(data);
    _buffer.add(data);
    if (_buffer.length >= _chunkBytes) _cut();
  }

  /// Đo mức âm theo cửa sổ [silenceProbe]: im lặng cả cửa sổ ⇒ [micSilent];
  /// có tiếng ⇒ hết báo ngay.
  void _probe(Uint8List data) {
    final count = data.length ~/ 2;
    if (count == 0) return;
    final rms = pcm16Rms(data);
    _probeSum += rms * rms * count;
    _probeSamples += count;
    if (rms >= lectureSilenceRms && _micSilent) {
      _micSilent = false;
      _probeSum = 0;
      _probeSamples = 0;
      _notify();
      return;
    }
    if (_probeSamples < _probeTarget) return;
    final silent = math.sqrt(_probeSum / _probeSamples) < lectureSilenceRms;
    _probeSum = 0;
    _probeSamples = 0;
    if (silent != _micSilent) {
      _micSilent = silent;
      _notify();
    }
  }

  void _cut() {
    if (_buffer.isEmpty) return;
    final pcm = _buffer.takeBytes();
    // Lẻ 1 byte (mẫu 16-bit bị cắt đôi) ⇒ bỏ byte cuối cho WAV hợp lệ.
    final even = pcm.length.isOdd
        ? Uint8List.sublistView(pcm, 0, pcm.length - 1)
        : pcm;
    if (even.isEmpty) return;
    if (pcm16Rms(even) < lectureSilenceRms) {
      _silentChunks++;
      _notify();
      return;
    }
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
      final idle = _idle;
      _idle = null;
      if (idle != null && !idle.isCompleted) idle.complete();
    }
  }

  /// Đổi nguồn âm thanh (vd. micro im lặng trên máy ảo ⇒ lời giảng mẫu ghi
  /// sẵn). Đang ghi thì đóng nguồn cũ và mở nguồn mới ngay; `false` nếu nguồn
  /// mới không mở được.
  Future<bool> useSource(PcmStreamSource source) async {
    if (_disposed) return false;
    final wasRecording = _recording;
    if (wasRecording) {
      _recording = false;
      unawaited(_sub?.cancel());
      _sub = null;
      try {
        await _source.stop();
      } on Object {
        // Nguồn cũ đã đóng.
      }
    }
    _source = source;
    _buffer.clear();
    _micSilent = false;
    _probeSum = 0;
    _probeSamples = 0;
    _notify();
    if (!wasRecording) return true;
    return await start();
  }

  /// Dừng ghi: gửi nốt phần còn trong bộ đệm (nếu ≥ 1 giây).
  ///
  /// Chờ các khúc còn trong hàng đợi tải xong (tối đa [drainTimeout]) rồi mới
  /// trả về: bên gọi báo phòng "tắt ghi" sau đó, nếu không server từ chối
  /// khúc cuối (`classroom.lecture_not_recording`) và mất lời giảng cuối.
  Future<void> stop({
    Duration drainTimeout = const Duration(seconds: 10),
  }) async {
    if (!_recording) return;
    if (_buffer.length >= lectureBytesPerSecond) {
      _cut();
    } else {
      _buffer.clear();
    }
    await _halt();
    if (_uploading || _queue.isNotEmpty) {
      final idle = _idle ??= Completer<void>();
      await idle.future.timeout(drainTimeout, onTimeout: () {});
    }
  }

  Completer<void>? _idle;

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
