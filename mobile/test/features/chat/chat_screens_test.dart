import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/gestures.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/chat/data/attachment_services.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';

import '../../support/fake_http.dart';
import '../../support/fake_hub.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

// PNG 1x1 hợp lệ.
final Uint8List _png = base64Decode(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQ'
  'DwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
);

class _FakePicker implements AttachmentPicker {
  new(this.result);

  PickedFile? result;

  @override
  Future<PickedFile?> pickFile() async => result;

  @override
  Future<PickedFile?> pickImage() async => result;
}

class _FakeSaver implements AttachmentSaver {
  final List<String> saved = [];

  @override
  Future<bool> save(String fileName, Uint8List bytes, String mimeType) async {
    saved.add(fileName);
    return true;
  }
}

Map<String, Object?> _attachmentJson({
  String id = 'a-1',
  String name = 'bai-tap.pdf',
  bool image = false,
  int size = 2048,
}) => {
  'id': id,
  'fileName': name,
  'contentType': image ? 'image/png' : 'application/pdf',
  'sizeBytes': size,
  'isImage': image,
};

TestBackend _backend({
  List<Map<String, Object?>>? conversations,
  List<Map<String, Object?>>? messages,
  Map<String, Object?>? Function(RequestOptions)? page,
  List<RequestOptions>? sent,
}) {
  final convs = conversations ?? [conversationJson()];
  final msgs =
      messages ??
      [
        messageJson(id: 'm-1', content: 'Chào em'),
        messageJson(
          id: 'm-2',
          senderId: testUserId,
          content: 'Dạ em chào cô',
          sentAt: '2030-01-07T10:01:00Z',
        ),
      ];
  return TestBackend(refreshToken: 'rt')
    ..refreshHandler = ((o) => jsonBody(authJson()))
    ..on('GET /api/conversations', (_) => jsonBody(paged(convs, pageSize: 50)))
    ..on('GET /api/conversations/c-1/messages', (o) {
      sent?.add(o);
      final custom = page?.call(o);
      return jsonBody(custom ?? messagePageJson(msgs.reversed.toList()));
    })
    ..on('POST /api/conversations/c-1/read', (_) => jsonBody({}))
    ..on('POST /api/conversations/c-1/messages', (o) {
      sent?.add(o);
      final body = o.data as Map;
      return jsonBody(
        messageJson(
          id: 'srv-1',
          senderId: testUserId,
          content: body['content'] as String?,
          clientMessageId: body['clientMessageId'] as String?,
          sentAt: '2030-01-07T11:00:00Z',
        ),
      );
    })
    ..on('GET /api/notifications', (_) => jsonBody(paged(const [])))
    ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 0}));
}

FakeHub _chatHub(TestBackend b) => b.hubs.of(HubName.chat);

Future<void> _type(WidgetTester tester, String text) async {
  await tester.enterText(find.byType(TextField), text);
  await tester.pump();
}

Future<void> _tapSend(WidgetTester tester) async {
  await tester.tap(find.byTooltip('Gửi'));
  await pumpFrames(tester);
}

/// Mở link đầu tiên trong cây (gọi recognizer như khi người dùng chạm).
void _tapLink(WidgetTester tester, String linkText) {
  for (final rich in tester.widgetList<RichText>(find.byType(RichText))) {
    void visit(InlineSpan span) {
      if (span is TextSpan) {
        if (span.text == linkText && span.recognizer is TapGestureRecognizer) {
          (span.recognizer! as TapGestureRecognizer).onTap!();
        }
        span.children?.forEach(visit);
      }
    }

    visit(rich.text);
  }
}

