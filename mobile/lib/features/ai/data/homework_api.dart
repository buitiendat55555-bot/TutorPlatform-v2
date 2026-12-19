import 'package:dio/dio.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:image_picker/image_picker.dart';
import 'package:permission_handler/permission_handler.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/domain/homework.dart';

/// `/api/ai/homework/*`: đọc đề từ ảnh và gợi ý từng bước (Đợt 4).
class HomeworkApi implements HomeworkRepository {
  const new(this._dio);

  final Dio _dio;

  @override
  Future<HomeworkPhoto> readPhoto(Uint8List image) async {
    try {
      final r = await _dio.post<Object?>(
        '/api/ai/homework/read',
        data: FormData.fromMap({
          'image': MultipartFile.fromBytes(
            image,
            filename: 'bai-tap.jpg',
            contentType: DioMediaType('image', 'jpeg'),
          ),
        }),
        // Model thị giác nạp lần đầu ~20-30 s trên máy GPU 4 GB (đo Đợt 4).
        options: Options(receiveTimeout: const Duration(seconds: 150)),
      );
      return HomeworkPhoto.fromJson((r.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<HomeworkHints> hints(String problem, {String? progressId}) async {
    try {
      final r = await _dio.post<Object?>(
        '/api/ai/homework/hints',
        data: {'problem': problem, 'progressId': ?progressId},
        // 7B sinh JSON ~30-80 s; backend tự cắt ở 360 s.
        options: Options(receiveTimeout: const Duration(seconds: 380)),
      );
      return HomeworkHints.fromJson((r.data! as Map).cast<String, Object?>());
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<HomeworkProgress?> progress(String progressId) async {
    try {
      final r = await _dio.get<Object?>(
        '/api/ai/homework/hints/progress/$progressId',
        options: Options(receiveTimeout: const Duration(seconds: 5)),
      );
      return HomeworkProgress.fromJson(
        (r.data! as Map).cast<String, Object?>(),
      );
    } on DioException {
      // 404 (máy chủ cũ/hết hạn) hay mất mạng: không có tiến trình, vẫn chờ.
      return null;
    }
  }
}

enum HomeworkImageSource { camera, gallery }

/// Lấy ảnh đề bài; test thay bằng bản giả.
abstract class HomeworkImagePicker {
  /// `null` khi người dùng huỷ hoặc không cấp quyền camera.
  Future<Uint8List?> pick(HomeworkImageSource source);
}

class SystemHomeworkImagePicker implements HomeworkImagePicker {
  const new();

  @override
  Future<Uint8List?> pick(HomeworkImageSource source) async {
    if (source == HomeworkImageSource.camera) {
      // App đã khai quyền CAMERA (gọi video) ⇒ Android buộc cấp quyền trước
      // khi mở camera qua intent.
      final status = await Permission.camera.request();
      if (!status.isGranted) return null;
    }
    // Ảnh nhỏ lại (≤ 1600 px, JPEG 85) để gửi nhanh qua Wi-Fi và vừa model.
    final file = await ImagePicker().pickImage(
      source: source == HomeworkImageSource.camera
          ? ImageSource.camera
          : ImageSource.gallery,
      maxWidth: 1600,
      maxHeight: 1600,
      imageQuality: 85,
    );
    return file == null ? null : await file.readAsBytes();
  }
}

final homeworkRepositoryProvider = Provider<HomeworkRepository>(
  (ref) => HomeworkApi(ref.watch(apiDioProvider)),
);

final homeworkImagePickerProvider = Provider<HomeworkImagePicker>(
  (ref) => const SystemHomeworkImagePicker(),
);

Future<void> homeworkHaptic(HomeworkHaptic kind) => switch (kind) {
  HomeworkHaptic.picked => HapticFeedback.selectionClick(),
  HomeworkHaptic.reveal => HapticFeedback.lightImpact(),
  HomeworkHaptic.answer => HapticFeedback.mediumImpact(),
};

final homeworkHapticProvider =
    Provider<Future<void> Function(HomeworkHaptic kind)>(
      (ref) => homeworkHaptic,
    );

/// Sinh id tiến trình cho mỗi lần xin gợi ý; test thay bằng id cố định.
final homeworkProgressIdProvider = Provider<String Function()>(
  (ref) => newProgressId,
);
