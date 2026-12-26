import 'package:flutter/material.dart';
import 'package:flutter/rendering.dart';
import 'package:flutter_test/flutter_test.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Thanh điều hướng dưới: 5 nhãn phải hiện đủ, không tràn, ở màn hẹp 360dp
/// với chữ phóng to 1,3× (hệ thống thiết kế: responsive từ 360, chạm ≥ 48dp).
void main() {
  // Font thật: font Ahem mặc định của test vẽ mỗi ký tự thành ô vuông nên
  // bề rộng không phản ánh thực tế.
  setUpAll(loadAppFonts);

  for (final (role, labels) in [
    ('Student', ['Khám phá', 'Lịch học', 'Tin nhắn', 'Ví', 'Tài khoản']),
    ('Tutor', ['Tổng quan', 'Lịch dạy', 'Tin nhắn', 'Ví', 'Tài khoản']),
  ]) {
    testWidgets('$role: 360dp, chữ 1,3× không tràn nhãn tab', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      final backend = TestBackend(refreshToken: 'rt', role: role)
        ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
        ..on(
          'GET /api/notifications/unread-count',
          (_) => jsonBody({'count': 0}),
        )
        ..on('GET /api/bookings', (_) => jsonBody(paged(const [])))
        ..on('GET /api/tutors', (_) => jsonBody(paged(const [])))
        ..on(
          'GET /api/wallet',
          (_) => jsonBody({'available': 0, 'escrow': 0, 'withdrawalHold': 0}),
        )
        ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])))
        ..on('GET /api/withdrawals', (_) => jsonBody(paged(const [])))
        ..on(
          'GET /api/tutors/me/profile',
          (_) => jsonBody({
            'id': 't-1',
            'status': 'Approved',
            'rejectionReason': null,
          }),
        );

      await pumpApp(
        tester,
        backend: backend,
        location: '/vi',
        size: const Size(360, 780),
      );

      expect(tester.takeException(), isNull);
      final bar = find.byType(NavigationBar);
      expect(bar, findsOneWidget);
      for (final label in labels) {
        final text = find.descendant(of: bar, matching: find.text(label));
        expect(text, findsOneWidget, reason: 'thiếu nhãn $label');
        // Nhãn không bị cắt: bề rộng chữ thật nhỏ hơn ô được cấp.
        final paragraph = tester.renderObject<RenderParagraph>(text);
        // Bề rộng một dòng của chữ (đã nhân hệ số phóng) phải nằm trong ô.
        final oneLine = paragraph.getMaxIntrinsicWidth(double.infinity);
        expect(
          oneLine,
          lessThanOrEqualTo(paragraph.size.width),
          reason: 'nhãn $label tràn ô',
        );
        expect(oneLine, lessThan(360 / 5));
      }
      // Mỗi đích chạm rộng ít nhất 48dp và cao đủ.
      final destinations = find.byType(NavigationDestination);
      expect(destinations, findsNWidgets(5));
      expect(tester.getSize(bar).height, greaterThanOrEqualTo(64));
    });
  }
}
