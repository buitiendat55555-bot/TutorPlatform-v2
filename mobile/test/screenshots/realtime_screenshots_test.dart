@Tags(['screenshots'])
library;

import 'dart:async';
import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh Thông báo, danh sách hội thoại, khung chat (390x844, sáng + tối).
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens test/screenshots
const _out = '../../../docs/screenshots/phase-6';

final Uint8List _png = base64Decode(
  'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQ'
  'DwAEhQGAhKmMIQAAAABJRU5ErkJggg==',
);

TestBackend _backend() => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on(
    'GET /api/notifications',
    (_) => jsonBody(
      paged([
        notificationJson(
          type: 'NewMessage',
          title: 'Có 3 tin nhắn mới từ Nguyễn Thị Hoa',
          body: 'Cô gửi đề ôn tập nhé, em làm trước bài 1 đến 3.',
          data: {'conversationId': 'c-1', 'count': 3},
          createdAt: '2030-01-07T09:42:00Z',
        ),
        notificationJson(
          id: 'n-2',
          type: 'BookingConfirmed',
          title: 'Lịch học đã được xác nhận',
          body: 'Gia sư Hoa đã xác nhận buổi Toán thứ Hai 07/01 lúc 19:00.',
          createdAt: '2030-01-07T08:00:00Z',
        ),
        notificationJson(
          id: 'n-3',
          type: 'PayoutReleased',
          title: 'Đã giải ngân 225.000 ₫',
          body: 'Buổi học Vật lý đã hoàn thành, tiền đã vào ví gia sư.',
          createdAt: '2030-01-06T18:00:00Z',
          read: true,
        ),
        notificationJson(
          id: 'n-4',
          type: 'SessionReminder',
          title: 'Sắp đến giờ học',
          body: 'Buổi Tiếng Anh với Lê Thu Hà bắt đầu sau 15 phút.',
          createdAt: '2030-01-05T11:45:00Z',
          read: true,
        ),
      ], pageSize: 20),
    ),
  )
  ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 2}))
  ..on(
    'GET /api/conversations',
    (_) => jsonBody(
      paged([
        conversationJson(
          unread: 3,
          lastMessage: {
            'id': 'm-9',
            'senderId': peerUserId,
            'type': 'Text',
            'preview': 'Cô gửi đề ôn tập nhé, em làm trước bài 1 đến 3.',
            'sentAt': '2030-01-07T09:42:00Z',
          },
          lastMessageAt: '2030-01-07T09:42:00Z',
        ),
        conversationJson(
          id: 'c-2',
          name: 'Trần Văn Nam',
          lastMessage: {
            'id': 'm-8',
            'senderId': testUserId,
            'type': 'Text',
            'preview': 'Em cảm ơn thầy ạ',
            'sentAt': '2030-01-06T20:10:00Z',
          },
          lastMessageAt: '2030-01-06T20:10:00Z',
        ),
        conversationJson(
          id: 'c-3',
          name: 'Lê Thu Hà',
          lastMessage: {
            'id': 'm-7',
            'senderId': peerUserId,
            'type': 'File',
            'preview': null,
            'sentAt': '2030-01-04T15:30:00Z',
          },
          lastMessageAt: '2030-01-04T15:30:00Z',
        ),
      ], pageSize: 50),
    ),
  )
  ..on('POST /api/conversations/c-1/read', (_) => jsonBody({}))
  ..on(
    'GET /api/conversations/c-1/messages',
    (_) => jsonBody(
      messagePageJson([
        messageJson(
          id: 'm-5',
          senderId: testUserId,
          content: 'Em gửi lại bài hôm qua, cô xem giúp em với ạ.',
          sentAt: '2030-01-07T09:40:00Z',
        ),
        messageJson(
          id: 'm-4',
          senderId: testUserId,
          type: 'Image',
          attachment: {
            'id': 'a-1',
            'fileName': 'bai-1.png',
            'contentType': 'image/png',
            'sizeBytes': 1200,
            'isImage': true,
          },
          sentAt: '2030-01-07T09:39:00Z',
        ),
        messageJson(
          id: 'm-3',
          type: 'File',
          content:
              'Cô gửi đề ôn tập nhé, tham khảo thêm https://vidu.vn/on-tap',
          attachment: {
            'id': 'a-2',
            'fileName': 'de-on-tap-chuong-2.pdf',
            'contentType': 'application/pdf',
            'sizeBytes': 225280,
            'isImage': false,
          },
          sentAt: '2030-01-07T09:38:00Z',
        ),
        messageJson(
          id: 'm-2',
          content: 'Chào em, tuần này mình ôn chương 2 nhé.',
          sentAt: '2030-01-06T20:00:00Z',
        ),
        messageJson(
          id: 'm-1',
          senderId: testUserId,
          content: 'Dạ em chào cô ạ.',
          sentAt: '2030-01-06T19:58:00Z',
        ),
      ]),
    ),
  )
  ..on(
    'GET /api/conversations/c-1/attachments/a-1',
    (_) => ResponseBody.fromBytes(
      _png,
      200,
      headers: {
        Headers.contentTypeHeader: ['image/png'],
      },
    ),
  );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<TestBackend> open(WidgetTester tester, String location) async {
      final backend = _backend();
      await pumpApp(
        tester,
        backend: backend,
        location: location,
        brightness: brightness,
      );
      return backend;
    }

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    testApp('thong-bao $suffix', (tester) async {
      await open(tester, '/thong-bao');
      await shot('thong-bao');
    });

    testApp('tin-nhan $suffix', (tester) async {
      await open(tester, '/tin-nhan');
      await shot('tin-nhan');
    });

    testApp('khung-chat $suffix', (tester) async {
      final backend = await open(tester, '/tin-nhan/c-1');
      backend.hubs.of(HubName.chat)
        // Lời gọi gửi treo ⇒ tin "Đang gửi…".
        ..onInvoke = ((method, args) =>
            method == 'SendMessage' ? Completer<Object?>().future : null)
        ..emit('TypingChanged', [
          {'conversationId': 'c-1', 'userId': peerUserId, 'isTyping': true},
        ]);
      await tester.enterText(find.byType(TextField), 'Dạ em cảm ơn cô');
      await tester.pump();
      await tester.tap(find.byTooltip('Gửi'));
      await pumpFrames(tester);
      await shot('khung-chat');
    });
  }
}
