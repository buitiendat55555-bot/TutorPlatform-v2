// Kiểm thử tự động kịch bản demo cho hội đồng (docs/KICH-BAN-DEMO-HOI-DONG.md)
// trên máy ảo Android, với backend + AI chạy cục bộ (infra/scripts/demo-local.sh).
//
// Chạy bằng một lệnh: `mobile/scripts/demo-e2e.sh` (xem docs/KIEM-THU-DEMO-E2E.md).
// Test đi qua app thật: đăng nhập học viên → trang chủ → gợi ý gia sư → hồ sơ +
// đặt lịch → lịch học + phòng học 1-1 → trợ giảng → chụp bài (gõ đề) → bài ôn →
// học tập trung; rồi gia sư → lớp nhóm → giải lao → kiểm tra nhanh.
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/main.dart' as app;

import 'support/demo_driver.dart';

void main() {
  IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  testWidgets('Kịch bản demo hội đồng: học viên rồi gia sư', (tester) async {
    expect(
      demoPassword,
      isNotEmpty,
      reason: 'Chạy qua scripts/demo-e2e.sh để truyền mật khẩu demo.',
    );
    final d = DemoDriver(tester);
    await app.main();
    await d.idle(1500);

    await _studentFlow(d);
    await _logout(d);
    await _tutorFlow(d);
    await _logout(d);
  }, timeout: const Timeout(Duration(minutes: 40)));
}

// ───────────────────────── Đăng nhập / đăng xuất ─────────────────────────

Future<void> _login(DemoDriver d, String email) async {
  d.step('Đăng nhập $email');
  // Phiên cũ (lần chạy trước) có thể còn hoặc vừa hết hạn: chờ màn ổn định.
  final loginForm = find.textContaining('Chào mừng bạn quay lại');
  await d.waitForAny(
    [find.byType(NavigationBar), find.text('Đăng nhập')],
    timeout: const Duration(seconds: 60),
    why: 'màn đầu tiên sau khi mở app',
  );
  await d.idle(3000);
  await _skipOnboarding(d);
  if (d.exists(find.byType(NavigationBar)) && !d.exists(loginForm)) {
    await _logout(d);
  }
  if (!d.exists(loginForm)) await d.tap(find.text('Đăng nhập'));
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
    why: 'thanh tab sau khi đăng nhập (sai mật khẩu hoặc API chưa chạy?)',
  );
}

/// Đợt 18: hướng dẫn nhanh 3 trang (Đợt 17) hiện ở lần mở đầu tiên sau khi
/// cài — `flutter test` gỡ và cài lại app mỗi lần chạy nên lần nào cũng gặp;
/// trước đây kịch bản hỏng vì hướng dẫn che form đăng nhập.
Future<void> _skipOnboarding(DemoDriver d) async {
  final skip = find.widgetWithText(TextButton, 'Bỏ qua');
  if (d.exists(find.textContaining('Bước 1/3')) && d.exists(skip)) {
    d.step('   bỏ qua hướng dẫn nhanh lần đầu');
    await d.tap(skip);
    await d.idle(1500);
  }
}

Future<void> _logout(DemoDriver d) async {
  d.step('Đăng xuất');
  await d.tab('Tài khoản');
  await d.idle(1500);
  // Chưa đăng nhập (màn khách / form đăng nhập): không có gì để đăng xuất.
  if (d.exists(find.textContaining('Chào mừng bạn quay lại'))) return;
  try {
    await d.reveal(find.text('Đăng xuất'));
  } on TestFailure {
    return;
  }
  await d.tap(find.text('Đăng xuất'));
  // Có thể có hộp thoại xác nhận.
  final confirm = find.descendant(
    of: find.byType(AlertDialog),
    matching: find.text('Đăng xuất'),
  );
  if (d.exists(confirm)) await d.tap(confirm);
  await d.waitFor(
    find.text('Đăng nhập'),
    timeout: const Duration(seconds: 20),
    why: 'màn khách sau khi đăng xuất',
  );
}

// ───────────────────────────── Học viên ─────────────────────────────

