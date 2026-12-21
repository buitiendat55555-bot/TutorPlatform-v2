// Đợt 17: đi qua MỌI màn của app thật trên máy ảo (backend demo local) và đánh
// dấu chỗ chụp. Không tự chụp: in dòng `📸 SHOT <tên>` rồi đứng yên vài giây để
// `scripts/screenshot-tour.sh` chụp bằng `adb exec-out screencap` (ảnh thật,
// gồm thanh trạng thái). Script chạy hai lượt: sáng rồi tối
// (`cmd uimode night`).
//
// Chỉ điều hướng + chụp, không đặt lịch/không gửi gì lên server (chạy lại được
// nhiều lần trên cùng dữ liệu demo).
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:integration_test/integration_test.dart';
import 'package:tutorplatform/main.dart' as app;

import 'support/demo_driver.dart';

/// Chỉ chụp màn có tên chứa chuỗi này (rỗng = tất cả), để chụp lại vài màn.
const String only = String.fromEnvironment('TOUR_ONLY');

/// Widget riêng tư theo tên lớp (vd. `_ConversationTile`).
Finder _tile(String type) =>
    find.byWidgetPredicate((w) => w.runtimeType.toString() == type);

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  testWidgets('Tour chụp màn hình', (tester) async {
    expect(
      demoPassword,
      isNotEmpty,
      reason: 'Chạy qua scripts/screenshot-tour.sh',
    );
    final d = DemoDriver(tester);
    final tour = _Tour(d);
    await app.main();
    await d.idle(2500);

    await tour.guest();
    await tour.login(demoStudent);
    await tour.student();
    await tour.logout();
    await tour.login(demoTutor);
    await tour.tutor();
    await tour.logout();
  }, timeout: const Timeout(Duration(minutes: 30)));
}

class _Tour {
  new(this.d);

  final DemoDriver d;

  Future<void> shot(String name, {int settleMs = 1800}) async {
    if (only.isNotEmpty && !name.contains(only)) return;
    await d.idle(settleMs);
    debugPrint('📸 SHOT $name');
    // Script chụp trong lúc này (screencap ~0,5–1 s trên máy ảo).
    await d.idle(2200);
  }

  BuildContext get _ctx => find.byType(Scaffold).evaluate().last;

  Future<void> go(
    String path,
    String name, {
    Finder? waitFor,
    int settleMs = 1800,
  }) async {
    GoRouter.of(_ctx).go(path);
    await d.idle(600);
    if (waitFor != null) {
      try {
        await d.waitFor(waitFor, timeout: const Duration(seconds: 20));
      } on TestFailure {
        debugPrint('⚠ TOUR: $name chưa thấy nội dung chờ, vẫn chụp');
      }
    }
    await shot(name, settleMs: settleMs);
  }

  Future<void> scrollShot(String name) async {
    final area = d.mainScrollable();
    if (area.evaluate().isEmpty) return;
    await d.t.drag(area.first, const Offset(0, -520), warnIfMissed: false);
    await shot(name, settleMs: 900);
    await d.t.drag(area.first, const Offset(0, 2000), warnIfMissed: false);
    await d.idle();
  }

  /// Hướng dẫn lần đầu (Đợt 17): có thì chụp 3 trang rồi đóng.
  Future<void> onboarding() async {
    if (!d.exists(find.text('Bỏ qua'))) return;
    await shot('chung-00-huong-dan-1');
    await d.tap(find.text('Tiếp'));
    await shot('chung-00-huong-dan-2');
    await d.tap(find.text('Tiếp'));
    await shot('chung-00-huong-dan-3');
    await d.tap(find.text('Bắt đầu học'));
    await d.idle(800);
  }

  Future<void> guest() async {
    await d.idle(2500);
    await onboarding();
    await d.waitForAny([
      find.byType(NavigationBar),
      find.text('Đăng nhập'),
    ], timeout: const Duration(seconds: 60));
    if (d.exists(find.text('Tài khoản')) && !d.exists(find.text('Đăng nhập'))) {
      await logout();
    }
    await shot('chung-01-khach-trang-chu');
    await go(
      '/dang-nhap',
      'chung-02-dang-nhap',
      waitFor: find.byType(TextField),
    );
    await go('/dang-ky', 'chung-03-dang-ky', waitFor: find.byType(TextField));
    await go(
      '/quen-mat-khau',
      'chung-04-quen-mat-khau',
      waitFor: find.byType(TextField),
    );
    await go('/tim-gia-su', 'chung-05-khach-tim-gia-su');
  }

