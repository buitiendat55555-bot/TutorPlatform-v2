import 'dart:async';
import 'dart:io';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:tutorplatform/features/ai/data/homework_api.dart';

import 'fake_ai.dart';
import 'fake_http.dart';
import 'test_backend.dart';

// Fixture "Chụp bài tập" (Đợt 4) dùng chung cho test widget và ảnh chụp.

const homeworkProblem =
    'Bài 3. Giải phương trình:\n\$\$2x^2 - 7x + 3 = 0\$\$\n'
    r'b) Tính tổng hai nghiệm $$x_1 + x_2$$';

Map<String, Object?> homeworkHintsJson({
  String problem = homeworkProblem,
  bool answerChecked = true,
}) => {
  'problem': problem,
  'requirements': [
    r'Giải phương trình $2x^2 - 7x + 3 = 0$',
    r'Tính tổng hai nghiệm $x_1 + x_2$',
  ],
  'steps': [
    {
      'title': 'Xác định hệ số',
      'hint':
          r'Phương trình có dạng $ax^2 + bx + c = 0$. Bạn thử chỉ ra '
          r'$a$, $b$, $c$ nhé?',
    },
    {
      'title': 'Tính biệt thức',
      'hint':
          r'Dùng $\Delta = b^2 - 4ac$. Với $a = 2$, $b = -7$, $c = 3$ '
          r'thì $\Delta$ bằng bao nhiêu?',
    },
    {
      'title': 'Tìm hai nghiệm',
      'hint': r'Áp dụng $x = \frac{-b \pm \sqrt{\Delta}}{2a}$ cho từng dấu.',
    },
    {
      'title': 'Tính tổng hai nghiệm',
      'hint': r'Cộng hai nghiệm vừa tìm, hoặc dùng $x_1 + x_2 = -\frac{b}{a}$.',
    },
  ],
  'answer':
      r'$x_1 = 3$, $x_2 = \frac{1}{2}$; tổng $x_1 + x_2 = \frac{7}{2}$. '
      r'Thử lại: $2 \cdot 9 - 21 + 3 = 0$.',
  'durationMs': 31484,
  'answerChecked': answerChecked,
};

/// Ảnh đề mẫu thật (`ai/samples/homework`), dùng cho ảnh chụp màn hình.
Uint8List homeworkSampleImage() =>
    File('../ai/samples/homework/phuong-trinh-bac-hai.jpg').readAsBytesSync();

/// Ảnh giả chỉ có byte đầu JPEG (test không cần giải mã).
final Uint8List fakeJpeg = Uint8List.fromList([0xFF, 0xD8, 0xFF, 0xE0, 0, 1]);

class FakeHomeworkPicker implements HomeworkImagePicker {
  new([this.bytes]);

  Uint8List? bytes;
  final sources = <HomeworkImageSource>[];

  @override
  Future<Uint8List?> pick(HomeworkImageSource source) async {
    sources.add(source);
    return bytes;
  }
}

/// Id tiến trình cố định của test (Đợt 10).
const homeworkProgressId = '00000000-0000-4000-8000-000000000001';

Map<String, Object?> homeworkProgressJson(
  String stage, {
  bool fastMode = true,
  int stageElapsedMs = 4000,
}) => {
  'stage': stage,
  'elapsedMs': 9000,
  'stageElapsedMs': stageElapsedMs,
  'fastMode': fastMode,
};

/// Backend học viên có sẵn hai endpoint chụp bài tập.
TestBackend homeworkBackend({
  FutureOr<ResponseBody> Function()? read,
  FutureOr<ResponseBody> Function()? hints,
  FutureOr<ResponseBody> Function()? progress,
}) => aiBackend()
  ..on(
    'GET /api/ai/homework/hints/progress/$homeworkProgressId',
    (_) => progress?.call() ?? problemBody(404),
  )
  ..on(
    'POST /api/ai/homework/read',
    (_) =>
        read?.call() ??
        jsonBody({'problem': homeworkProblem, 'durationMs': 18412}),
  )
  ..on(
    'POST /api/ai/homework/hints',
    (_) => hints?.call() ?? jsonBody(homeworkHintsJson()),
  );

List<Override> homeworkOverrides(
  FakeHomeworkPicker picker, {
  void Function()? onHaptic,
}) => [
  homeworkProgressIdProvider.overrideWithValue(() => homeworkProgressId),
  homeworkImagePickerProvider.overrideWithValue(picker),
  homeworkHapticProvider.overrideWithValue((_) async => onHaptic?.call()),
];
