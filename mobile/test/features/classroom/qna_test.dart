import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/qna.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/guest_invite_sheet.dart';

import '../../support/classroom_harness.dart';
import '../../support/pump_app.dart';

/// Đợt 17: hỏi đáp ẩn danh kiểu Slido trong phòng học.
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

Map<String, Object?> _q(
  String id,
  String text, {
  int likes = 0,
  bool answered = false,
  bool fromGuest = false,
}) => {
  'id': id,
  'text': text,
  'likes': likes,
  'answered': answered,
  'fromGuest': fromGuest,
  'createdAt': DateTime.utc(2030).toIso8601String(),
};

Map<String, Object?> _qna(List<Map<String, Object?>> questions) => {
  'sessionId': 's-1',
  'questions': questions,
};

void main() {
  test('chuẩn hoá câu hỏi như backend, đọc danh sách, link trình chiếu', () {
    expect(normalizeQnaText('  Vì sao   Δ < 0? '), 'Vì sao Δ < 0?');
    expect(normalizeQnaText('ab'), isNull);
    expect(normalizeQnaText('a' * 201), isNull);
    expect(normalizeQnaText('Câu​hỏi'), isNull);
    final list = parseQnaQuestions(
      _qna([
        _q('a', 'Một?', likes: 2, fromGuest: true),
        {'id': 1},
      ]),
    )!;
    expect(list.single.likes, 2);
    expect(list.single.fromGuest, isTrue);
    expect(parseQnaQuestions('x'), isNull);
    expect(
      presentUrl('http://192.168.1.8:5174/khach/482913'),
      'http://192.168.1.8:5174/trinh-chieu/482913',
    );
  });

  testApp('học viên gửi câu hỏi ẩn danh, thả tim, thấy đã trả lời', (
    tester,
  ) async {
    final h = ClassroomHarness();
    var state = _qna([_q('q1', 'Vì sao Δ < 0 thì vô nghiệm?', likes: 2)]);
    var liked = <String>[];
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) {
      switch (method) {
        case 'GetQna':
          return {'qna': state, 'liked': liked};
        case 'AskQuestion':
          state = _qna([
            _q('q1', 'Vì sao Δ < 0 thì vô nghiệm?', likes: 2),
            _q('q2', args[1] as String),
          ]);
          return state;
        case 'LikeQuestion':
          liked = ['q1'];
          state = _qna([_q('q1', 'Vì sao Δ < 0 thì vô nghiệm?', likes: 3)]);
          return {'qna': state, 'liked': liked};
      }
      return null;
    };
    await _enterRoom(tester, h);

    // Nút Hỏi đáp trên thanh trên có huy hiệu số câu chưa trả lời.
    final button = find.byTooltip('Hỏi đáp, 1 câu chưa trả lời');
    expect(button, findsOneWidget);
    await tester.tap(button);
    await pumpFrames(tester);
    expect(find.text('Hỏi đáp ẩn danh'), findsOneWidget);
    expect(find.text('Vì sao Δ < 0 thì vô nghiệm?'), findsOneWidget);

    // Quá ngắn ⇒ báo lỗi, không gửi.
    await tester.enterText(find.byType(TextField), 'ab');
    await tester.tap(find.byTooltip('Gửi câu hỏi'));
    await pumpFrames(tester);
    expect(find.text('Câu hỏi cần từ 3 đến 200 ký tự.'), findsOneWidget);
    expect(h.hub.invocations.where((i) => i.method == 'AskQuestion'), isEmpty);

    await tester.enterText(
      find.byType(TextField),
      '  Công thức   nghiệm kép? ',
    );
    await tester.tap(find.byTooltip('Gửi câu hỏi'));
    await pumpFrames(tester);
    final ask = h.hub.invocations.lastWhere((i) => i.method == 'AskQuestion');
    expect(ask.args, ['s-1', 'Công thức nghiệm kép?']);
    expect(find.text('Công thức nghiệm kép?'), findsOneWidget);
    expect(find.text('Đã gửi câu hỏi ẩn danh'), findsOneWidget);

    await tester.tap(find.bySemanticsLabel('Thả tim, đang có 2 tim'));
    await pumpFrames(tester);
    final like = h.hub.invocations.lastWhere((i) => i.method == 'LikeQuestion');
    expect(like.args, ['s-1', 'q1', true]);
    expect(find.bySemanticsLabel('Bỏ tim, đang có 3 tim'), findsOneWidget);

    // Gia sư đánh dấu ⇒ sự kiện tới, hiện "Đã trả lời".
    h.hub.emit('QnaChanged', [
      _qna([_q('q1', 'Vì sao Δ < 0 thì vô nghiệm?', likes: 3, answered: true)]),
    ]);
    await pumpFrames(tester);
    expect(find.text('Đã trả lời'), findsOneWidget);
  });

  testApp('lỗi gửi quá nhanh hiện câu tiếng Việt; giữ chữ đã nhập', (
    tester,
  ) async {
    final h = ClassroomHarness();
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) {
      if (method == 'AskQuestion') {
        throw Exception('HubException: classroom.qna_too_fast');
      }
      return method == 'GetQna' ? {'qna': _qna([]), 'liked': <String>[]} : null;
    };
    await _enterRoom(tester, h);
    await tester.tap(find.byTooltip('Hỏi đáp, 0 câu chưa trả lời'));
    await pumpFrames(tester);
    expect(find.text('Chưa có câu nào. Em hỏi trước nhé!'), findsOneWidget);
    await tester.enterText(find.byType(TextField), 'Câu thứ hai?');
    await tester.tap(find.byTooltip('Gửi câu hỏi'));
    await pumpFrames(tester);
    expect(find.text('Đợi vài giây rồi gửi câu hỏi tiếp nhé.'), findsOneWidget);
    expect(find.text('Câu thứ hai?'), findsOneWidget);
  });

  testApp('gia sư không có ô hỏi; đánh dấu đã trả lời và ẩn câu hỏi', (
    tester,
  ) async {
    final h = ClassroomHarness(role: 'Tutor');
    var state = _qna([
      _q('q1', 'Câu của khách?', likes: 4, fromGuest: true),
      _q('q2', 'Câu không phù hợp'),
    ]);
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) {
      if (method == 'GetQna') return {'qna': state, 'liked': <String>[]};
      if (method == 'ModerateQuestion') {
        final id = args[1] as String;
        final action = args[2] as String;
        return state = _qna([
          if (!(id == 'q2' && action == 'hidden'))
            _q('q2', 'Câu không phù hợp'),
          _q(
            'q1',
            'Câu của khách?',
            likes: 4,
            fromGuest: true,
            answered: id == 'q1' && action == 'answered',
          ),
        ]);
      }
      return null;
    };
    await _enterRoom(tester, h);
    await tester.tap(find.byTooltip('Hỏi đáp, 2 câu chưa trả lời'));
    await pumpFrames(tester);
    expect(find.byType(TextField), findsNothing);
    expect(find.text('khách'), findsOneWidget);

    await tester.tap(find.byTooltip('Đánh dấu đã trả lời').first);
    await pumpFrames(tester);
    final mod = h.hub.invocations.lastWhere(
      (i) => i.method == 'ModerateQuestion',
    );
    expect(mod.args, ['s-1', 'q1', 'answered']);
    expect(find.text('Đã trả lời'), findsOneWidget);
    expect(find.byTooltip('Bỏ đánh dấu đã trả lời'), findsOneWidget);

    await tester.tap(find.byTooltip('Ẩn câu hỏi').first);
    await pumpFrames(tester);
    expect(find.text('Câu không phù hợp'), findsNothing);
  });
}
