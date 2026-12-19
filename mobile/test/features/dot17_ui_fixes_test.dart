// Đợt 17: lỗi tìm ra khi soát ảnh máy ảo (screenshot tour).
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/account/presentation/account_screen.dart';

import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

void main() {
  testApp('Tin nhắn trống của GIA SƯ: không mời "Tìm gia sư"', (tester) async {
    final backend = TestBackend(refreshToken: 'rt', role: 'Tutor')
      ..refreshHandler = ((o) => jsonBody(authJson(roles: ['Tutor'])))
      ..on(
        'GET /api/conversations',
        (_) => jsonBody(paged(const <Map<String, Object?>>[], pageSize: 50)),
      );
    await pumpApp(tester, backend: backend, location: '/tin-nhan');
    expect(find.text('Chưa có tin nhắn nào'), findsOneWidget);
    expect(find.textContaining('Học viên nhắn hỏi lịch'), findsOneWidget);
    expect(find.text('Tìm gia sư'), findsNothing);
  });

  testApp('Gợi ý gia sư: bấm câu mẫu thì điền vào ô và bật nút tìm', (
    tester,
  ) async {
    await pumpApp(tester, backend: aiBackend(), location: '/tim-gia-su/goi-y');
    expect(find.text('Thử kể như thế này:'), findsOneWidget);
    const sample = 'Luyện IELTS Speaking online cho người đi làm';
    await tester.tap(find.text(sample));
    await tester.pump();
    expect(
      tester.widget<TextField>(find.byType(TextField)).controller!.text,
      sample,
    );
    final submit = tester.widget<FilledButton>(
      find.widgetWithText(FilledButton, 'Tìm gia sư'),
    );
    expect(submit.onPressed, isNotNull);
  });

  test(
    'breakableEmail: chỉ ngắt trước @, không ngắt sau dấu chấm tên miền',
    () {
      const email = 'minhanh.nguyen@demo.tutorplatform.local';
      final shown = breakableEmail(email);
      expect(shown.replaceAll('​', '').replaceAll('⁠', ''), email);
      expect(shown, contains('​@'));
      expect(shown, contains('tutorplatform.⁠local'));
      expect(breakableEmail('khong-co-a-cong'), 'khong-co-a-cong');
    },
  );
}
