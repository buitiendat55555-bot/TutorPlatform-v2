import 'dart:typed_data';

import 'package:file_picker/file_picker.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Tệp tài liệu vừa chọn.
class PickedDocument {
  const new({required this.name, required this.bytes});

  final String name;
  final Uint8List bytes;
}

/// Chọn tài liệu qua trình chọn của hệ điều hành (không cần quyền đọc kho
/// tệp). Test thay bằng bản giả.
abstract class DocumentPicker {
  Future<PickedDocument?> pick();
}

class SystemDocumentPicker implements DocumentPicker {
  const new();

  /// Đuôi tệp backend nhận (`docs/ai-contract.md` mục 6).
  static const extensions = ['pdf', 'docx', 'md', 'txt'];

  @override
  Future<PickedDocument?> pick() async {
    final file = await FilePicker.pickFile(
      type: FileType.custom,
      allowedExtensions: extensions,
    );
    if (file == null) return null;
    return PickedDocument(name: file.name, bytes: await file.readAsBytes());
  }
}

final documentPickerProvider = Provider<DocumentPicker>(
  (ref) => const SystemDocumentPicker(),
);
