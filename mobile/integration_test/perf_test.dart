// Đo hiệu năng app trên máy ảo (Đợt 14): giật khung khi cuộn trang Khám phá
// (danh sách gia sư) và khi ngồi trong phòng học 1-1, bằng
// `IntegrationTestWidgetsFlutterBinding.watchPerformance` (FrameTiming của
// engine: thời gian build UI và raster mỗi khung).
//
// Chạy (profile, xem docs/HIEU-NANG-APP.md):
//   TP_LAN_HOST=10.0.2.2 mobile/scripts/demo-e2e.sh \
//     --target integration_test/perf_test.dart --profile
// Kết quả in ra dòng `PERF {...}` và (khi chạy bằng flutter drive) ghi vào
// build/integration_response_data.json.
import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:integration_test/integration_test.dart';
import 'package:tutorplatform/main.dart' as app;

import 'support/demo_driver.dart';

void main() {
  final binding = IntegrationTestWidgetsFlutterBinding.ensureInitialized();

  Future<void> measure(String key, Future<void> Function() action) async {
    await binding.watchPerformance(action, reportKey: key);
    final s = binding.reportData![key] as Map<String, dynamic>;
    // Chỉ in các số cần cho báo cáo (ms), gọn một dòng.
    final row = <String, Object?>{
      'key': key,
      'frames': s['frame_count'] ?? s['frame_build_time_count'],
      'build_avg': s['average_frame_build_time_millis'],
      'build_p90': s['90th_percentile_frame_build_time_millis'],
      'build_worst': s['worst_frame_build_time_millis'],
      'build_missed': s['missed_frame_build_budget_count'],
      'raster_avg': s['average_frame_rasterizer_time_millis'],
      'raster_p90': s['90th_percentile_frame_rasterizer_time_millis'],
      'raster_worst': s['worst_frame_rasterizer_time_millis'],
      'raster_missed': s['missed_frame_rasterizer_budget_count'],
    };
    debugPrint('PERF ${jsonEncode(row)}');
  }

  testWidgets('Hiệu năng: mở app, cuộn Khám phá, phòng học', (tester) async {
    expect(
      demoPassword,
      isNotEmpty,
      reason: 'Chạy qua scripts/demo-e2e.sh để truyền mật khẩu demo.',
    );
    final d = DemoDriver(tester);

    final startup = Stopwatch()..start();
    await app.main();
    await d.waitForAny(
      [find.byType(NavigationBar), find.text('Đăng nhập')],
      timeout: const Duration(seconds: 60),
      why: 'màn đầu tiên sau khi mở app',
    );
    final first = {
      'key': 'first_screen_ms',
      'value': startup.elapsedMilliseconds,
    };
    debugPrint('PERF ${jsonEncode(first)}');

    await _login(d);

    d.step('Cuộn trang Khám phá (danh sách gia sư)');
    await d.tab('Khám phá');
    await d.waitFor(find.textContaining('Chào'), why: 'trang chủ');
    await d.idle(3000);
    await measure('kham_pha_scroll', () async {
      for (var i = 0; i < 4; i++) {
        await d.t.fling(d.mainScrollable(), const Offset(0, -500), 1500);
        await d.idle(900);
      }
      for (var i = 0; i < 4; i++) {
        await d.t.fling(d.mainScrollable(), const Offset(0, 500), 1500);
        await d.idle(900);
      }
    });

    d.step('Phòng học 1-1');
    await d.tab('Lịch học');
    await d.waitFor(find.text('Sắp tới'), why: 'tab Lịch học');
    await d.idle(1500);
    final enter = find.text('Vào lớp');
    if (!d.exists(enter)) {
      d.step('   (bỏ qua phòng học: chưa tới giờ mở phòng 1-1)');
      return;
    }
    await d.tap(enter);
    await d.waitFor(find.text('Phòng học đã mở'));
    await d.tap(find.widgetWithText(FilledButton, 'Vào lớp'));
    await d.waitFor(find.text('Bảng trắng'), why: 'trong phòng học');
    await d.idle(4000);
    await measure('phong_hoc_1_1_idle', () => d.idle(8000));
    await measure('phong_hoc_1_1_tha_cam_xuc', () async {
      final understood = find.bySemanticsLabel('Đã hiểu');
      for (var i = 0; i < 3 && d.exists(understood); i++) {
        await d.t.tap(understood.first, warnIfMissed: false);
        await d.idle(1500);
      }
      await d.idle(2000);
    });
  }, timeout: const Timeout(Duration(minutes: 15)));
}

Future<void> _login(DemoDriver d) async {
  d.step('Đăng nhập $demoStudent');
  await d.idle(2000);
  if (d.exists(find.byType(NavigationBar)) &&
      !d.exists(find.textContaining('Chào mừng bạn quay lại'))) {
    return; // Phiên cũ còn hiệu lực.
  }
  if (!d.exists(find.textContaining('Chào mừng bạn quay lại'))) {
    await d.tap(find.text('Đăng nhập'));
  }
  await d.waitFor(find.byType(TextField), why: 'form đăng nhập');
  await d.enter(find.byType(TextField).at(0), demoStudent);
  await d.enter(find.byType(TextField).at(1), demoPassword);
  await d.t.testTextInput.receiveAction(TextInputAction.done);
  await d.idle(500);
  final submit = find.widgetWithText(FilledButton, 'Đăng nhập');
  if (d.exists(submit)) await d.tap(submit);
  await d.waitFor(
    find.text('Tài khoản'),
    timeout: const Duration(seconds: 45),
    why: 'thanh tab sau khi đăng nhập',
  );
}
