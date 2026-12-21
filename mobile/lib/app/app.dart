import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/app/realtime_gate.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/theme_mode_controller.dart';
import 'package:tutorplatform/features/home_widget/presentation/home_widget_sync.dart';
import 'package:tutorplatform/features/onboarding/presentation/onboarding_gate.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

class TutorPlatformApp extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return MaterialApp.router(
      onGenerateTitle: (context) => AppStrings.of(context).appName,
      debugShowCheckedModeBanner: false,
      scaffoldMessengerKey: ref.watch(rootMessengerKeyProvider),
      builder: (context, child) => RealtimeGate(
        child: HomeWidgetSync(
          child: OnboardingGate(child: child ?? const SizedBox.shrink()),
        ),
      ),
      theme: buildLightTheme(),
      darkTheme: buildDarkTheme(),
      // Mặc định theo hệ thống; người dùng chọn sáng/tối ở trang Tài khoản.
      themeMode: ref.watch(themeModeProvider),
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
