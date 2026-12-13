// Đợt 14: test cho bộ tải khúc lời giảng (phân loại lỗi thử lại được) và
// "micro giả" phát lại WAV mẫu (demo lời giảng trên máy ảo).
import 'dart:async';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/data/lecture_adapters.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';

import '../../support/fake_http.dart';

void main() {
  group('DioLectureUploader', () {
    late FakeAdapter adapter;
    late DioLectureUploader uploader;
    var reply = (RequestOptions _) => jsonBody(null, status: 202);

    setUp(() {
      adapter = FakeAdapter((o) => reply(o));
      uploader = DioLectureUploader(
        Dio(BaseOptions(baseUrl: 'http://api.test'))
          ..httpClientAdapter = adapter,
      );
    });

    Future<LectureUploadError> failWith(ResponseBody Function() body) async {
      reply = (_) => body();
      try {
        await uploader.upload('s-1', Uint8List(8));
      } on LectureUploadError catch (e) {
        return e;
      }
      fail('phải ném LectureUploadError');
    }

    test('gửi multipart "file" tới đúng endpoint của buổi học', () async {
      reply = (_) => jsonBody(null, status: 202);
      await uploader.upload('buoi-42', wavFromPcm16(Uint8List(32)));

      final req = adapter.requests.single;
      expect(req.method, 'POST');
      expect(req.path, '/api/classroom/sessions/buoi-42/lecture/chunks');
      final form = req.data as FormData;
      expect(form.files.single.key, 'file');
      expect(form.files.single.value.filename, 'khuc.wav');
    });

    test('429 và 5xx ⇒ thử lại được, giữ mã lỗi của server', () async {
      final limited = await failWith(
        () => problemBody(429, code: 'ai.rate_limited'),
      );
      expect(limited.retryable, isTrue);
      expect(limited.code, 'ai.rate_limited');

      expect((await failWith(() => problemBody(503))).retryable, isTrue);
      expect((await failWith(() => problemBody(500))).retryable, isTrue);
    });

    test(
      '4xx khác (hết phiên, không có quyền, tệp hỏng) ⇒ không thử lại',
      () async {
        for (final status in [400, 403, 404, 409, 413]) {
          final e = await failWith(
            () => problemBody(status, code: 'classroom.x'),
          );
          expect(e.retryable, isFalse, reason: 'HTTP $status');
          expect(e.code, 'classroom.x');
        }
      },
    );

    test('mất mạng (không có response) ⇒ thử lại được', () async {
      reply = (o) => throw DioException.connectionError(
        requestOptions: o,
        reason: 'offline',
      );
      try {
        await uploader.upload('s-1', Uint8List(8));
        fail('phải ném');
      } on LectureUploadError catch (e) {
        expect(e.retryable, isTrue);
      }
    });
  });

  group('WavPlaybackPcmSource', () {
    // 1 giây PCM 16 kHz mono 16-bit, mẫu thứ i có giá trị i (để kiểm vị trí).
    Uint8List pcmOneSecond() {
      final data = ByteData(lectureBytesPerSecond);
      for (var i = 0; i < lectureBytesPerSecond ~/ 2; i++) {
        data.setInt16(i * 2, i % 30000, Endian.little);
      }
      return data.buffer.asUint8List();
    }

    test('phát đúng nhịp thời gian thực, mỗi mẩu chẵn byte, hết bài thì '
        'phát lại từ đầu', () {
      fakeAsync((async) {
        final pcm = pcmOneSecond();
        final source = WavPlaybackPcmSource(
          () async => wavFromPcm16(pcm),
          piece: const Duration(milliseconds: 300),
        );
        final pieces = <Uint8List>[];
        unawaited(source.start().then((s) => s.listen(pieces.add)));
        async
          ..flushMicrotasks()
          ..elapse(const Duration(milliseconds: 299));
        expect(pieces, isEmpty, reason: 'chưa tới nhịp đầu tiên');

        // 300 ms ⇒ 9600 byte mỗi mẩu; 1 s = 32000 byte ⇒ mẩu 4 là phần còn
        // lại (3200 byte), mẩu 5 quay lại đầu bài.
        async.elapse(const Duration(milliseconds: 901));
        expect(pieces.map((p) => p.length), [9600, 9600, 9600, 3200]);
        expect(pieces.every((p) => p.length.isEven), isTrue);
        expect(pieces.expand((p) => p).toList(), pcm);

        async.elapse(const Duration(milliseconds: 300));
        expect(pieces.last, pcm.sublist(0, 9600));

        unawaited(source.stop());
        async.flushMicrotasks();
        final count = pieces.length;
        async.elapse(const Duration(seconds: 2));
        expect(pieces, hasLength(count), reason: 'dừng ⇒ không phát nữa');
      });
    });

    test('tệp mẫu rỗng ⇒ báo lỗi để app dùng micro thật', () async {
      final source = WavPlaybackPcmSource(
        () async => wavFromPcm16(Uint8List(0)),
      );
      await expectLater(source.start(), throwsFormatException);
    });

    test('dừng khi chưa bắt đầu không lỗi', () async {
      await WavPlaybackPcmSource(() async => Uint8List(0)).stop();
    });
  });
}
