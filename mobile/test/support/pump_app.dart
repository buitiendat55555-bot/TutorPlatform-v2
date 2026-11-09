import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:intl/date_symbol_data_local.dart';
import 'package:tutorplatform/app/app.dart';
import 'package:tutorplatform/app/router.dart';

import 'test_backend.dart';

final List<ProviderContainer> _containers = [];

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

  /// false: chỉ bơm vài khung (màn có đồng hồ đếm ngược/Timer lặp làm
  /// pumpAndSettle không bao giờ xong).
  bool settle = true,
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
  _containers.add(container);
  addTearDown(() {
    if (_containers.remove(container)) container.dispose();
  });

  await tester.pumpWidget(
    UncontrolledProviderScope(
      container: container,
      child: const TutorPlatformApp(),
    ),
  );
  await tester.pumpAndSettle();
  if (location != null) {
    container.read(routerProvider).go(location);
    if (settle) {
      await tester.pumpAndSettle();
    } else {
      await pumpFrames(tester);
    }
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

/// Vài khung liên tiếp để Future giả hoàn tất và UI dựng xong mà không đợi
/// Timer lặp.
Future<void> pumpFrames(WidgetTester tester, [int frames = 6]) async {
  for (var i = 0; i < frames; i++) {
    await tester.pump(const Duration(milliseconds: 100));
  }
}

/// `testWidgets` cho màn có Timer (đếm ngược, poll): sau thân test, gỡ cây
/// widget để provider tự huỷ Timer trước khi flutter_test kiểm Timer còn treo.
void testApp(
  String description,
  Future<void> Function(WidgetTester tester) body,
) {
  testWidgets(description, (tester) async {
    await body(tester);
    await tester.pumpWidget(const SizedBox.shrink());
    for (final c in List.of(_containers)) {
      _containers.remove(c);
      c.dispose();
    }
    await pumpFrames(tester, 2);
  });
}