  Future<void> login(String email) async {
    d.step('Đăng nhập $email');
    GoRouter.of(_ctx).go('/dang-nhap');
    await d.waitFor(find.byType(TextField), why: 'form đăng nhập');
    await d.enter(find.byType(TextField).at(0), email);
    await d.enter(find.byType(TextField).at(1), demoPassword);
    await d.t.testTextInput.receiveAction(TextInputAction.done);
    await d.idle(500);
    final submit = find.widgetWithText(FilledButton, 'Đăng nhập');
    if (d.exists(submit)) await d.tap(submit);
    await d.waitFor(
      find.text('Tài khoản'),
      timeout: const Duration(seconds: 45),
    );
    await d.idle(1500);
  }

  Future<void> logout() async {
    GoRouter.of(_ctx).go('/tai-khoan');
    await d.idle(1500);
    try {
      await d.reveal(find.text('Đăng xuất'));
    } on TestFailure {
      return;
    }
    await d.tap(find.text('Đăng xuất'));
    final confirm = find.descendant(
      of: find.byType(AlertDialog),
      matching: find.text('Đăng xuất'),
    );
    if (d.exists(confirm)) await d.tap(confirm);
    await d.waitFor(
      find.text('Đăng nhập'),
      timeout: const Duration(seconds: 20),
    );
  }

  /// Mở chi tiết đầu tiên khớp [finder] (nếu có), chụp, quay lại.
  Future<void> openFirst(
    Finder finder,
    String name, {
    bool scroll = false,
  }) async {
    try {
      await d.tap(finder, timeout: const Duration(seconds: 8), scroll: scroll);
      // TestFailure (hết giờ chờ) hoặc StateError (danh sách rỗng): bỏ qua màn.
    } on Object {
      debugPrint('⚠ TOUR: bỏ qua $name (không thấy mục để mở)');
      return;
    }
    await shot(name, settleMs: 2500);
    await scrollShot('$name-cuon');
    await d.back();
    await d.idle(600);
  }

  Future<void> student() async {
    await go('/', 'hs-01-trang-chu', waitFor: find.text('Hôm nay học gì?'));
    await scrollShot('hs-01-trang-chu-cuon');
    await go('/tim-gia-su', 'hs-02-tim-gia-su');
    await openFirst(find.textContaining('/giờ'), 'hs-03-ho-so-gia-su');
    await go(
      '/tim-gia-su/goi-y',
      'hs-04-goi-y-gia-su',
      waitFor: find.byType(TextField),
    );
    await go('/hoc-vien/lich-hoc', 'hs-05-lich-hoc');
    await openFirst(find.textContaining('Toán'), 'hs-06-chi-tiet-buoi');
    await go('/tin-nhan', 'hs-07-tin-nhan');
    // Ô hội thoại là widget riêng (không phải ListTile) — tìm theo tên lớp.
    await openFirst(_tile('_ConversationTile'), 'hs-08-hoi-thoai');
    await go('/thong-bao', 'hs-09-thong-bao');
    await go('/tro-giang', 'hs-10-tro-giang');
    await openFirst(
      _tile('_ConversationTile'),
      'hs-11-tro-giang-hoi-thoai',
      scroll: true,
    );
    await go('/tro-giang/chup-bai', 'hs-12-chup-bai');
    await go('/tro-giang/hoi-bang-giong', 'hs-13-hoi-bang-giong');
    await go('/tro-giang/on-tap', 'hs-14-on-tap');
    await go('/tro-giang/tai-lieu', 'hs-15-tai-lieu');
    await go('/tap-trung', 'hs-16-tap-trung');
    await go('/thanh-tich', 'hs-17-thanh-tich');
    await go('/bai-tap', 'hs-18-bai-tap');
    await go('/lop-nhom', 'hs-19-lop-nhom');
    await go('/dau-tri', 'hs-20-dau-tri');
    await go('/blog', 'hs-21-blog');
    await go('/vi', 'hs-22-vi');
    await go('/tai-khoan', 'hs-23-tai-khoan');
    await scrollShot('hs-23-tai-khoan-cuon');
  }

  Future<void> tutor() async {
    await go('/gia-su-cua-toi', 'gs-01-tong-quan');
    await scrollShot('gs-01-tong-quan-cuon');
    await go('/gia-su-cua-toi/lich-day', 'gs-02-lich-day');
    await go('/lop-nhom', 'gs-03-lop-nhom');
    await openFirst(
      find.textContaining('phương trình bậc hai'),
      'gs-04-lop-nhom-chi-tiet',
    );
    await go('/bai-tap', 'gs-05-bai-tap');
    await go('/tin-nhan', 'gs-06-tin-nhan');
    await go('/vi', 'gs-07-vi');
    await go('/vi/rut-tien', 'gs-08-rut-tien');
    await go('/tro-giang', 'gs-09-tro-giang');
    await go('/tai-khoan', 'gs-10-tai-khoan');
  }
}