Future<void> _studentFlow(DemoDriver d) async {
  await _login(d, demoStudent);

  d.step('1. Trang chủ học viên');
  await d.tab('Khám phá');
  await d.waitFor(find.textContaining('Chào'), why: 'lời chào trang chủ');
  expect(find.text('Hôm nay học gì?'), findsOneWidget);

  d.step('2. Gợi ý gia sư bằng ngôn ngữ tự nhiên');
  await d.tapText('Mở trợ giảng', scroll: true);
  await d.tapText('Gợi ý gia sư', scroll: true);
  await d.enter(
    find.byType(TextField).first,
    'em lớp 9 yếu phương trình, học tối, dưới 300 nghìn',
  );
  await d.tapText('Tìm gia sư');
  final match = await d.waitForAny(
    [find.text('Phù hợp vì'), find.textContaining('Chưa có gia sư khớp')],
    timeout: aiTimeout,
    why: 'kết quả gợi ý gia sư (embedding cục bộ)',
  );
  expect(match, 0, reason: 'Gợi ý gia sư phải trả về ít nhất một gia sư');
  await d.back();
  await d.back();

  d.step('3. Hồ sơ gia sư và đặt lịch');
  await _cancelAwaitingPayment(d);
  await d.tab('Khám phá');
  await d.tap(find.bySemanticsLabel(RegExp('^Nguyễn Thị Lan')), scroll: true);
  await d.waitFor(find.text('Giới thiệu'), why: 'hồ sơ gia sư');
  await d.tapText('Đặt lịch');
  await d.waitFor(find.text('Chọn môn và cấp học'), why: 'bước 1 đặt lịch');
  await d.tapText('THPT');
  await d.tapText('Học online');
  await d.tapText('Tiếp tục');
  await d.waitFor(find.text('Chọn giờ bắt đầu'), why: 'bước 2 chọn giờ');
  final freeSlot = find.bySemanticsLabel(RegExp(r'còn trống$'));
  await d.idle(2000);
  // "Tuần sau" là nút icon (tooltip), không phải chữ.
  for (var i = 0; i < 3 && !d.exists(freeSlot); i++) {
    await d.tap(find.byTooltip('Tuần sau'));
    await d.idle(1500);
  }
  await d.tap(freeSlot, scroll: true);
  await d.tapText('Tiếp tục');
  await d.waitFor(find.text('Xem lại lịch của bạn'), why: 'bước 3 xem lại');
  await d.tap(find.widgetWithText(FilledButton, 'Đặt lịch'), scroll: true);
  await d.waitFor(
    find.text('Chọn cách thanh toán'),
    why: 'màn thanh toán sau khi tạo lịch',
  );
  // Ví đủ tiền ⇒ trả bằng ví. Không đủ ⇒ cổng VNPay giả lập trong WebView:
  // integration_test không bấm được trong WebView, chỉ kiểm trang tải được
  // (lỗi Đợt 13: máy ảo mở "localhost") rồi thoát — lịch vẫn được giữ chỗ.
  await d.tap(find.textContaining('Ví Gia Sư Việt'), scroll: true);
  await d.tap(find.textContaining('Thanh toán '), scroll: true);
  final paid = await d.waitForAny([
    find.text('Thanh toán thành công'),
    find.text('Cổng thanh toán'),
  ], why: 'thanh toán bằng ví hoặc mở cổng');
  if (paid == 1) {
    await d.idle(8000);
    expect(find.text('Không tải được trang thanh toán.'), findsNothing);
    await d.tap(find.byTooltip('Đóng cổng thanh toán'));
    await d.tapText('Thoát và kiểm tra');
    // Màn kết quả (đang chờ IPN) không có nút quay lại, chỉ có "Xem lịch học".
    await d.tapText('Xem lịch học', timeout: const Duration(seconds: 60));
  }
  await d.idle(2000);
  await d.toShell();
  await _cancelAwaitingPayment(d);

  d.step('4. Lịch học và phòng học 1-1');
  await d.tab('Lịch học');
  await d.waitFor(find.text('Sắp tới'), why: 'tab Lịch học');
  // Đợt 18: vào lớp là bước bắt buộc của kịch bản — không còn bỏ qua khi
  // phòng chưa mở (chạy sau `demo-local.sh --reset`, phòng mở ngay).
  await d.tapText('Vào lớp', timeout: const Duration(seconds: 20));
  await _lobbyAndRoom(d, student: true);

  d.step('5. Trợ giảng: hỏi một câu');
  await d.tab('Khám phá');
  await d.tapText('Mở trợ giảng', scroll: true);
  await d.tap(find.byTooltip('Cuộc trò chuyện mới'));
  await d.tapText('Giải thích');
  await d.enter(find.byType(TextField).last, 'Giải x^2 - 5x + 6 = 0');
  await d.tapText('Gửi');
  await d.waitFor(find.text('Dừng'), why: 'trợ giảng bắt đầu trả lời');
  await d.waitGone(find.text('Dừng'), timeout: aiTimeout);
  // Công thức hiện đẹp: chữ đã đổi x^2 → x² (prettyMath) hoặc LaTeX vẽ bằng
  // InlineMath/MathBlock (model 3B hay trả $x^2$).
  final prettyText = find.textContaining('x²');
  final mathWidget = find.byWidgetPredicate(
    (w) => w is InlineMath || w is MathBlock,
  );
  expect(
    d.exists(prettyText) || d.exists(mathWidget),
    isTrue,
    reason: 'câu trả lời phải hiện công thức đã định dạng',
  );
  await d.back();

  d.step('6. Chụp bài tập (gõ đề)');
  await d.tapText('Chụp bài tập', scroll: true);
  await d.tapText('Hoặc gõ đề bài', scroll: true);
  await d.enter(
    find.byType(TextField).first,
    'Giải phương trình 2x^2 - 7x + 3 = 0',
  );
  await d.tapText('Xin gợi ý từng bước', scroll: true);
  // Bước 1 mở sẵn, các bước sau "mở khi bạn cần" bằng nút "Gợi ý tiếp (2/n)".
  await d.waitFor(
    find.textContaining('Gợi ý tiếp'),
    timeout: aiTimeout,
    why: 'gợi ý từng bước',
  );
  await d.back();

  d.step('7. Bài ôn từ buổi học (mẫu đã seed)');
  await d.tapText('Ôn tập', scroll: true);
  // Đợt 18: thẻ và quiz mẫu cùng giờ tạo nên thứ tự không cố định — chọn đúng
  // bộ thẻ, không lấy mục đầu tiên có chữ "bài ôn mẫu".
  await d.tap(
    find.textContaining('Thẻ ôn buổi học: Toán (bài ôn mẫu)'),
    scroll: true,
  );
  await d.waitFor(find.text('Chạm để lật thẻ'), why: 'thẻ ôn');
  await d.tapText('Chạm để lật thẻ');
  await d.tapText('Đã nhớ');
  await d.back();
  await d.back();

  d.step('8. Học tập trung');
  await d.tapText('Học tập trung', scroll: true);
  await d.waitFor(find.text('Khu vườn của bạn'), why: 'màn học tập trung');
  await d.tap(find.textContaining('Bắt đầu'));
  await d.waitFor(find.text('Bỏ cuộc'), why: 'phiên đang chạy');
  await d.tapText('Bỏ cuộc');
  await d.tap(
    find.descendant(
      of: find.byType(AlertDialog),
      matching: find.text('Bỏ cuộc'),
    ),
  );
  await d.waitFor(find.text('Cây đã héo'), why: 'kết quả bỏ cuộc');
  await d.toShell();
}

