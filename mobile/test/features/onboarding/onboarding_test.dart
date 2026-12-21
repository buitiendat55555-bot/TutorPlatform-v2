import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/features/onboarding/data/onboarding_store.dart';
import 'package:tutorplatform/features/onboarding/presentation/onboarding_screen.dart';

import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

void main() {
  testWidgets(
    'lần đầu mở app: 3 trang hướng dẫn, xong thì nhớ và không hiện lại',
    (tester) async {
      final backend = TestBackend()..onboardingStore.value = false;
      await pumpApp(tester, backend: backend);

      expect(find.byType(OnboardingScreen), findsOneWidget);
      expect(find.text('Bước 1/3'), findsOneWidget);
      expect(find.text('Tìm gia sư hợp với em'), findsOneWidget);

      await tester.tap(find.text('Tiếp'));
      await tester.pumpAndSettle();
      expect(find.text('Bước 2/3'), findsOneWidget);
      expect(find.text('Học trực tuyến như ngồi cạnh nhau'), findsOneWidget);

      await tester.tap(find.text('Tiếp'));
      await tester.pumpAndSettle();
      expect(find.text('Trợ giảng AI ngay trên máy của lớp'), findsOneWidget);

      final before = AppHaptics.debugCount;
      await tester.tap(find.text('Bắt đầu học'));
      await tester.pumpAndSettle();
      expect(find.byType(OnboardingScreen), findsNothing);
      expect(backend.onboardingStore.value, isTrue);
      expect(AppHaptics.debugCount, greaterThan(before));
    },
  );

  testWidgets('"Bỏ qua" đóng ngay và nhớ đã xem', (tester) async {
    final backend = TestBackend()..onboardingStore.value = false;
    await pumpApp(tester, backend: backend);

    await tester.tap(find.text('Bỏ qua'));
    await tester.pumpAndSettle();
    expect(find.byType(OnboardingScreen), findsNothing);
    expect(backend.onboardingStore.value, isTrue);
  });

  testWidgets('đã xem thì không hiện', (tester) async {
    await pumpApp(tester, backend: TestBackend());
    expect(find.byType(OnboardingScreen), findsNothing);
  });

  testWidgets('chữ lớn 1.3 trên máy 360dp: không tràn', (tester) async {
    final backend = TestBackend()..onboardingStore.value = false;
    await pumpApp(tester, backend: backend, size: const Size(360, 640));
    tester.platformDispatcher.textScaleFactorTestValue = 1.3;
    addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
    for (var i = 0; i < 2; i++) {
      await tester.pumpAndSettle();
      expect(tester.takeException(), isNull);
      await tester.tap(find.text('Tiếp'));
    }
    await tester.pumpAndSettle();
    expect(tester.takeException(), isNull);
  });

  test('SecureOnboardingStore: lỗi nền tảng thì coi như đã xem', () async {
    TestWidgetsFlutterBinding.ensureInitialized();
    TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
        .setMockMethodCallHandler(
          const MethodChannel('plugins.it_nomads.com/flutter_secure_storage'),
          (call) => throw PlatformException(code: 'boom'),
        );
    expect(await SecureOnboardingStore().seen(), isTrue);
  });
}
