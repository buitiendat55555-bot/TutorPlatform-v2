import 'dart:async';
import 'dart:typed_data';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';

import '../../support/classroom_harness.dart';

Uint8List _pcm(Duration d) =>
    Uint8List(d.inMilliseconds * lectureBytesPerSecond ~/ 1000);

int _u32(Uint8List b, int o) =>
    ByteData.sublistView(b).getUint32(o, Endian.little);
int _u16(Uint8List b, int o) =>
    ByteData.sublistView(b).getUint16(o, Endian.little);

void main() {
  test('wavFromPcm16: tiêu đề WAV PCM 16 kHz mono 16-bit đúng chuẩn', () {
    final wav = wavFromPcm16(Uint8List(3200));
    expect(String.fromCharCodes(wav.sublist(0, 4)), 'RIFF');
    expect(String.fromCharCodes(wav.sublist(8, 16)), 'WAVEfmt ');
    expect(_u16(wav, 20), 1);
    expect(_u16(wav, 22), 1);
    expect(_u32(wav, 24), 16000);
    expect(_u32(wav, 28), 32000);
    expect(_u16(wav, 34), 16);
    expect(String.fromCharCodes(wav.sublist(36, 40)), 'data');
    expect(_u32(wav, 40), 3200);
    expect(_u32(wav, 4), 36 + 3200);
    expect(wav.length, 44 + 3200);
  });

  LectureRecorderController make(
    FakePcmSource mic,
    FakeLectureUploader up, {
    int maxQueued = 8,
  }) => LectureRecorderController(
    source: mic,
    uploader: up,
    sessionId: 's-1',
    chunkDuration: const Duration(seconds: 2),
    retryDelays: const [Duration(seconds: 1), Duration(seconds: 2)],
    maxQueued: maxQueued,
  );

  test(
    'cắt khúc theo thời lượng, tải đúng thứ tự, dừng thì gửi nốt ≥ 1 giây',
    () {
      fakeAsync((async) {
        final mic = FakePcmSource();
        final up = FakeLectureUploader();
        final c = make(mic, up);
        unawaited(c.start());
        async.flushMicrotasks();
        expect(c.recording, isTrue);

        mic.push(_pcm(const Duration(milliseconds: 1500)));
        async.flushMicrotasks();
        expect(up.uploads, isEmpty);
        mic.push(_pcm(const Duration(milliseconds: 700)));
        async.flushMicrotasks();
        expect(up.uploads, hasLength(1));
        expect(_u32(up.uploads.single, 40), 2200 * 32);

        mic.push(_pcm(const Duration(milliseconds: 1200)));
        async.flushMicrotasks();
        unawaited(c.stop());
        async.flushMicrotasks();
        expect(up.uploads, hasLength(2));
        expect(_u32(up.uploads.last, 40), 1200 * 32);
        expect(c.recording, isFalse);
        expect(mic.stops, 1);
        expect(c.sentChunks, 2);
        c.dispose();
      });
    },
  );

  test('dừng khi phần dư < 1 giây ⇒ bỏ, không gửi tiếng lạch cạch', () {
    fakeAsync((async) {
      final mic = FakePcmSource();
      final up = FakeLectureUploader();
      final c = make(mic, up);
      unawaited(c.start());
      async.flushMicrotasks();
      mic.push(_pcm(const Duration(milliseconds: 400)));
      async.flushMicrotasks();
      unawaited(c.stop());
      async.flushMicrotasks();
      expect(up.attempts, 0);
      c.dispose();
    });
  });

  test('lỗi tạm thời (mạng, 429) ⇒ thử lại với độ trễ rồi thành công', () {
    fakeAsync((async) {
      final mic = FakePcmSource();
      final up = FakeLectureUploader()
        ..errors.addAll([
          const LectureUploadError(null, retryable: true),
          const LectureUploadError('classroom.rate_limited', retryable: true),
        ]);
      final c = make(mic, up);
      unawaited(c.start());
      async.flushMicrotasks();
      mic.push(_pcm(const Duration(seconds: 2)));
      async.flushMicrotasks();
      expect(c.retrying, isTrue);
      async
        ..elapse(const Duration(seconds: 1))
        ..elapse(const Duration(seconds: 2));
      expect(up.uploads, hasLength(1));
      expect(up.attempts, 3);
      expect(c.retrying, isFalse);
      c.dispose();
    });
  });

  test('lỗi dứt điểm (gia sư tắt ghi ở máy khác) ⇒ dừng ghi, giữ mã lỗi', () {
    fakeAsync((async) {
      final mic = FakePcmSource();
      final up = FakeLectureUploader()
        ..errors.add(
          const LectureUploadError(
            'classroom.lecture_not_recording',
            retryable: false,
          ),
        );
      final c = make(mic, up);
      unawaited(c.start());
      async.flushMicrotasks();
      mic.push(_pcm(const Duration(seconds: 2)));
      async.flushMicrotasks();
      expect(c.recording, isFalse);
      expect(c.errorCode, 'classroom.lecture_not_recording');
      expect(mic.open, isFalse);
      c.dispose();
    });
  });

  test('mất mạng lâu ⇒ hàng chờ có trần, bỏ khúc cũ nhất', () {
    fakeAsync((async) {
      final mic = FakePcmSource();
      final up = FakeLectureUploader()
        ..errors.addAll(
          List.filled(50, const LectureUploadError(null, retryable: true)),
        );
      final c = make(mic, up, maxQueued: 2);
      unawaited(c.start());
      async.flushMicrotasks();
      for (var i = 0; i < 4; i++) {
        mic.push(_pcm(const Duration(seconds: 2)));
        async.flushMicrotasks();
      }
      expect(c.droppedChunks, greaterThanOrEqualTo(1));
      c.dispose();
    });
  });

  test('không mở được micro ⇒ failedToStart, không ghi', () async {
    final mic = FakePcmSource()..failStart = true;
    final c = make(mic, FakeLectureUploader());
    expect(await c.start(), isFalse);
    expect(c.failedToStart, isTrue);
    expect(c.recording, isFalse);
    c.dispose();
  });
}
