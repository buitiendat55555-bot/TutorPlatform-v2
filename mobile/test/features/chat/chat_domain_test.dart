import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';
import 'package:tutorplatform/features/chat/domain/linkify.dart';
import 'package:tutorplatform/features/chat/domain/pending.dart';
import 'package:tutorplatform/features/chat/domain/typing_notifier.dart';
import 'package:tutorplatform/features/chat/presentation/chat_thread_controller.dart';

import '../../support/fixtures.dart';

ChatMessage _msg(
  String id, {
  String sender = 'me',
  String? content,
  String at = '2030-01-07T10:00:00Z',
  String? clientId,
}) => ChatMessage.fromJson(
  messageJson(
    id: id,
    senderId: sender,
    content: content,
    sentAt: at,
    clientMessageId: clientId,
  ),
);

PendingMessage _pending(
  String clientId, {
  String? content,
  PendingStatus status = PendingStatus.failed,
  DateTime? at,
}) => PendingMessage(
  clientMessageId: clientId,
  type: MessageType.text,
  content: content,
  sentAt: at ?? DateTime.utc(2030, 1, 7, 10),
  status: status,
);

void main() {
  group('linkify', () {
    test('chỉ http/https thành link; dấu câu cuối trả về phần chữ', () {
      final out = linkify('Xem https://vidu.vn/a?b=1. và http://x.vn, ok');
      final links = out.whereType<LinkSegment>().toList();
      expect(links.map((l) => l.text), [
        'https://vidu.vn/a?b=1',
        'http://x.vn',
      ]);
      expect(links.first.uri.scheme, 'https');
      expect(
        out.map((s) => s.text).join(),
        'Xem https://vidu.vn/a?b=1. và http://x.vn, ok',
      );
    });

    test('javascript:, data:, file: không bao giờ thành link', () {
      for (final bad in [
        'javascript:alert(1)',
        'data:text/html,<script>1</script>',
        'file:///etc/passwd',
        'ftp://x.vn',
      ]) {
        expect(linkify(bad).whereType<LinkSegment>(), isEmpty, reason: bad);
      }
      expect(safeHttpUri('javascript:alert(1)'), isNull);
      expect(safeHttpUri('https://'), isNull);
      expect(safeHttpUri('https://ok.vn'), isNotNull);
    });

    test('chuỗi giống HTML vẫn là chữ thường', () {
      final out = linkify('<img src=x onerror=alert(1)>');
      expect(out, hasLength(1));
      expect(out.single, isA<PlainSegment>());
    });
  });

  group('typing throttle', () {
    test('tối đa 1 sự kiện "đang gõ"/2 giây; ngừng gõ 3 giây ⇒ false', () {
      fakeAsync((async) {
        final sent = <bool>[];
        var now = DateTime.utc(2030);
        final t = TypingNotifier(
          ({required isTyping}) => sent.add(isTyping),
          clock: () => now,
        )..input(); // gửi true
        now = now.add(const Duration(milliseconds: 500));
        t.input(); // bỏ
        now = now.add(const Duration(milliseconds: 500));
        t.input(); // bỏ
        expect(sent, [true]);
        now = now.add(const Duration(seconds: 2));
        t.input(); // đủ 2 giây ⇒ gửi lại
        expect(sent, [true, true]);
        async.elapse(const Duration(seconds: 3));
        expect(sent, [true, true, false]);
        t.dispose();
      });
    });

    test('stop() gửi "ngừng gõ" ngay một lần', () {
      fakeAsync((async) {
        final sent = <bool>[];
        final t = TypingNotifier(({required isTyping}) => sent.add(isTyping))
          ..input()
          ..stop()
          ..stop();
        expect(sent, [true, false]);
        t.dispose();
      });
    });
  });

  group('đính kèm phía client', () {
    test('loại và dung lượng', () {
      expect(validateAttachment('a.png', 1000), isNull);
      expect(validateAttachment('b.PDF', 1000), isNull);
      expect(validateAttachment('c.exe', 1000), AttachmentProblem.type);
      expect(validateAttachment('d.jpg', 0), AttachmentProblem.empty);
      expect(
        validateAttachment('e.jpg', maxAttachmentBytes + 1),
        AttachmentProblem.tooLarge,
      );
      expect(validateAttachment('f.jpg', maxAttachmentBytes), isNull);
    });

    test('ảnh ⇒ Image, còn lại ⇒ File', () {
      expect(attachmentMessageType('x.webp'), MessageType.image);
      expect(attachmentMessageType('x.docx'), MessageType.file);
    });

    test('formatBytes', () {
      expect(formatBytes(512), '512 B');
      expect(formatBytes(2048), '2 KB');
      expect(formatBytes(5 * 1024 * 1024), '5.0 MB');
    });
  });

  group('visiblePending', () {
    test('ẩn tin chờ đã có bản server theo clientMessageId', () {
      final confirmed = [_msg('m1', clientId: 'c1', content: 'xin chào')];
      final out = visiblePending(
        [_pending('c1', content: 'xin chào', status: PendingStatus.sending)],
        confirmed,
        'me',
      );
      expect(out, isEmpty);
    });

    test(
      'tin lỗi mà lịch sử đã có bản của mình, cùng nội dung ±60 giây ⇒ ẩn',
      () {
        final confirmed = [
          _msg('m1', content: 'xin chào', at: '2030-01-07T10:00:30Z'),
        ];
        expect(
          visiblePending(
            [_pending('c1', content: 'xin chào')],
            confirmed,
            'me',
          ),
          isEmpty,
        );
      },
    );

    test(
      'mỗi tin server chỉ ghép một tin chờ; khác người/nội dung/quá giờ ⇒ giữ',
      () {
        final confirmed = [
          _msg('m1', content: 'a', at: '2030-01-07T10:00:10Z'),
        ];
        final out = visiblePending(
          [
            _pending('c1', content: 'a'),
            _pending('c2', content: 'a'),
            _pending('c3', content: 'b'),
          ],
          confirmed,
          'me',
        );
        expect(out.map((p) => p.clientMessageId), ['c2', 'c3']);

        expect(
          visiblePending(
            [_pending('c1', content: 'a')],
            [_msg('m2', sender: 'peer', content: 'a')],
            'me',
          ),
          hasLength(1),
        );
        expect(
          visiblePending(
            [_pending('c1', content: 'a')],
            [_msg('m3', content: 'a', at: '2030-01-07T10:05:00Z')],
            'me',
          ),
          hasLength(1),
        );
      },
    );

    test('tin đang gửi (chưa lỗi) luôn hiện', () {
      expect(
        visiblePending(
          [_pending('c1', content: 'a', status: PendingStatus.sending)],
          [_msg('m1', content: 'a')],
          'me',
        ),
        hasLength(1),
      );
    });
  });

  group('mergeMessages', () {
    test('bỏ trùng id và sắp theo (sentAt, id) kể cả tin commit muộn', () {
      final merged = mergeMessages(
        [
          _msg('b', at: '2030-01-07T10:00:05Z'),
          _msg('d', at: '2030-01-07T10:00:09Z'),
        ],
        [
          _msg('b', at: '2030-01-07T10:00:05Z'),
          _msg('c', at: '2030-01-07T10:00:07Z'),
          _msg('a', at: '2030-01-07T10:00:01Z'),
        ],
      );
      expect(merged.map((m) => m.id), ['a', 'b', 'c', 'd']);
    });
  });
}
