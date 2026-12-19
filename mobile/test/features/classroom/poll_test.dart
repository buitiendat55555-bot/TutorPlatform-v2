import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/poll.dart';

import '../../support/classroom_harness.dart';
import '../../support/pump_app.dart';

/// Đợt 17: bình chọn nhanh trong phòng học.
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

Map<String, Object?> _poll(
  List<int> votes, {
  String id = 'p1',
  String question = 'x² + 1 = 0 có mấy nghiệm?',
  List<String> options = const ['0', '1', '2'],
  bool closed = false,
}) => {
  'sessionId': 's-1',
  'pollId': id,
  'question': question,
  'options': [
    for (var i = 0; i < options.length; i++)
      {
        'index': i,
        'text': options[i],
        'votes': i < votes.length ? votes[i] : 0,
      },
  ],
  'totalVotes': votes.fold<int>(0, (a, b) => a + b),
  'closed': closed,
  'createdAt': DateTime.utc(2030).toIso8601String(),
};

Map<String, Object?> _state(Map<String, Object?>? poll, [int? mine]) => {
  'sessionId': 's-1',
  'poll': poll,
  'myVote': mine,
};

void main() {
  test('đọc PollDto, phần trăm, chuẩn hoá như backend', () {
    final poll = ClassPoll.tryParse(_poll([3, 1, 0]))!;
    expect(poll.options.map((o) => o.percentOf(poll.totalVotes)), [75, 25, 0]);
    expect(const PollOption(index: 0, text: 'a', votes: 0).percentOf(0), 0);
    expect(ClassPoll.tryParse({'pollId': 'x'}), isNull);
    expect(ClassPoll.tryParse('x'), isNull);

    final n = normalizePoll('  Hiểu   bài chưa? ', [' Rồi ', '', 'Chưa  hẳn'])!;
    expect(n.question, 'Hiểu bài chưa?');
    expect(n.options, ['Rồi', 'Chưa hẳn']);
    expect(normalizePoll('ab', ['A', 'B']), isNull);
    expect(normalizePoll('Hiểu chưa?', ['Rồi']), isNull);
    expect(normalizePoll('Hiểu chưa?', ['Rồi', 'RỒI']), isNull);
    expect(normalizePoll('Hiểu chưa?', ['A', 'B', 'C', 'D', 'E']), isNull);
    expect(normalizePoll('Hiểu chưa?', ['A', 'b' * 61]), isNull);
  });

  testApp('học viên: nút chỉ hiện khi có bình chọn, chọn rồi đổi ý, '
      'kết quả cập nhật, đóng thì không chọn được', (tester) async {
    final h = ClassroomHarness();
    var poll = _state(null);
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) {
      switch (method) {
        case 'GetPoll':
          return poll;
        case 'VotePoll':
          final i = args[2] as int;
          return poll = _state(
            _poll([if (i == 0) 2 else 1, if (i == 1) 1 else 0]),
            i,
          );
      }
      return null;
    };
    await _enterRoom(tester, h);
    expect(find.byTooltip('Bình chọn'), findsNothing);
    expect(find.byTooltip('Bình chọn, có câu chờ em chọn'), findsNothing);

    // Gia sư mở bình chọn ⇒ nút có chấm "chờ em chọn".
    poll = _state(_poll([1]));
    h.hub.emit('PollChanged', [
      _poll([1]),
    ]);
    await pumpFrames(tester);
    await tester.tap(find.byTooltip('Bình chọn, có câu chờ em chọn'));
    await pumpFrames(tester);
    expect(find.text('x² + 1 = 0 có mấy nghiệm?'), findsOneWidget);

    await tester.tap(find.bySemanticsLabel(RegExp(r'^Chọn 1\.')));
    await pumpFrames(tester);
    final vote = h.hub.invocations.lastWhere((i) => i.method == 'VotePoll');
    expect(vote.args, ['s-1', 'p1', 1]);
    expect(
      find.bySemanticsLabel(RegExp('1: 50%, 1 lượt chọn')),
      findsOneWidget,
    );

    await tester.tap(find.bySemanticsLabel(RegExp(r'^Chọn 0\.')));
    await pumpFrames(tester);
    expect(
      find.bySemanticsLabel(RegExp('0: 100%, 2 lượt chọn')),
      findsOneWidget,
    );

    // Người khác chọn ⇒ cập nhật trực tiếp.
    h.hub.emit('PollChanged', [
      _poll([2, 2]),
    ]);
    await pumpFrames(tester);
    expect(find.text('4 lượt chọn'), findsOneWidget);

    h.hub.emit('PollChanged', [
      _poll([2, 2], closed: true),
    ]);
    await pumpFrames(tester);
    expect(find.text('Đã đóng'), findsOneWidget);
    expect(find.bySemanticsLabel(RegExp(r'^Chọn \d+\. ')), findsNothing);
    await tester.tap(find.bySemanticsLabel(RegExp('^0: 50%')));
    await pumpFrames(tester);
    expect(
      h.hub.invocations.where((i) => i.method == 'VotePoll'),
      hasLength(2),
    );
  });

  testApp('gia sư: soạn từ menu Công cụ lớp, chặn đề sai, mở, đóng, '
      'bình chọn mới', (tester) async {
    final h = ClassroomHarness(role: 'Tutor');
    Map<String, Object?>? current;
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) {
      switch (method) {
        case 'GetPoll':
          return _state(current);
        case 'StartPoll':
          final options = (args[2] as List).cast<String>();
          current = _poll([], question: args[1] as String, options: options);
          return _state(current);
        case 'ClosePoll':
          current = _poll(
            [],
            question: 'Hiểu bài chưa?',
            options: const ['Rồi', 'Chưa'],
            closed: true,
          );
          return _state(current);
      }
      return null;
    };
    await _enterRoom(tester, h);
    await openClassTool(tester, 'Bình chọn nhanh');
    await pumpFrames(tester);

    // Một lựa chọn trống ⇒ chưa đủ 2 ⇒ báo lỗi, không gọi hub.
    await tester.enterText(
      find.widgetWithText(TextField, 'Câu hỏi'),
      'Hiểu bài chưa?',
    );
    await tester.enterText(find.widgetWithText(TextField, 'Lựa chọn 1'), 'Rồi');
    await tester.tap(find.text('Mở bình chọn'));
    await pumpFrames(tester);
    expect(
      find.text('Cần câu hỏi 3–120 ký tự và 2–4 lựa chọn khác nhau.'),
      findsOneWidget,
    );
    expect(h.hub.invocations.where((i) => i.method == 'StartPoll'), isEmpty);

    await tester.tap(find.text('Thêm lựa chọn'));
    await pumpFrames(tester);
    expect(find.widgetWithText(TextField, 'Lựa chọn 3'), findsOneWidget);
    await tester.tap(find.byTooltip('Bỏ lựa chọn 3'));
    await pumpFrames(tester);
    await tester.enterText(
      find.widgetWithText(TextField, 'Lựa chọn 2'),
      ' Chưa ',
    );
    await tester.tap(find.text('Mở bình chọn'));
    await pumpFrames(tester);
    final start = h.hub.invocations.lastWhere((i) => i.method == 'StartPoll');
    expect(start.args, [
      's-1',
      'Hiểu bài chưa?',
      ['Rồi', 'Chưa'],
    ]);
    expect(find.text('0 lượt chọn'), findsOneWidget);
    // Gia sư không bình chọn: hàng lựa chọn không bấm được.
    expect(find.bySemanticsLabel(RegExp(r'^Chọn \d+\. ')), findsNothing);

    await tester.tap(find.text('Đóng bình chọn'));
    await pumpFrames(tester);
    expect(
      h.hub.invocations.where((i) => i.method == 'ClosePoll'),
      hasLength(1),
    );
    expect(find.text('Đã đóng'), findsOneWidget);

    await tester.tap(find.text('Bình chọn mới'));
    await pumpFrames(tester);
    expect(find.text('Mở bình chọn'), findsOneWidget);
  });
}
