import 'dart:typed_data';

import 'package:file_picker/file_picker.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';

/// Tệp người dùng vừa chọn; bytes chỉ đọc sau khi đã qua kiểm tra.
class PickedFile {
  const new({required this.name, required this.size, required this.read});

  final String name;
  final int size;
  final Future<Uint8List> Function() read;
}

/// Chọn tệp qua trình chọn của hệ điều hành (Photo Picker / Storage Access
/// Framework trên Android; PHPicker trên iOS) nên KHÔNG cần xin quyền đọc kho
/// ảnh/tệp (đúng chuẩn Android 13+).
abstract class AttachmentPicker {
  Future<PickedFile?> pickImage();
  Future<PickedFile?> pickFile();
}

class SystemAttachmentPicker implements AttachmentPicker {
  const new();

  Future<PickedFile?> _pick(FileType type, List<String>? extensions) async {
    final file = await FilePicker.pickFile(
      type: type,
      allowedExtensions: extensions,
    );
    if (file == null) return null;
    final size = file.lengthSync() ?? await file.length() ?? 0;
    return PickedFile(name: file.name, size: size, read: file.readAsBytes);
  }

  @override
  Future<PickedFile?> pickImage() => _pick(FileType.image, null);

  @override
  Future<PickedFile?> pickFile() =>
      _pick(FileType.custom, fileExtensions.toList());
}

/// Lưu đính kèm ra thiết bị qua hộp thoại "Lưu thành" của hệ điều hành (SAF,
/// không cần quyền ghi).
abstract class AttachmentSaver {
  /// `true` nếu đã lưu, `false` nếu người dùng huỷ.
  Future<bool> save(String fileName, Uint8List bytes, String mimeType);
}

class SystemAttachmentSaver implements AttachmentSaver {
  const new();

  @override
  Future<bool> save(String fileName, Uint8List bytes, String mimeType) async {
    final uri = await FilePicker.saveFile(
      fileName: fileName,
      bytes: bytes,
      mimeType: mimeType,
    );
    return uri != null;
  }
}

final attachmentPickerProvider = Provider<AttachmentPicker>(
  (ref) => const SystemAttachmentPicker(),
);

final attachmentSaverProvider = Provider<AttachmentSaver>(
  (ref) => const SystemAttachmentSaver(),
);
