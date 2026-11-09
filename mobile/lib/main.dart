import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/app/app.dart';
import 'package:tutorplatform/core/config/env.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  // Dừng sớm nếu cấu hình sai (vd. release không dùng https).
  validateApiBaseUrl(apiBaseUrl, release: kReleaseMode);
  await initializeDateFormatting('vi');
  // Riverpod 3 tự thử lại provider lỗi; ta muốn hiện lỗi ngay + nút Thử lại.
  runApp(ProviderScope(retry: (_, _) => null, child: const TutorPlatformApp()));
}
