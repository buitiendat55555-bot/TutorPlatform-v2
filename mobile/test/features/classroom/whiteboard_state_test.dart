import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/whiteboard_state.dart';

Stroke stroke(String id, [StrokeTool tool = StrokeTool.pen]) => Stroke(
  id: id,
  tool: tool,
  color: '#1B1F23',
  width: 3,
  points: const [BoardPoint(0.1, 0.1), BoardPoint(0.2, 0.2)],
);

void main() {
  group('toạ độ', () {
    test('chuẩn hoá 0..1, làm tròn 4 chữ số, kẹp ngoài khung', () {
      final p = BoardPoint.fromLocal(100, 50, 300, 150);
      expect(p, const BoardPoint(0.3333, 0.3333));
      expect(BoardPoint.fromLocal(-10, 999, 300, 150), const BoardPoint(0, 1));
      expect(BoardPoint.fromLocal(1, 1, 0, 0), const BoardPoint(0, 0));
    });

    test('splitPoints cắt nét dài, đoạn sau nối từ điểm cuối đoạn trước', () {
      final pts = List.generate(5000, (i) => i);
      final parts = splitPoints(pts, 2000);
      expect(parts.every((p) => p.length <= 2000), isTrue);
      expect(parts[1].first, parts[0].last);
      expect(parts.last.last, 4999);
      expect(splitPoints([1, 2], 2000), [
        [1, 2],
      ]);
    });

    test('id nét hợp lệ theo hợp đồng và khác nhau', () {
      final re = RegExp(r'^[A-Za-z0-9_.:-]{1,64}$');
      final ids = {
        for (var i = 0; i < 100; i++)
          newStrokeId('3fa85f64-5717-4562-b3fc-2c963f66afa6'),
      };
      expect(ids.length, 100);
      expect(ids.every(re.hasMatch), isTrue);
    });
  });

  group('danh sách nét', () {
    test('reset bỏ trùng id; add bỏ trùng; remove; clear', () {
      final b = WhiteboardState(userId: 'u')
        ..reset([stroke('a'), stroke('a'), stroke('b')]);
      expect(b.strokeCount, 2);
      expect(b.add(stroke('b')), isFalse);
      expect(b.add(stroke('c')), isTrue);
      b.remove(['a', 'zzz']);
      expect(b.strokes.map((s) => s.id), ['b', 'c']);
      b.clear();
      expect(b.strokeCount, 0);
    });

    test('Stroke.tryParse giới hạn 2000 điểm và độ rộng 1..50', () {
      final many = Stroke.tryParse({
        'id': 'big',
        'tool': 'pen',
        'width': 999,
        'points': [
          for (var i = 0; i < 2500; i++) [0.1, 0.2],
        ],
      });
      expect(many!.points, hasLength(2000));
      expect(many.width, 50);
      final thin = Stroke.tryParse({
        'id': 'thin',
        'tool': 'pen',
        'width': -4,
        'points': [
          [0.1, 0.2],
        ],
      });
      expect(thin!.width, 1);
    });

    test('Stroke.tryParse từ JSON hub; sai định dạng ⇒ null', () {
      final s = Stroke.tryParse({
        'id': 'x',
        'tool': 'rect',
        'color': '#B42318',
        'width': 3,
        'points': [
          [0.1, 0.2],
          [0.5, 0.6],
        ],
        'text': null,
      });
      expect(s!.tool, StrokeTool.rect);
      expect(s.points.last, const BoardPoint(0.5, 0.6));
      expect(s.toJson()['points'], [
        [0.1, 0.2],
        [0.5, 0.6],
      ]);
      expect(
        Stroke.tryParse({'id': 'x', 'tool': 'laser', 'points': <Object?>[]}),
        isNull,
      );
      expect(Stroke.tryParse('rác'), isNull);
    });
  });

  group('vẽ', () {
    late List<Stroke> sent;
    late List<String> undone;
    late WhiteboardState board;

    setUp(() {
      sent = [];
      undone = [];
      board = WhiteboardState(
        userId: 'u1',
        onStroke: sent.add,
        onUndo: undone.add,
      );
    });

    test('bút: kéo nhiều điểm rồi nhấc ⇒ một nét được gửi', () {
      board
        ..pointerDown(const BoardPoint(0.1, 0.1))
        ..pointerMove(const BoardPoint(0.2, 0.2))
        ..pointerMove(const BoardPoint(0.3, 0.2))
        ..pointerUp();
      expect(sent.length, 1);
      expect(sent.single.points.length, 3);
      expect(sent.single.tool, StrokeTool.pen);
      expect(board.strokeCount, 1);
      expect(board.draft, isNull);
    });

    test('chạm một chấm vẫn là một nét', () {
      board
        ..pointerDown(const BoardPoint(0.4, 0.4))
        ..pointerUp();
      expect(sent.single.points.length, 1);
    });

    test('hình chữ nhật: 2 điểm [đầu, cuối]; kéo quá ngắn bị bỏ', () {
      board
        ..selectTool(StrokeTool.rect)
        ..pointerDown(const BoardPoint(0.1, 0.1))
        ..pointerMove(const BoardPoint(0.5, 0.4))
        ..pointerUp();
      expect(sent.single.points, const [
        BoardPoint(0.1, 0.1),
        BoardPoint(0.5, 0.4),
      ]);
      board
        ..pointerDown(const BoardPoint(0.1, 0.1))
        ..pointerMove(const BoardPoint(0.1005, 0.1))
        ..pointerUp();
      expect(sent.length, 1);
    });

    test('elip/đường thẳng/tẩy/highlighter dùng độ dày mặc định theo hợp đồng (1..50)', () {
      for (final t in StrokeTool.values) {
        expect(t.defaultWidth, inInclusiveRange(1, 50));
      }
    });

    test('chữ: cắt còn 500 ký tự, rỗng bị bỏ, có text', () {
      board
        ..placeText(const BoardPoint(0.2, 0.2), '   ')
        ..placeText(const BoardPoint(0.2, 0.2), 'a' * 800);
      expect(sent.single.text!.length, 500);
      expect(sent.single.tool, StrokeTool.text);
    });

    test('nét tự do dài hơn 2000 điểm bị cắt thành các nét <= 2000 điểm', () {
      board.pointerDown(const BoardPoint(0, 0));
      for (var i = 1; i <= 4500; i++) {
        board.pointerMove(BoardPoint((i % 1000) / 1000, 0.5));
      }
      board.pointerUp();
      expect(sent.length, greaterThanOrEqualTo(3));
      expect(sent.every((s) => s.points.length <= maxPointsPerStroke), isTrue);
      expect(sent.map((s) => s.id).toSet().length, sent.length);
    });

    test('nét dài được gửi từng đoạn theo thời gian (liveFlush)', () {
      fakeAsync((async) {
        final b =
            WhiteboardState(
                userId: 'u',
                onStroke: sent.add,
                now: () => async.getClock(DateTime.utc(2026)).now(),
              )
              ..pointerDown(const BoardPoint(0, 0))
              ..pointerMove(const BoardPoint(0.1, 0.1));
        expect(sent, isEmpty);
        async.elapse(const Duration(milliseconds: 450));
        b.pointerMove(const BoardPoint(0.2, 0.2));
        expect(sent.length, 1);
        b.pointerUp();
        // Phần thừa 1 điểm sau đoạn đã gửi bị bỏ.
        expect(sent.length, 1);
      });
    });

    test('undo gỡ cả nét (mọi đoạn) của mình, gửi từng id', () {
      board
        ..pointerDown(const BoardPoint(0.1, 0.1))
        ..pointerMove(const BoardPoint(0.2, 0.2))
        ..pointerUp()
        ..add(stroke('other'))
        ..undo();
      expect(undone, [sent.single.id]);
      expect(board.strokes.map((s) => s.id), ['other']);
      expect(board.canUndo, isFalse);
    });

    test('undo bỏ qua nét của mình đã bị xoá bởi đối phương', () {
      board
        ..pointerDown(const BoardPoint(0.1, 0.1))
        ..pointerMove(const BoardPoint(0.2, 0.2))
        ..pointerUp()
        ..remove([sent.single.id])
        ..undo();
      expect(undone, isEmpty);
    });
  });

  group('hàng đợi giới hạn 50 sự kiện/giây', () {
    test('gửi tối đa 50 trong 1 giây, phần thừa được hoãn chứ không bỏ', () {
      fakeAsync((async) {
        final out = <int>[];
        final q = RateLimitedQueue<int>(
          out.add,
          now: () => async.getClock(DateTime.utc(2026)).now(),
        );
        for (var i = 0; i < 120; i++) {
          q.push(i);
        }
        expect(out.length, 50);
        expect(q.size, 70);
        async.elapse(const Duration(milliseconds: 1001));
        expect(out.length, 100);
        async.elapse(const Duration(milliseconds: 1001));
        expect(out.length, 120);
        expect(out, List.generate(120, (i) => i));
        q.dispose();
      });
    });

    test('dispose huỷ phần còn chờ', () {
      fakeAsync((async) {
        final out = <int>[];
        final q =
            RateLimitedQueue<int>(
                out.add,
                maxPerSecond: 1,
                now: () => async.getClock(DateTime.utc(2026)).now(),
              )
              ..push(1)
              ..push(2)
              ..dispose();
        async.elapse(const Duration(seconds: 5));
        expect(out, [1]);
        q.push(3);
        expect(out, [1]);
      });
    });
  });
}
