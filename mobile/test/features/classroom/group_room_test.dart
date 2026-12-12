import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/classroom_harness.dart';
import '../../support/pump_app.dart';

/// Phòng học lớp nhóm (Đợt 3, ADR 0023): 1 gia sư + 2 học viên — lưới video
/// có ô cho từng người, giơ tay của nhiều học viên, gia sư hạ tay đúng người,
/// tín hiệu WebRTC có đích `toUserId`.
Future<void> _enterRoom(WidgetTester tester, ClassroomHarness h) async {
  h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) =>
      method == 'JoinSession'
      ? {
          'sessionId': 's-1',
          'strokes': <Object?>[],
          'participants': [
            {'userId': classroomMeId, 'fullName': 'Nguyễn Minh Anh'},
            {'userId': 'lan', 'fullName': 'Trần Lan'},
            {'userId': 'minh', 'fullName': 'Lê Minh'},
          ],
        }
      : null;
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

Map<String, Object?> _reaction(String from, String kind, {String? target}) => {
  'sessionId': 's-1',
  'fromUserId': from,
  'kind': kind,
  'targetUserId': ?target,
};

void main() {
  testApp('gia sư: lưới video đủ người, nhiều học viên giơ tay, hạ đúng một', (
    tester,
  ) async {
    final h = ClassroomHarness(role: 'Tutor', group: true);
    await _enterRoom(tester, h);

    // Đợt 12: tên lớp chiếm trọn dòng tiêu đề, số người ở dòng phụ.
    expect(find.text('Ôn tập phương trình'), findsOneWidget);
    expect(find.textContaining('· 3 người ·'), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('^Trần Lan')), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('^Lê Minh')), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp('^Bạn')), findsOneWidget);
    // Đợt 6: ảnh đại diện lấy chữ đầu của TÊN (Nguyễn Minh Anh ⇒ "A"), không
    // phải chữ "B" của nhãn "Bạn"; người khác cũng theo tên (Trần Lan ⇒ "L").
    // Ô của mình chỉ hiện chữ khi tắt camera.
    await tester.tap(find.bySemanticsLabel('Tắt camera'));
    await pumpFrames(tester);
    expect(find.text('A'), findsOneWidget);
    expect(find.text('B'), findsNothing);
    expect(find.text('L'), findsOneWidget);
    expect(find.text('M'), findsOneWidget);

    h.hub
      ..emit('ReactionReceived', [_reaction('lan', 'raise_hand')])
      ..emit('ReactionReceived', [_reaction('minh', 'raise_hand')]);
    await pumpFrames(tester);
    expect(find.text('Trần Lan đang giơ tay'), findsOneWidget);
    expect(find.text('Lê Minh đang giơ tay'), findsOneWidget);
    expect(
      find.bySemanticsLabel(RegExp('Trần Lan, đang giơ tay')),
      findsOneWidget,
    );

    await tester.tap(find.text('Trần Lan đang giơ tay'));
    await pumpFrames(tester);
    final lowered = h.hub.invocations
        .where((i) => i.method == 'LowerHandOf')
        .single;
    expect(lowered.args, ['s-1', 'lan']);
    expect(find.text('Trần Lan đang giơ tay'), findsNothing);
    expect(find.text('Lê Minh đang giơ tay'), findsOneWidget);

    // Minh rời phòng ⇒ bỏ tay đang giơ, ô của Minh thành "Chưa vào lớp".
    h.hub.emit('PeerLeft', [
      {'sessionId': 's-1', 'userId': 'minh'},
    ]);
    await pumpFrames(tester);
    expect(find.text('Lê Minh đang giơ tay'), findsNothing);
    expect(
      find.bySemanticsLabel(RegExp('Lê Minh.*Chưa vào lớp')),
      findsOneWidget,
    );
  });

  testApp('tín hiệu WebRTC của lớp nhóm gửi kèm toUserId', (tester) async {
    final h = ClassroomHarness(role: 'Tutor', group: true);
    await _enterRoom(tester, h);
    h.port.onNegotiationNeeded?.call();
    await pumpFrames(tester);
    final signals = h.hub.invocations.where((i) => i.method == 'SendSignal');
    expect(signals, isNotEmpty);
    final payload = signals.first.args[1] as Map;
    expect(payload['toUserId'], anyOf('lan', 'minh'));
    expect(payload['type'], 'offer');
  });

  testApp('học viên lớp nhóm: ô gia sư đứng đầu có nhãn Gia sư', (
    tester,
  ) async {
    final h = ClassroomHarness(group: true);
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) =>
        method == 'JoinSession'
        ? {
            'sessionId': 's-1',
            'strokes': <Object?>[],
            'participants': [
              {'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
              {'userId': classroomMeId, 'fullName': 'Nguyễn Minh Anh'},
            ],
          }
        : null;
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

    expect(
      find.bySemanticsLabel(RegExp('^Nguyễn Thị Hoa, Gia sư')),
      findsOneWidget,
    );
    expect(
      find.bySemanticsLabel(RegExp('^Trần Lan.*Chưa vào lớp')),
      findsOneWidget,
    );
    // Học viên vẫn có "Em chưa hiểu" và thanh cảm xúc.
    expect(find.textContaining('Em chưa hiểu'), findsOneWidget);
    expect(find.bySemanticsLabel('Giơ tay'), findsOneWidget);
    expect(find.byType(GridView), findsNothing);
  });
}
