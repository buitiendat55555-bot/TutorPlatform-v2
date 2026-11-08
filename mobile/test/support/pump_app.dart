import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/app/app.dart';
import 'package:tutorplatform/app/router.dart';

import 'test_backend.dart';

/// Dựng cả ứng dụng (router + theme + l10n) với backend giả, khung điện thoại
/// 390x844. Trả về container để test đọc/ghi provider.
Future<ProviderContainer> pumpApp(
  WidgetTester tester, {
  required TestBackend backend,
  String? location,
  List<Override> extra = const [],
  Brightness brightness = Brightness.light,
  Size size = const Size(390, 844),
  bool disableAnimations = true,
}) async {
  await initializeDateFormatting('vi');
  tester.view
    ..physicalSize = size * 3
    ..devicePixelRatio = 3;
  addTearDown(tester.view.reset);
  tester.platformDispatcher.platformBrightnessTestValue = brightness;
  addTearDown(tester.platformDispatcher.clearPlatformBrightnessTestValue);

  // Khung xương nhấp nháy vô hạn sẽ làm pumpAndSettle không bao giờ xong.
  tester.platformDispatcher.accessibilityFeaturesTestValue =
      FakeAccessibilityFeatures(disableAnimations: disableAnimations);
  addTearDown(tester.platformDispatcher.clearAccessibilityFeaturesTestValue);

  final container = ProviderContainer(
    retry: (_, _) => null,
    overrides: [...backend.overrides, ...extra],
  );
  addTearDown(container.dispose);

  await tester.pumpWidget(
    UncontrolledProviderScope(
      container: container,
      child: const TutorPlatformApp(),
    ),
  );
  await tester.pumpAndSettle();
  if (location != null) {
    container.read(routerProvider).go(location);
    await tester.pumpAndSettle();
  }
  return container;
}

/// Đường dẫn hiện tại của router.
String currentLocation(ProviderContainer container) {
  final config = container
      .read(routerProvider)
      .routerDelegate
      .currentConfiguration;
  return config.uri.toString();
}
