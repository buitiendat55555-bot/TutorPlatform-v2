import 'package:animations/animations.dart';
import 'package:confetti/confetti.dart';
import 'package:flutter/material.dart';
import 'package:flutter_animate/flutter_animate.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/widgets/ds/celebration.dart';
import 'package:tutorplatform/core/widgets/ds/motion.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/focus/presentation/widgets/sapling.dart';
import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';
import 'package:tutorplatform/features/gamification/data/gamification_api.dart';
import 'package:tutorplatform/features/gamification/domain/gamification_repository.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/level_chip.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Đợt 16: hiệu ứng dùng chung (flutter_animate, confetti, lottie,
/// animations) chạy khi bình thường và tắt hẳn khi hệ điều hành bật "giảm
/// chuyển động".
void main() {
  Widget host(Widget child, {bool reduce = false}) => MaterialApp(
    theme: buildLightTheme(),
    localizationsDelegates: AppStrings.localizationsDelegates,
    supportedLocales: AppStrings.supportedLocales,
    home: Builder(
      builder: (context) => MediaQuery(
        data: MediaQuery.of(context).copyWith(disableAnimations: reduce),
        child: Scaffold(body: Center(child: child)),
      ),
    ),
  );

  // flutter_animate dùng FadeTransition; Opacity cho phần còn lại.
  double opacityOf(WidgetTester tester, Finder of) {
    final fades = tester.widgetList<FadeTransition>(
      find.ancestor(of: of, matching: find.byType(FadeTransition)),
    );
    return fades.fold(1, (o, f) => o * f.opacity.value);
  }

  // Animate xếp lịch phát bằng Future.delayed(0): cho nó chạy rồi gỡ cây.
  Future<void> finish(WidgetTester tester) async {
    await tester.pump(Duration.zero);
    await tester.pumpWidget(const SizedBox());
    await tester.pump(Duration.zero);
  }

  group('StaggerIn', () {
    testWidgets('thẻ sau hiện chậm hơn thẻ trước, rồi hiện đủ', (tester) async {
      await tester.pumpWidget(
        host(
          Column(
            children: [
              const Text('a'),
              const Text('b'),
              const Text('c'),
            ].staggered(),
          ),
        ),
      );
      await tester.pump(Duration.zero); // Animate bắt đầu ở timer 0.
      await tester.pump(const Duration(milliseconds: 120));
      final a = opacityOf(tester, find.text('a'));
      final c = opacityOf(tester, find.text('c'));
      expect(a, greaterThan(c), reason: 'thẻ đầu đã hiện nhiều hơn thẻ thứ 3');
      await tester.pumpAndSettle();
      expect(opacityOf(tester, find.text('c')), 1);
    });

    testWidgets('giảm chuyển động ⇒ không bọc hiệu ứng', (tester) async {
      await tester.pumpWidget(
        host(const StaggerIn(index: 3, child: Text('x')), reduce: true),
      );
      expect(find.byType(Animate), findsNothing);
      expect(opacityOf(tester, find.text('x')), 1);
      await finish(tester);
    });

    testWidgets('play = false ⇒ hiện ngay trạng thái cuối', (tester) async {
      await tester.pumpWidget(
        host(const StaggerIn(index: 5, play: false, child: Text('y'))),
      );
      await tester.pump(Duration.zero);
      expect(opacityOf(tester, find.text('y')), 1);
      await finish(tester);
    });
  });

  group('CountUpText', () {
    String fmt(int v) => '$v XP';

    testWidgets('đếm từ 0 lên giá trị cuối; trình đọc màn hình đọc số cuối', (
      tester,
    ) async {
      final handle = tester.ensureSemantics();
      await tester.pumpWidget(host(CountUpText(value: 1200, format: fmt)));
      expect(find.text('0 XP'), findsOneWidget);
      expect(find.bySemanticsLabel('1200 XP'), findsOneWidget);
      await tester.pump(const Duration(milliseconds: 300));
      final mid = tester.widget<Text>(find.textContaining('XP')).data!;
      expect(mid, isNot('0 XP'));
      expect(mid, isNot('1200 XP'));
      await tester.pumpAndSettle();
      expect(find.text('1200 XP'), findsOneWidget);
      handle.dispose();
    });

    testWidgets('đổi giá trị ⇒ chạy từ số cũ tới số mới', (tester) async {
      await tester.pumpWidget(host(CountUpText(value: 100, format: fmt)));
      await tester.pumpAndSettle();
      await tester.pumpWidget(host(CountUpText(value: 200, format: fmt)));
      await tester.pump(const Duration(milliseconds: 1));
      final v = int.parse(
        tester.widget<Text>(find.textContaining('XP')).data!.split(' ').first,
      );
      expect(v, inInclusiveRange(100, 200));
      await tester.pumpAndSettle();
      expect(find.text('200 XP'), findsOneWidget);
    });

    testWidgets('giảm chuyển động ⇒ hiện ngay số cuối', (tester) async {
      await tester.pumpWidget(
        host(CountUpText(value: 1200, format: fmt), reduce: true),
      );
      await tester.pump();
      expect(find.text('1200 XP'), findsOneWidget);
    });
  });

  testWidgets('Skeleton có shimmer; giảm chuyển động thì đứng yên', (
    tester,
  ) async {
    await tester.pumpWidget(host(const Skeleton(width: 100)));
    expect(find.byType(Animate), findsOneWidget);
    await tester.pumpWidget(host(const Skeleton(width: 100), reduce: true));
    expect(find.byType(Animate), findsNothing);
    await finish(tester);
  });

  testWidgets(
    'ConfettiBurst bắn bằng gói confetti; giảm chuyển động thì không',
    (tester) async {
      await tester.pumpWidget(
        host(const ConfettiBurst(child: SizedBox(width: 100, height: 100))),
      );
      expect(find.byType(ConfettiWidget), findsOneWidget);
      await tester.pump(const Duration(seconds: 1));
      await tester.pumpWidget(
        host(
          const ConfettiBurst(child: SizedBox(width: 100, height: 100)),
          reduce: true,
        ),
      );
      expect(find.byType(ConfettiWidget), findsNothing);
      await tester.pumpWidget(const SizedBox());
    },
  );

  testWidgets('SuccessCheck: giảm chuyển động ⇒ icon tĩnh', (tester) async {
    await tester.pumpWidget(host(const SuccessCheck(), reduce: true));
    expect(find.byIcon(AppIcons.checkCircle), findsOneWidget);
  });

  testWidgets('cây tập trung đung đưa; giảm chuyển động thì đứng yên', (
    tester,
  ) async {
    await tester.pumpWidget(host(const GrowingSapling(progress: 0.5)));
    expect(find.byType(Animate), findsOneWidget);
    expect(find.byType(Sapling), findsOneWidget);
    await tester.pumpWidget(
      host(const GrowingSapling(progress: 0.5), reduce: true),
    );
    expect(find.byType(Animate), findsNothing);
    final sapling = tester.widget<Sapling>(find.byType(Sapling));
    expect(sapling.progress, 0.5);
    await finish(tester);
  });

  testWidgets('chuyển trang dùng SharedAxisTransition (Material motion)', (
    tester,
  ) async {
    final nav = GlobalKey<NavigatorState>();
    await tester.pumpWidget(
      MaterialApp(
        navigatorKey: nav,
        theme: buildLightTheme().copyWith(
          pageTransitionsTheme: appPageTransitions,
        ),
        home: const Text('trang 1'),
      ),
    );
    nav.currentState!.push(
      MaterialPageRoute<void>(builder: (_) => const Text('trang 2')),
    );
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 100));
    expect(find.byType(SharedAxisTransition), findsWidgets);
    await tester.pumpAndSettle();
    expect(find.text('trang 2'), findsOneWidget);
  });

  testWidgets('lên cấp ⇒ chip Thành tích bắn pháo giấy + báo "Lên cấp"', (
    tester,
  ) async {
    final repo = _Repo(level: 2);
    final container = ProviderContainer(
      overrides: [gamificationRepositoryProvider.overrideWithValue(repo)],
    );
    addTearDown(container.dispose);
    await tester.pumpWidget(
      UncontrolledProviderScope(
        container: container,
        child: host(const LevelChip()),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.byType(ConfettiBurst), findsNothing);

    repo.level = 3;
    container.invalidate(gamificationMeProvider);
    await tester.pump();
    await tester.pump();
    expect(find.byType(ConfettiBurst), findsOneWidget);
    expect(find.text('Lên cấp 3! Giỏi lắm.'), findsOneWidget);
    await tester.pump(const Duration(seconds: 5));
  });
}

class _Repo implements GamificationRepository {
  new({required this.level});

  int level;

  @override
  Future<GamificationMe> me() async => GamificationMe(
    totalXp: level * 100,
    level: level,
    xpIntoLevel: 10,
    xpForNextLevel: 100,
  );
}
