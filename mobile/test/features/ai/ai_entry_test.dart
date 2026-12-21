import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_ai.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

const _aiPaths = '/api/ai/';

bool _isAi(String path) => path.startsWith(_aiPaths);

/// Thay cho bộ test "sắp ra mắt" của giai đoạn 6: lối vào Trợ giảng AI giờ
/// là thật (cần đăng nhập), không còn màn giữ chỗ.
void main() {
  testApp(
    'thẻ Trợ giảng AI ở Khám phá là lối vào thật, không còn "sắp ra mắt"',
    (tester) async {
      final b = aiBackend();
      await pumpApp(tester, backend: b, location: '/');
      expect(find.text('Trợ giảng AI'), findsOneWidget);
      expect(find.text('Mở trợ giảng'), findsOneWidget);
      expect(find.text('Sắp ra mắt'), findsNothing);

      await tester.ensureVisible(find.text('Trợ giảng AI'));
      await tester.tap(find.text('Trợ giảng AI'));
      await tester.pumpAndSettle();

      // Màn danh sách hội thoại thật: nhãn cục bộ, lối vào, hội thoại từ API.
      expect(
        find.text('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
        findsOneWidget,
      );
      expect(find.text('Tài liệu'), findsOneWidget);
      expect(find.text('Ôn tập'), findsOneWidget);
      expect(find.text('Gợi ý gia sư'), findsOneWidget);
      expect(find.text('Đạo hàm cơ bản'), findsOneWidget);
      expect(find.text('Trợ giảng AI đang được chuẩn bị'), findsNothing);
      final paths = b.api.requests.map((r) => r.path);
      expect(paths, contains('/api/ai/status'));
      expect(paths, contains('/api/ai/conversations'));
    },
  );

  testApp('khách bấm thẻ Trợ giảng AI => đến đăng nhập, không gọi API AI', (
    tester,
  ) async {
    final b = TestBackend();
    await pumpApp(tester, backend: b, location: '/');
    // Đợt 11: thẻ trợ giảng nằm dưới hàng môn học.
    await tester.scrollUntilVisible(
      find.text('Trợ giảng AI'),
      300,
      scrollable: find
          .byWidgetPredicate((w) => w is Scrollable && w.axis == Axis.vertical)
          .first,
    );
    await tester.ensureVisible(find.text('Trợ giảng AI'));
    await tester.tap(find.text('Trợ giảng AI'));
    await tester.pumpAndSettle();
    // Màn đăng nhập (có nút Đăng nhập), không phải danh sách trợ giảng.
    expect(find.widgetWithText(FilledButton, 'Đăng nhập'), findsWidgets);
    expect(
      find.text('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
      findsNothing,
    );
    expect(b.api.requests.any((r) => _isAi(r.path)), isFalse);
  });

  testApp('gia sư mở /tro-giang: không có mục Gợi ý gia sư (chỉ học viên)', (
    tester,
  ) async {
    await pumpApp(
      tester,
      backend: aiBackend(role: 'Tutor'),
      location: '/tro-giang',
    );
    expect(find.text('Tài liệu'), findsOneWidget);
    expect(find.text('Gợi ý gia sư'), findsNothing);
  });

  testApp('học viên mở /tim-gia-su/goi-y được; gia sư bị chặn', (tester) async {
    await pumpApp(tester, backend: aiBackend(), location: '/tim-gia-su/goi-y');
    expect(find.text('Bạn cần học gì?'), findsOneWidget);
  });

  testApp('gia sư vào /tim-gia-su/goi-y => không có quyền', (tester) async {
    final c = await pumpApp(
      tester,
      backend: aiBackend(role: 'Tutor'),
      location: '/tim-gia-su/goi-y',
    );
    expect(currentLocation(c), '/khong-co-quyen');
  });

  testApp('chế độ tối dựng không lỗi', (tester) async {
    await pumpApp(
      tester,
      backend: aiBackend(),
      location: '/tro-giang',
      brightness: Brightness.dark,
    );
    expect(tester.takeException(), isNull);
    expect(
      find.text('Trợ giảng AI · tự động lọc nội dung không phù hợp'),
      findsOneWidget,
    );
  });
}