// ───────────────────────────── Gia sư ─────────────────────────────

Future<void> _tutorFlow(DemoDriver d) async {
  await _login(d, demoTutor);

  d.step('9. Trang chủ gia sư');
  await d.tab('Tổng quan');
  await d.waitFor(find.text('Hôm nay dạy gì nào?'), why: 'trang chủ gia sư');

  d.step('10. Lớp nhóm');
  await d.tab('Tài khoản');
  await d.tapText('Lớp học nhóm', scroll: true);
  await d.tapText('Vào lớp', timeout: const Duration(seconds: 15));
  await _lobbyAndRoom(d, student: false);
}

// ─────────────────────────── Phòng học ───────────────────────────

Future<void> _lobbyAndRoom(DemoDriver d, {required bool student}) async {
  await d.waitFor(find.text('Sảnh phòng học'), why: 'sảnh phòng học');
  await d.waitFor(
    find.text('Phòng học đã mở'),
    timeout: const Duration(seconds: 20),
    why: 'phòng đã mở (quyền camera/micro đã cấp?)',
  );
  await d.tap(find.widgetWithText(FilledButton, 'Vào lớp'));
  await d.waitFor(find.text('Bảng trắng'), why: 'trong phòng học');
  await d.idle(2000);

  if (student) {
    d.step('   thả cảm xúc "Đã hiểu"');
    final understood = find.bySemanticsLabel('Đã hiểu');
    if (d.exists(understood)) await d.tap(understood);

    d.step('   hỏi đáp ẩn danh: gửi một câu');
    await _openQna(d);
    await d.enter(
      find.descendant(
        of: find.byType(BottomSheet),
        matching: find.byType(TextField),
      ),
      'Vì sao Δ < 0 thì phương trình vô nghiệm ạ?',
    );
    await d.tap(find.byTooltip('Gửi câu hỏi'));
    await d.waitFor(
      find.text('Vì sao Δ < 0 thì phương trình vô nghiệm ạ?'),
      why: 'câu hỏi ẩn danh hiện trong danh sách',
    );
    await d.back();
  } else {
    // Máy ảo không có micro thật ⇒ không có lời giảng; lớp nhóm không có tài
    // liệu. Như lúc demo thật, gia sư ghi đề lên bảng trắng rồi lưu bảng — AI
    // soạn câu kiểm tra nhanh từ chữ trên bảng (bước 12).
    d.step('10b. Viết đề lên bảng trắng và lưu bảng');
    final textTool = find.byTooltip('Chữ');
    final boardTab = find.ancestor(
      of: find.text('Bảng trắng'),
      matching: find.byType(InkWell),
    );
    for (var i = 0; i < 3 && !d.exists(textTool); i++) {
      // Lớp nhóm: bảng trắng là tab thứ hai, cạnh tab Video.
      await d.t.tap(boardTab.first);
      await d.idle(1500);
    }
    await d.tap(textTool, timeout: const Duration(seconds: 10));
    await d.tap(find.bySemanticsLabel('Bảng trắng cộng tác'), scroll: true);
    await d.waitFor(find.text('Nhập chữ'), why: 'hộp thoại nhập chữ');
    await d.enter(
      find.descendant(
        of: find.byType(AlertDialog),
        matching: find.byType(TextField),
      ),
      'Phương trình bậc hai ax² + bx + c = 0. Biệt thức Δ = b² − 4ac. '
      'Δ > 0: hai nghiệm phân biệt; Δ = 0: nghiệm kép; Δ < 0: vô nghiệm. '
      'Ví dụ x² − 5x + 6 = 0 có Δ = 1, hai nghiệm x = 2 và x = 3.',
    );
    await d.tapText('Thêm');
    await d.tap(find.bySemanticsLabel('Lưu ảnh bảng'), scroll: true);
    await d.waitFor(find.textContaining('Đã lưu ảnh bảng'), why: 'lưu bảng');

    d.step('11. Đồng hồ giải lao');
    await d.tap(find.byTooltip('Công cụ lớp'));
    await d.tapText('Đồng hồ giải lao');
    await d.tapText('1 / 1 · thử nhanh', scroll: true);
    await d.tapText('Bắt đầu', scroll: true);
    await d.waitFor(find.textContaining('Đang học'), why: 'đồng hồ đang chạy');

    d.step('12. Kiểm tra nhanh');
    await d.tap(find.byTooltip('Công cụ lớp'));
    await d.tapText('Kiểm tra nhanh');
    final quiz = await d.waitForAny(
      [find.textContaining('Câu 1/'), find.text('Chưa soạn được câu hỏi')],
      timeout: aiTimeout,
      why: 'AI soạn câu kiểm tra nhanh',
    );
    expect(quiz, 0, reason: 'Kiểm tra nhanh phải soạn được câu hỏi');
    await d.tapText('Dừng');
    await d.idle(1500);
    final close = find.text('Quay lại lớp');
    if (d.exists(close)) await d.tap(close);

    d.step('12b. Hỏi đáp ẩn danh (gia sư xem)');
    await _openQna(d);
    await d.waitFor(find.text('Hỏi đáp ẩn danh'), why: 'bảng hỏi đáp');
    await d.back();

    d.step('   dừng đồng hồ giải lao');
    await d.tap(find.byTooltip('Công cụ lớp'));
    await d.tapText('Đồng hồ giải lao');
    await d.tapText('Dừng đồng hồ', scroll: true);
  }

  d.step('   rời lớp');
  await d.tap(find.byTooltip('Rời lớp'));
  await d.tap(
    find.descendant(
      of: find.byType(AlertDialog),
      matching: find.text('Rời lớp'),
    ),
  );
  await d.idle(1500);
  await d.back();
}

