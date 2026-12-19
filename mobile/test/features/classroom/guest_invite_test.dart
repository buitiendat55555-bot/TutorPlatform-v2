import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:qr_flutter/qr_flutter.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';

/// Đợt 16: gia sư mời khách xem lớp bằng mã QR; khách thả cảm xúc ⇒ gia sư
/// thấy.
Future<void> _enterRoom(WidgetTester tester, ClassroomHarness h) async {
  await pumpApp(
    tester,
    backend: h.backend,
    location: '/phong-hoc/s-1',
    extra: h.overrides,
    settle: false,
  );
  await pumpFrames(tester);
  await tester.tap(find.text('Vào lớp'));
  await pumpFrames(tester, 10);
}

const _path = '/api/classroom/sessions/s-1/guest-invite';
const _key = 'K7QM2XDP';

Map<String, Object?> _invite({
  String code = '482913',
  List<String> guests = const [],
}) => {
  'sessionId': 's-1',
  'code': code,
  'joinPath': '/khach/$code',
  'joinUrl': 'http://192.168.1.5:5173/khach/$code',
  'presentUrl': 'http://192.168.1.5:5173/trinh-chieu/$code#k=$_key',
  'expiresAt': DateTime.utc(2030, 1, 7, 12, 30).toIso8601String(),
  'maxGuests': 10,
  'guests': guests,
};

void main() {
  testApp('gia sư mở "Mời khách" ⇒ tạo mời, hiện QR + mã, khách tự cập nhật', (
    tester,
  ) async {
    final h = ClassroomHarness(role: 'Tutor');
    var gets = 0;
    var posts = 0;
    h.backend
      ..on('GET $_path', (_) {
        gets++;
        // Lần đầu chưa có lời mời; về sau có 2 khách vào.
        return jsonBody(
          gets == 1 ? null : _invite(guests: ['Cô Lan', 'Thầy Minh']),
        );
      })
      ..on('POST $_path', (_) {
        posts++;
        return jsonBody(_invite(code: posts == 1 ? '482913' : '705116'));
      });
    await _enterRoom(tester, h);

    await openClassTool(tester, 'Mời khách (mã QR)');
    await pumpFrames(tester);
    expect(find.text('Mời khách xem lớp'), findsOneWidget);
    expect(posts, 1);
    expect(find.byType(QrImageView), findsOneWidget);
    expect(
      find.bySemanticsLabel('Mã QR vào lớp học thử, mã 482913'),
      findsOneWidget,
    );
    expect(find.text('482 913'), findsOneWidget);
    expect(find.bySemanticsLabel('4 8 2 9 1 3'), findsOneWidget);
    expect(find.text('0/10 khách đã vào'), findsOneWidget);
    // Đợt 19: link màn trình chiếu kèm khoá máy chiếu do API trả (mã QR
    // công khai không đủ để xin vé).
    expect(
      find.text('http://192.168.1.5:5173/trinh-chieu/482913#k=$_key'),
      findsOneWidget,
    );

    // Sau vài giây danh sách khách tự cập nhật.
    await tester.pump(const Duration(seconds: 5));
    await pumpFrames(tester);
    expect(find.text('2/10 khách đã vào'), findsOneWidget);
    expect(find.text('Cô Lan'), findsOneWidget);

    // Đổi mã ⇒ mã mới. Bảng cuộn được: link màn trình chiếu (Đợt 19) dài hơn
    // nên nút có thể nằm dưới mép màn 844 px.
    await tester.ensureVisible(find.text('Đổi mã'));
    await pumpFrames(tester);
    await tester.tap(find.text('Đổi mã'));
    await pumpFrames(tester);
    expect(posts, 2);
    expect(find.text('705 116'), findsOneWidget);
  });

  testApp('kết thúc mời ⇒ gọi DELETE, đóng bảng, báo đã kết thúc', (
    tester,
  ) async {
    final h = ClassroomHarness(role: 'Tutor');
    var deleted = 0;
    h.backend
      ..on('GET $_path', (_) => jsonBody(_invite()))
      ..on('DELETE $_path', (_) {
        deleted++;
        return jsonBody(true);
      });
    await _enterRoom(tester, h);
    await openClassTool(tester, 'Mời khách (mã QR)');
    await pumpFrames(tester);
    // Đã có lời mời còn hạn ⇒ dùng lại, không tạo mã mới.
    expect(find.text('482 913'), findsOneWidget);

    await tester.ensureVisible(find.text('Kết thúc mời'));
    await pumpFrames(tester);
    await tester.tap(find.text('Kết thúc mời'));
    await pumpFrames(tester, 8);
    expect(deleted, 1);
    expect(find.text('Mời khách xem lớp'), findsNothing);
    expect(find.text('Đã kết thúc mời khách.'), findsOneWidget);
  });

  testApp('lỗi tạo mời ⇒ hiện thông điệp của server, bấm lại được', (
    tester,
  ) async {
    final h = ClassroomHarness(role: 'Tutor');
    h.backend
      ..on('GET $_path', (_) => jsonBody(null))
      ..on(
        'POST $_path',
        (_) => problemBody(400, code: 'classroom.outside_window'),
      );
    await _enterRoom(tester, h);
    await openClassTool(tester, 'Mời khách (mã QR)');
    await pumpFrames(tester);
    expect(
      find.text('Chưa tới giờ vào lớp hoặc buổi học đã qua.'),
      findsOneWidget,
    );
    expect(find.widgetWithText(FilledButton, 'Đổi mã'), findsOneWidget);
  });

  testApp('khách thả cảm xúc ⇒ gia sư thấy thông báo ngắn; học viên không', (
    tester,
  ) async {
    final h = ClassroomHarness(role: 'Tutor');
    await _enterRoom(tester, h);
    h.hub.emit('GuestReactionReceived', [
      {
        'sessionId': 's-1',
        'guestId': 'g-1',
        'name': 'Cô Lan',
        'kind': 'slow_down',
        'at': DateTime.utc(2030).toIso8601String(),
      },
    ]);
    await pumpFrames(tester);
    expect(find.text('Cô Lan (khách): Chậm lại'), findsOneWidget);
  });

  testApp('học viên không có mục "Mời khách"; không thấy cảm xúc của khách', (
    tester,
  ) async {
    final h = ClassroomHarness();
    await _enterRoom(tester, h);
    expect(find.text('Mời khách (mã QR)'), findsNothing);
    h.hub.emit('GuestReactionReceived', [
      {'name': 'Cô Lan', 'kind': 'understood'},
    ]);
    await pumpFrames(tester);
    expect(find.text('Cô Lan (khách): Đã hiểu'), findsNothing);
  });
}
