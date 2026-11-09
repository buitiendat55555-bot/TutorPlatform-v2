import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

/// Chuỗi hiển thị phải đi qua ARB (`lib/l10n/app_vi.arb`), không hard-code
/// rải rác. Quét `lib/features`, `lib/app`, `lib/core/widgets` tìm ký tự có
/// dấu tiếng Việt trong code (bỏ qua comment và file sinh tự động).
/// Ngoại lệ có lý do: bảng mã lỗi backend → câu tiếng Việt. Đây CHÍNH LÀ danh
/// mục chuỗi tập trung (mirror `web/src/lib/i18n/vi/errors.ts`) vì lỗi được
/// dựng ở tầng không có `BuildContext` (controller, interceptor); khoá là mã
/// lỗi động nên ARB (khoá tĩnh) không phù hợp.
const _allowlist = {'lib/core/error/error_messages.dart'};

void main() {
  test('không có chuỗi tiếng Việt hard-code ngoài ARB', () {
    final accent = RegExp(
      '[àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ'
      'ÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐ]',
    );
    final offenders = <String>[];
    for (final dir in ['lib/features', 'lib/app', 'lib/core']) {
      for (final file in Directory(dir).listSync(recursive: true)) {
        if (file is! File || !file.path.endsWith('.dart')) continue;
        if (_allowlist.contains(file.path.replaceAll(r'\', '/'))) continue;
        if (file.path.endsWith('.g.dart') ||
            file.path.endsWith('.freezed.dart')) {
          continue;
        }
        final lines = file.readAsLinesSync();
        for (var i = 0; i < lines.length; i++) {
          final code = lines[i].split('//').first;
          if (accent.hasMatch(code)) {
            offenders.add('${file.path}:${i + 1}: ${lines[i].trim()}');
          }
        }
      }
    }
    expect(offenders, isEmpty, reason: offenders.join('\n'));
  });

  test('ARB có đủ khoá chuỗi nền tảng', () {
    final arb = File('lib/l10n/app_vi.arb').readAsStringSync();
    for (final key in [
      'loginTitle',
      'registerTitle',
      'forgotTitle',
      'accountLogout',
    ]) {
      expect(arb, contains('"$key"'));
    }
  });
}