/// Mở bảng hỏi đáp: nút trên thanh phòng học có tooltip "Hỏi đáp, n câu…".
Future<void> _openQna(DemoDriver d) async {
  await d.tap(
    find.byWidgetPredicate(
      (w) => w is Tooltip && (w.message ?? '').startsWith('Hỏi đáp'),
    ),
  );
  await d.waitFor(find.text('Hỏi đáp ẩn danh'), why: 'bảng hỏi đáp');
}

/// Huỷ các lịch "Chờ thanh toán" (do lần chạy này hoặc lần trước tạo) để kịch
/// bản chạy lặp lại được mà không chạm giới hạn số lịch chờ.
Future<void> _cancelAwaitingPayment(DemoDriver d) async {
  d.step('   dọn lịch chờ thanh toán');
  await d.tab('Lịch học');
  await d.tapText('Chờ xác nhận');
  await d.idle(2500);
  for (var i = 0; i < 6; i++) {
    final pending = find.text('Chờ thanh toán');
    if (!d.exists(pending)) break;
    await d.tap(pending);
    await d.tap(find.text('Huỷ lịch'), scroll: true);
    await d.waitFor(find.text('Huỷ lịch học này?'), why: 'xác nhận huỷ');
    await d.tap(find.text('Huỷ lịch').last, scroll: true);
    await d.waitFor(find.text('Đã huỷ lịch học.'), why: 'huỷ thành công');
    await d.toShell();
    await d.tab('Lịch học');
    await d.tapText('Chờ xác nhận');
    await d.idle(2500);
  }
  await d.tapText('Sắp tới');
}
