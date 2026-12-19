import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

/// Cấu hình kịch bản demo, truyền bằng `--dart-define` (xem
/// `scripts/demo-e2e.sh`). Mật khẩu demo KHÔNG nằm trong mã nguồn: script đọc
/// từ tệp khoá cục bộ và chỉ truyền vào lúc chạy.
const String demoPassword = String.fromEnvironment('DEMO_PASSWORD');
const String demoStudent = String.fromEnvironment(
  'DEMO_STUDENT',
  defaultValue: 'minhanh.nguyen@demo.tutorplatform.local',
);
const String demoTutor = String.fromEnvironment(
  'DEMO_TUTOR',
  defaultValue: 'lan.nguyen@demo.tutorplatform.local',
);

/// Chờ AI cục bộ (Ollama trên máy dev GPU 4 GB): câu trả lời 7B có thể mất
/// tới vài phút, chế độ `--fast` thì ngắn hơn nhiều.
const Duration aiTimeout = Duration(
  seconds: int.fromEnvironment('DEMO_AI_TIMEOUT_SECONDS', defaultValue: 240),
);

/// Bộ thao tác trên app thật (máy ảo + backend demo local). Không dùng
/// `pumpAndSettle` vì app có hoạt ảnh lặp (con trỏ chạy chữ, vòng chờ) — luôn
/// chờ theo điều kiện, có hạn giờ và thông báo lỗi tiếng Việt rõ ràng.
class DemoDriver {
  new(this.t);

  final WidgetTester t;

  /// Bước hiện tại, in ra log để biết test dừng ở đâu.
  void step(String name) => debugPrint('▶ KỊCH BẢN: $name');

  Future<void> idle([int ms = 300]) async {
    await t.pump();
    await Future<void>.delayed(Duration(milliseconds: ms));
    await t.pump();
  }

  Future<Finder> waitFor(
    Finder finder, {
    Duration timeout = const Duration(seconds: 30),
    String? why,
  }) async {
    final end = DateTime.now().add(timeout);
    while (DateTime.now().isBefore(end)) {
      await idle(250);
      if (finder.evaluate().isNotEmpty) return finder;
    }
    final what = why ?? finder.describeMatch(Plurality.one);
    dumpScreen();
    throw TestFailure('Hết ${timeout.inSeconds}s mà chưa thấy $what');
  }

  /// Chờ một trong các [finders]; trả về chỉ số cái xuất hiện trước.
  Future<int> waitForAny(
    List<Finder> finders, {
    Duration timeout = const Duration(seconds: 30),
    String? why,
  }) async {
    final end = DateTime.now().add(timeout);
    while (DateTime.now().isBefore(end)) {
      await idle(250);
      for (var i = 0; i < finders.length; i++) {
        if (finders[i].evaluate().isNotEmpty) return i;
      }
    }
    throw TestFailure('Hết ${timeout.inSeconds}s: ${why ?? finders}');
  }

  Future<void> waitGone(
    Finder finder, {
    Duration timeout = const Duration(seconds: 30),
  }) async {
    final end = DateTime.now().add(timeout);
    while (DateTime.now().isBefore(end)) {
      await idle(250);
      if (finder.evaluate().isEmpty) return;
    }
    throw TestFailure('Hết ${timeout.inSeconds}s mà $finder vẫn còn');
  }

  bool exists(Finder finder) => finder.evaluate().isNotEmpty;

  /// In các chữ đang hiển thị (để biết màn nào khi test hỏng).
  void dumpScreen() {
    final texts = <String>[];
    for (final e in find.byType(Text).evaluate()) {
      final w = e.widget as Text;
      final s = w.data ?? w.textSpan?.toPlainText();
      if (s != null && s.trim().isNotEmpty) texts.add(s.replaceAll('\n', ' '));
    }
    debugPrint(
      '── Màn hình lúc hỏng (${texts.length} chữ): '
      '${texts.take(60).join(' | ')}',
    );
  }

  /// Vùng cuộn dọc lớn nhất đang hiển thị (nội dung chính của màn); tránh kéo
  /// nhầm dải cuộn ngang như hàng môn học.
  Finder mainScrollable() {
    Element? best;
    var bestArea = 0.0;
    for (final e in find.byType(Scrollable).evaluate()) {
      final s = e.widget as Scrollable;
      if (axisDirectionToAxis(s.axisDirection) != Axis.vertical) continue;
      final box = e.renderObject;
      if (box is! RenderBox || !box.hasSize || !box.attached) continue;
      final area = box.size.width * box.size.height;
      if (area > bestArea) {
        best = e;
        bestArea = area;
      }
    }
    final chosen = best;
    return chosen == null
        ? find.byType(Scrollable)
        : find.byElementPredicate((e) => identical(e, chosen));
  }

  /// Cuộn tới [finder] trong vùng cuộn chứa nó (hoặc vùng cuộn đầu tiên).
  Future<void> reveal(Finder finder, {Finder? scrollable}) async {
    if (exists(finder)) {
      await t.ensureVisible(finder.first);
      await idle(200);
      return;
    }
    for (var i = 0; i < 30 && !exists(finder); i++) {
      // Màn có thể đang tải (chưa có vùng cuộn): chờ rồi thử lại.
      final area = scrollable ?? mainScrollable();
      if (area.evaluate().isEmpty) {
        await idle(500);
        continue;
      }
      await t.drag(area.first, const Offset(0, -300), warnIfMissed: false);
      await idle(250);
    }
    await waitFor(finder, timeout: const Duration(seconds: 2));
    await t.ensureVisible(finder.first);
    await idle(200);
  }

  Future<void> tap(
    Finder finder, {
    Duration timeout = const Duration(seconds: 30),
    bool scroll = false,
  }) async {
    if (scroll) {
      await reveal(finder);
    } else {
      await waitFor(finder, timeout: timeout);
      await t.ensureVisible(finder.first);
      await idle(150);
    }
    await t.tap(finder.first, warnIfMissed: false);
    await idle();
  }

  Future<void> tapText(
    String text, {
    Duration timeout = const Duration(seconds: 30),
    bool scroll = false,
  }) => tap(find.text(text), timeout: timeout, scroll: scroll);

  Future<void> enter(Finder field, String text) async {
    await waitFor(field);
    await t.ensureVisible(field.first);
    await t.tap(field.first, warnIfMissed: false);
    await idle(150);
    await t.enterText(field.first, text);
    await idle(150);
  }

  /// Về lại màn trước (nút quay lại của AppBar, không có thì nút back Android).
  Future<void> back() async {
    final button = find.byTooltip('Quay lại');
    if (exists(button)) {
      await t.tap(button.first, warnIfMissed: false);
    } else {
      // Không dùng handlePopRoute: ở màn gốc nó đóng luôn app.
      final ctx = find.byType(Scaffold).evaluate().lastOrNull;
      if (ctx != null) {
        final router = GoRouter.of(ctx);
        if (router.canPop()) router.pop();
      }
    }
    await idle(500);
  }

  /// Quay lại cho tới khi thấy thanh tab dưới cùng (về màn chính).
  Future<void> toShell() async {
    for (var i = 0; i < 6 && !exists(find.byType(NavigationBar)); i++) {
      await back();
    }
    await waitFor(find.byType(NavigationBar), why: 'thanh tab dưới cùng');
  }

  /// Bấm tab dưới cùng theo nhãn.
  Future<void> tab(String label) async {
    final finder = find.descendant(
      of: find.byType(NavigationBar),
      matching: find.text(label),
    );
    await tap(finder);
    await idle(500);
  }
}
