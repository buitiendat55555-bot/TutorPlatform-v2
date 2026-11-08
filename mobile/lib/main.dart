import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/app/app.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  await initializeDateFormatting('vi');
  // Riverpod 3 tự thử lại provider lỗi; ta muốn hiện lỗi ngay + nút Thử lại.
  runApp(ProviderScope(retry: (_, _) => null, child: const TutorPlatformApp()));
}