void main() {
  group('Danh sách hội thoại', () {
    testApp('hiện tên, xem trước "Bạn: ...", số chưa đọc', (tester) async {
      final backend = _backend(
        conversations: [
          conversationJson(
            unread: 3,
            lastMessage: {
              'id': 'm-9',
              'senderId': peerUserId,
              'type': 'Text',
              'preview': 'Cô gửi đề nhé',
              'sentAt': '2030-01-07T10:00:00Z',
            },
            lastMessageAt: '2030-01-07T10:00:00Z',
          ),
          conversationJson(
            id: 'c-2',
            name: 'Trần Văn Nam',
            lastMessage: {
              'id': 'm-8',
              'senderId': testUserId,
              'type': 'Text',
              'preview': 'Em cảm ơn thầy',
              'sentAt': '2030-01-06T10:00:00Z',
            },
            lastMessageAt: '2030-01-06T10:00:00Z',
          ),
        ],
      );
      await pumpApp(tester, backend: backend, location: '/tin-nhan');
      expect(find.text('Nguyễn Thị Hoa'), findsOneWidget);
      expect(find.text('Cô gửi đề nhé'), findsOneWidget);
      expect(find.text('Bạn: Em cảm ơn thầy'), findsOneWidget);
      expect(find.text('3'), findsOneWidget);
    });

    testApp('rỗng ⇒ gợi ý tìm gia sư; lỗi ⇒ Thử lại', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(conversations: const []),
        location: '/tin-nhan',
      );
      expect(find.text('Chưa có tin nhắn nào'), findsOneWidget);
      expect(find.text('Tìm gia sư'), findsOneWidget);
    });

    testApp('lỗi tải ⇒ ErrorState', (tester) async {
      final backend = _backend()
        ..on('GET /api/conversations', (_) => problemBody(500, title: 'boom'));
      await pumpApp(tester, backend: backend, location: '/tin-nhan');
      expect(find.text('Thử lại'), findsOneWidget);
    });

    testApp('MessageReceived đưa hội thoại lên đầu và tăng chưa đọc', (
      tester,
    ) async {
      final backend = _backend(
        conversations: [
          conversationJson(id: 'c-2', name: 'Trần Văn Nam'),
          conversationJson(),
        ],
      );
      await pumpApp(tester, backend: backend, location: '/tin-nhan');
      _chatHub(backend).emit('MessageReceived', [
        messageJson(
          id: 'm-5',
          content: 'Tin mới nè',
          sentAt: '2030-01-07T12:00:00Z',
        ),
      ]);
      await pumpFrames(tester);
      expect(find.text('Tin mới nè'), findsOneWidget);
      expect(find.text('1'), findsOneWidget);
      final first = tester.getTopLeft(find.text('Nguyễn Thị Hoa'));
      final second = tester.getTopLeft(find.text('Trần Văn Nam'));
      expect(first.dy, lessThan(second.dy));
    });

    testApp('hub chat chỉ mở ở tab Tin nhắn', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/');
      expect(backend.hubs.hubs.containsKey(HubName.chat), isFalse);
      // Đi tới tab Tin nhắn ⇒ hub mở.
      await tester.tap(find.text('Tin nhắn'));
      await pumpFrames(tester);
      expect(_chatHub(backend).state, HubLinkState.connected);
    });
  });

  group('Khung chat', () {
    testApp('hiện tin theo thứ tự, ngày, tin của mình bên phải', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      expect(find.text('Chào em'), findsOneWidget);
      expect(find.text('Dạ em chào cô'), findsOneWidget);
      final a = tester.getTopLeft(find.text('Chào em'));
      final b = tester.getTopLeft(find.text('Dạ em chào cô'));
      expect(a.dy, lessThan(b.dy));
      expect(b.dx, greaterThan(a.dx));
      expect(find.text('Nguyễn Thị Hoa'), findsOneWidget); // tiêu đề
    });

    testApp('nội dung giống HTML hiện nguyên là chữ', (tester) async {
      final backend = _backend(
        messages: [
          messageJson(id: 'm-1', content: '<img src=x onerror=alert(1)>'),
        ],
      );
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      expect(find.text('<img src=x onerror=alert(1)>'), findsOneWidget);
    });

    testApp('link: chỉ http/https bấm được, mở bằng url opener', (
      tester,
    ) async {
      final opened = <Uri>[];
      final backend = _backend(
        messages: [
          messageJson(
            id: 'm-1',
            content: 'Xem https://vidu.vn/bai ngay, hoặc javascript:alert(1)',
          ),
        ],
      );
      await pumpApp(
        tester,
        backend: backend,
        location: '/tin-nhan/c-1',
        extra: [
          urlOpenerProvider.overrideWithValue((uri) async {
            opened.add(uri);
            return true;
          }),
        ],
      );
      _tapLink(tester, 'https://vidu.vn/bai');
      await pumpFrames(tester);
      // Hỏi trước khi mở; huỷ thì không mở.
      expect(find.text('Mở liên kết tới vidu.vn?'), findsOneWidget);
      expect(opened, isEmpty);
      await tester.tap(find.text('Huỷ'));
      await pumpFrames(tester);
      expect(opened, isEmpty);
      _tapLink(tester, 'https://vidu.vn/bai');
      await pumpFrames(tester);
      await tester.tap(find.text('Mở'));
      await pumpFrames(tester);
      expect(opened.map((u) => u.toString()), ['https://vidu.vn/bai']);
      _tapLink(tester, 'javascript:alert(1)');
      expect(opened, hasLength(1));
    });

    testApp('link http: hộp thoại cảnh báo không mã hoá', (tester) async {
      final backend = _backend(
        messages: [messageJson(id: 'm-1', content: 'xem http://vidu.vn/a')],
      );
      await pumpApp(
        tester,
        backend: backend,
        location: '/tin-nhan/c-1',
        extra: [urlOpenerProvider.overrideWithValue((uri) async => true)],
      );
      _tapLink(tester, 'http://vidu.vn/a');
      await pumpFrames(tester);
      expect(find.textContaining('không được mã hoá'), findsOneWidget);
    });

    testApp('cuộn lên đầu ⇒ tải thêm bằng con trỏ before', (tester) async {
      final queries = <RequestOptions>[];
      final many = [
        for (var i = 0; i < 30; i++)
          messageJson(
            id: 'p2-${i.toString().padLeft(2, '0')}',
            content: 'Tin trang 1 số $i',
            sentAt: DateTime.utc(2030, 1, 7, 10, 30 + i % 30).toIso8601String(),
          ),
      ];
      final backend = _backend(
        sent: queries,
        page: (o) {
          if (o.queryParameters['before'] == null) {
            return messagePageJson(
              many.reversed.toList(),
              hasMore: true,
              nextBefore: 'cursor-1',
            );
          }
          return messagePageJson([
            messageJson(
              id: 'old-1',
              content: 'Tin cũ nhất',
              sentAt: '2030-01-06T09:00:00Z',
            ),
          ]);
        },
      );
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      await tester.drag(find.byType(ListView).first, const Offset(0, 4000));
      await pumpFrames(tester);
      await tester.drag(find.byType(ListView).first, const Offset(0, 4000));
      await pumpFrames(tester);
      final gets = queries.where((q) => q.method == 'GET').toList();
      expect(gets.length, 2);
      expect(gets.last.queryParameters['before'], 'cursor-1');
    });

    testApp(
      'gửi: hiện "đang gửi", thay bằng bản server, không trùng khi nhận lại',
      (tester) async {
        final backend = _backend();
        final completer = Completer<Object?>();
        await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
        final hub = _chatHub(backend)
          ..onInvoke = (method, args) =>
              method == 'SendMessage' ? completer.future : null;
        await _type(tester, 'Em hỏi bài 3 ạ');
        await _tapSend(tester);
        expect(find.text('Đang gửi…'), findsOneWidget);
        expect(find.text('Em hỏi bài 3 ạ'), findsOneWidget);

        final call = hub.invocations.firstWhere(
          (i) => i.method == 'SendMessage',
        );
        expect(call.args[0], 'c-1');
        final body = call.args[1] as Map;
        expect(body['type'], 'Text');
        expect(body['content'], 'Em hỏi bài 3 ạ');
        final clientId = body['clientMessageId'] as String;
        expect(clientId, isNotEmpty);
        expect(clientId.length, lessThanOrEqualTo(64));

        final server = messageJson(
          id: 'srv-1',
          senderId: testUserId,
          content: 'Em hỏi bài 3 ạ',
          clientMessageId: clientId,
          sentAt: '2030-01-07T11:00:00Z',
        );
        // Tin về qua hub TRƯỚC khi lời gọi trả kết quả.
        hub.emit('MessageReceived', [server]);
        await pumpFrames(tester);
        completer.complete(server);
        await pumpFrames(tester);
        expect(find.text('Em hỏi bài 3 ạ'), findsOneWidget);
        expect(find.text('Đang gửi…'), findsNothing);
      },
    );

    testApp('hub chưa nối ⇒ gửi qua REST dự phòng', (tester) async {
      final sent = <RequestOptions>[];
      final backend = _backend(sent: sent);
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      _chatHub(backend).state = HubLinkState.disconnected;
      await _type(tester, 'Gửi bằng REST');
      await _tapSend(tester);
      expect(sent.any((r) => r.method == 'POST'), isTrue);
      expect(find.text('Gửi bằng REST'), findsOneWidget);
      expect(find.text('Đang gửi…'), findsNothing);
    });

    testApp('chat.rate_limited ⇒ thông điệp; "Gửi lại" gửi được', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      var fail = true;
      final hub = _chatHub(backend)
        ..onInvoke = (method, args) {
          if (method != 'SendMessage') return null;
          if (fail) {
            throw Exception(
              'Lỗi gọi SendMessage. HubException: chat.rate_limited',
            );
          }
          final body = args[1] as Map;
          return messageJson(
            id: 'srv-2',
            senderId: testUserId,
            content: body['content'] as String?,
            clientMessageId: body['clientMessageId'] as String?,
            sentAt: '2030-01-07T11:00:00Z',
          );
        };
      await _type(tester, 'Nhanh quá');
      await _tapSend(tester);
      expect(find.textContaining('Bạn gửi quá nhanh'), findsOneWidget);
      expect(find.text('Gửi lại'), findsOneWidget);
      fail = false;
      await tester.tap(find.text('Gửi lại'));
      await pumpFrames(tester);
      expect(find.text('Gửi lại'), findsNothing);
      expect(find.text('Nhanh quá'), findsOneWidget);
      final ids = hub.invocations
          .where((i) => i.method == 'SendMessage')
          .map((i) => (i.args[1] as Map)['clientMessageId'])
          .toSet();
      expect(ids, hasLength(1)); // giữ nguyên clientMessageId khi gửi lại
    });

    testApp('hội thoại không tồn tại / không phải thành viên ⇒ NotFound', (
      tester,
    ) async {
      final backend = _backend()
        ..on(
          'GET /api/conversations/c-1/messages',
          (_) => problemBody(404, code: 'chat.conversation_not_found'),
        );
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      expect(find.text('Không tìm thấy cuộc trò chuyện'), findsOneWidget);
    });

    testApp('ConversationRead ⇒ "Đã xem"; TypingChanged ⇒ "đang nhập…"', (
      tester,
    ) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      final hub = _chatHub(backend);
      expect(find.text('Đã xem'), findsNothing);
      hub.emit('ConversationRead', [
        {
          'conversationId': 'c-1',
          'userId': peerUserId,
          'lastReadAt': '2030-01-07T10:05:00Z',
        },
      ]);
      await pumpFrames(tester);
      expect(find.textContaining('Đã xem'), findsOneWidget);

      hub.emit('TypingChanged', [
        {'conversationId': 'c-1', 'userId': peerUserId, 'isTyping': true},
      ]);
      await pumpFrames(tester);
      expect(find.text('Nguyễn Thị Hoa đang nhập…'), findsOneWidget);
      // Tin đến ⇒ tắt "đang nhập".
      hub.emit('MessageReceived', [
        messageJson(
          id: 'm-3',
          content: 'Xong rồi',
          sentAt: '2030-01-07T10:06:00Z',
        ),
      ]);
      await pumpFrames(tester);
      expect(find.text('Nguyễn Thị Hoa đang nhập…'), findsNothing);
      expect(find.text('Xong rồi'), findsOneWidget);
      // Sự kiện của chính mình bị bỏ qua.
      hub.emit('TypingChanged', [
        {'conversationId': 'c-1', 'userId': testUserId, 'isTyping': true},
      ]);
      await pumpFrames(tester);
      expect(find.text('Nguyễn Thị Hoa đang nhập…'), findsNothing);
    });

    testApp('"đang nhập" tự tắt sau 6 giây không có sự kiện', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      _chatHub(backend).emit('TypingChanged', [
        {'conversationId': 'c-1', 'userId': peerUserId, 'isTyping': true},
      ]);
      await pumpFrames(tester);
      expect(find.text('Nguyễn Thị Hoa đang nhập…'), findsOneWidget);
      await tester.pump(const Duration(seconds: 7));
      expect(find.text('Nguyễn Thị Hoa đang nhập…'), findsNothing);
    });

    testApp('gõ phím gửi Typing tối đa 1 lần/2 giây', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      final hub = _chatHub(backend);
      for (final text in ['a', 'ab', 'abc', 'abcd']) {
        await _type(tester, text);
      }
      final typing = hub.invocations
          .where((i) => i.method == 'Typing')
          .toList();
      expect(typing, hasLength(1));
      expect(typing.single.args, ['c-1', true]);
      await tester.pump(const Duration(seconds: 4));
      expect(hub.invocations.where((i) => i.method == 'Typing').last.args, [
        'c-1',
        false,
      ]);
    });

    testApp('đánh dấu đã đọc tới tin mới nhất của đối phương', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      final marks = _chatHub(backend).invocations
          .where((i) => i.method == 'MarkRead');
      expect(marks, hasLength(1));
      expect(marks.single.args, ['c-1', 'm-1']);
    });

    testApp('nối lại hub ⇒ tải lại lịch sử và hiện tin bị lỡ', (tester) async {
      final queries = <RequestOptions>[];
      var extra = false;
      final backend = _backend(
        sent: queries,
        page: (o) => messagePageJson([
          if (extra)
            messageJson(
              id: 'm-late',
              content: 'Tin bị lỡ',
              sentAt: '2030-01-07T10:30:00Z',
            ),
          messageJson(id: 'm-1', content: 'Chào em'),
        ]),
      );
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      expect(find.text('Tin bị lỡ'), findsNothing);
      extra = true;
      await tester.pump(const Duration(seconds: 5));
      _chatHub(backend)
        ..dropToReconnecting()
        ..reconnectSucceeded();
      await pumpFrames(tester);
      expect(find.text('Tin bị lỡ'), findsOneWidget);
      expect(queries.where((q) => q.method == 'GET'), hasLength(2));
    });

    testApp('dải "Đang kết nối lại…" khi hub rớt', (tester) async {
      final backend = _backend();
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      expect(find.text('Đang kết nối lại…'), findsNothing);
      await tester.pump(const Duration(seconds: 5));
      _chatHub(backend).dropToReconnecting();
      await pumpFrames(tester);
      expect(find.text('Đang kết nối lại…'), findsOneWidget);
    });
  });

  group('Đính kèm', () {
    PickedFile file(String name, int size, {Uint8List? bytes}) => PickedFile(
      name: name,
      size: size,
      read: () async => bytes ?? Uint8List(size.clamp(0, 64)),
    );

    Future<void> openAttach(WidgetTester tester, String item) async {
      await tester.tap(find.byTooltip('Đính kèm'));
      await tester.pumpAndSettle();
      await tester.tap(find.text(item));
      await pumpFrames(tester);
    }

    testApp('tệp quá 10 MB bị chặn phía client, không gọi upload', (
      tester,
    ) async {
      final uploads = <RequestOptions>[];
      final backend = _backend()
        ..on('POST /api/conversations/c-1/attachments', (o) {
          uploads.add(o);
          return jsonBody(_attachmentJson());
        });
      await pumpApp(
        tester,
        backend: backend,
        location: '/tin-nhan/c-1',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(file('lon.pdf', maxAttachmentBytes + 1)),
          ),
        ],
      );
      await openAttach(tester, 'Tệp');
      expect(find.text('Tệp vượt quá 10 MB.'), findsOneWidget);
      expect(uploads, isEmpty);
    });

    testApp('loại tệp lạ bị chặn', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(),
        location: '/tin-nhan/c-1',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(file('virus.exe', 100)),
          ),
        ],
      );
      await openAttach(tester, 'Tệp');
      expect(find.textContaining('Chỉ gửi được ảnh'), findsOneWidget);
    });

    testApp('chọn ảnh ⇒ tải lên ⇒ gửi tin Image kèm attachmentId', (
      tester,
    ) async {
      final uploads = <RequestOptions>[];
      final backend = _backend()
        ..on('POST /api/conversations/c-1/attachments', (o) {
          uploads.add(o);
          return jsonBody(
            _attachmentJson(id: 'a-77', name: 'anh.png', image: true),
          );
        });
      await pumpApp(
        tester,
        backend: backend,
        location: '/tin-nhan/c-1',
        extra: [
          attachmentPickerProvider.overrideWithValue(
            _FakePicker(file('anh.png', 1200)),
          ),
        ],
      );
      final hub = _chatHub(backend)
        ..onInvoke = (method, args) {
          if (method != 'SendMessage') return null;
          final body = args[1] as Map;
          return messageJson(
            id: 'srv-img',
            senderId: testUserId,
            type: 'Image',
            attachment: _attachmentJson(
              id: 'a-77',
              name: 'anh.png',
              image: true,
            ),
            clientMessageId: body['clientMessageId'] as String?,
            sentAt: '2030-01-07T11:00:00Z',
          );
        };
      await openAttach(tester, 'Ảnh');
      expect(find.textContaining('anh.png'), findsOneWidget);
      await _tapSend(tester);
      expect(uploads, hasLength(1));
      final send = hub.invocations.firstWhere((i) => i.method == 'SendMessage');
      final body = send.args[1] as Map;
      expect(body['type'], 'Image');
      expect(body['attachmentId'], 'a-77');
    });

    testApp('tải đính kèm bằng token, không đặt token lên URL', (tester) async {
      final downloads = <RequestOptions>[];
      final backend =
          _backend(
            messages: [
              messageJson(
                id: 'm-1',
                type: 'Image',
                attachment: _attachmentJson(
                  id: 'a-5',
                  name: 'bang.png',
                  image: true,
                ),
              ),
            ],
          )..on('GET /api/conversations/c-1/attachments/a-5', (o) {
            downloads.add(o);
            return ResponseBody.fromBytes(
              _png,
              200,
              headers: {
                Headers.contentTypeHeader: ['image/png'],
              },
            );
          });
      await pumpApp(tester, backend: backend, location: '/tin-nhan/c-1');
      await pumpFrames(tester);
      expect(downloads, hasLength(1));
      final req = downloads.single;
      expect(req.headers['Authorization'], 'Bearer access-1');
      expect(req.uri.toString(), isNot(contains('access_token')));
      expect(req.uri.toString(), isNot(contains('access-1')));
      expect(find.byType(Image), findsOneWidget);
    });

    testApp('tệp: hiện tên + dung lượng, Tải về lưu qua saver hệ thống', (
      tester,
    ) async {
      final saver = _FakeSaver();
      final backend =
          _backend(
            messages: [
              messageJson(
                id: 'm-1',
                type: 'File',
                attachment: _attachmentJson(
                  id: 'a-6',
                  name: 'de-thi.pdf',
                  size: 220 * 1024,
                ),
              ),
            ],
          )..on(
            'GET /api/conversations/c-1/attachments/a-6',
            (_) => ResponseBody.fromBytes(Uint8List(10), 200),
          );
      await pumpApp(
        tester,
        backend: backend,
        location: '/tin-nhan/c-1',
        extra: [attachmentSaverProvider.overrideWithValue(saver)],
      );
      expect(find.text('de-thi.pdf'), findsOneWidget);
      expect(find.text('220 KB'), findsOneWidget);
      await tester.tap(find.byTooltip('Tải về'));
      await pumpFrames(tester);
      expect(saver.saved, ['de-thi.pdf']);
    });
  });

  group('Nhắn tin từ hồ sơ gia sư và chi tiết lịch', () {
    testApp('hồ sơ gia sư: "Nhắn tin" mở hội thoại thật và vào khung chat', (
      tester,
    ) async {
      final started = <RequestOptions>[];
      final backend = _backend()
        ..on('GET /api/tutors/t-1', (_) => jsonBody(tutorDetailJson()))
        ..on('GET /api/tutors/t-1/reviews', (_) => jsonBody(paged(const [])))
        ..on('POST /api/conversations', (o) {
          started.add(o);
          return jsonBody(conversationJson());
        });
      await pumpApp(tester, backend: backend, location: '/gia-su/t-1');
      await tester.tap(find.text('Nhắn tin'));
      await pumpFrames(tester);
      expect((started.single.data! as Map)['tutorId'], 't-1');
      expect(find.text('Chào em'), findsOneWidget);
    });

    testApp('chi tiết lịch: nhắn gia sư (tutorId) hoặc học viên (studentId)', (
      tester,
    ) async {
      for (final asStudent in [true, false]) {
        final started = <RequestOptions>[];
        final backend = _backend()
          ..on(
            'GET /api/bookings/b-1',
            (_) => jsonBody(
              bookingJson(status: 'Confirmed')
                ..['studentId'] = asStudent ? testUserId : 'u-other',
            ),
          )
          ..on('POST /api/conversations', (o) {
            started.add(o);
            return jsonBody(conversationJson());
          });
        await pumpApp(tester, backend: backend, location: '/bookings/b-1');
        expect(
          find.text(asStudent ? 'Nhắn tin' : 'Nhắn tin cho học viên'),
          findsOneWidget,
        );
        await tester.tap(
          find.text(asStudent ? 'Nhắn tin' : 'Nhắn tin cho học viên'),
        );
        await pumpFrames(tester);
        final body = started.single.data! as Map;
        if (asStudent) {
          expect(body['tutorId'], 't-1');
          expect(body['studentId'], isNull);
        } else {
          expect(body['studentId'], 'u-other');
          expect(body['tutorId'], isNull);
        }
        await tester.pumpWidget(const SizedBox.shrink());
        await pumpFrames(tester, 2);
      }
    });

    testApp('khách bấm "Nhắn tin" ở hồ sơ ⇒ đến đăng nhập, không gọi API', (
      tester,
    ) async {
      final started = <RequestOptions>[];
      final backend = TestBackend()
        ..on('GET /api/tutors/t-1', (_) => jsonBody(tutorDetailJson()))
        ..on('GET /api/tutors/t-1/reviews', (_) => jsonBody(paged(const [])))
        ..on('POST /api/conversations', (o) {
          started.add(o);
          return jsonBody(conversationJson());
        });
      await pumpApp(tester, backend: backend, location: '/gia-su/t-1');
      await tester.tap(find.text('Nhắn tin'));
      await pumpFrames(tester);
      expect(started, isEmpty);
      expect(find.text('Đăng nhập'), findsWidgets);
    });
  });
}
