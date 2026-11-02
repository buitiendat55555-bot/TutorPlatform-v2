import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/l10n/strings_vi.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

class TutorPlatformApp extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return MaterialApp.router(
      title: StringsVi.appName,
      debugShowCheckedModeBanner: false,
      theme: buildLightTheme(),
      darkTheme: buildDarkTheme(),
      // themeMode mặc định là ThemeMode.system (theo cài đặt máy); không ghi
      // tường minh vì lint avoid_redundant_argument_values.
      routerConfig: ref.watch(routerProvider),
    );
  }
}
