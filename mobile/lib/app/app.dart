import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/app/realtime_gate.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

class TutorPlatformApp extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return MaterialApp.router(
      onGenerateTitle: (context) => AppStrings.of(context).appName,
      debugShowCheckedModeBanner: false,
      scaffoldMessengerKey: ref.watch(rootMessengerKeyProvider),
      builder: (context, child) =>
          RealtimeGate(child: child ?? const SizedBox.shrink()),
      theme: buildLightTheme(),
      darkTheme: buildDarkTheme(),
      // themeMode mặc định là ThemeMode.system (theo cài đặt máy); không ghi
      // tường minh vì lint avoid_redundant_argument_values.
      locale: const Locale('vi'),
      supportedLocales: AppStrings.supportedLocales,
      localizationsDelegates: const [
        AppStrings.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
      ],
      routerConfig: ref.watch(routerProvider),
    );
  }
}
