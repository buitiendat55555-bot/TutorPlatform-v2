// `ref.exists` deprecated, chưa có `provider.exist` công khai (riverpod 3.5).
// ignore_for_file: deprecated_member_use
import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/features/chat/domain/pending.dart';
import 'package:tutorplatform/features/chat/presentation/chat_thread_controller.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/test_backend.dart';

Future<ProviderContainer> _signedIn(TestBackend backend) async {
  final c = ProviderContainer(overrides: backend.overrides);
  addTearDown(c.dispose);
  c.read(authControllerProvider);
  for (var i = 0; i < 50; i++) {
    await Future<void>.delayed(Duration.zero);
    if (c.read(authControllerProvider) is AuthAuthenticated) break;
  }
  return c;
}

TestBackend _backend({
  required Map<String, Object?> Function(Uri q) page,
  Future<void> Function()? beforeSend,
  List<String>? sentIds,
}) => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on(
    'GET /api/conversations/c-1/messages',
    (o) => jsonBody(
      page(
        Uri(
          queryParameters: o.queryParameters.map((k, v) => MapEntry(k, '$v')),
        ),
      ),
    ),
  )
  ..on('POST /api/conversations/c-1/messages', (o) async {
    final body = o.data as Map;
    sentIds?.add(body['clientMessageId'] as String);
    await beforeSend?.call();
    return jsonBody(
      messageJson(
        id: 'srv-1',
        senderId: testUserId,
        content: body['content'] as String?,
        clientMessageId: body['clientMessageId'] as String?,
        sentAt: '2030-01-07T11:00:00Z',
      ),
    );
  });

void main() {
  test(
    'rời màn khi đang gửi: tin vẫn được gửi, không lỗi sau dispose',
    () async {
      final gate = Completer<void>();
      final sent = <String>[];
      final backend = _backend(
        page: (_) => messagePageJson([messageJson(id: 'm-1', content: 'a')]),
        beforeSend: () => gate.future,
        sentIds: sent,
      );
      final c = await _signedIn(backend);
      final sub = c.listen(chatThreadProvider('c-1'), (_, _) {});
      await c.read(chatThreadProvider('c-1').future);

      expect(
        c.read(chatThreadProvider('c-1').notifier).send(text: 'xin chào'),
        isTrue,
      );
      await Future<void>.delayed(Duration.zero);
      sub.close(); // rời màn
      await Future<void>.delayed(const Duration(milliseconds: 10));

      // Còn tin đang gửi ⇒ notifier chưa bị huỷ.
      expect(c.exists(chatThreadProvider('c-1')), isTrue);

      gate.complete();
      await Future<void>.delayed(const Duration(milliseconds: 20));

      expect(sent, hasLength(1));
      // Gửi xong ⇒ giải phóng.
      expect(c.exists(chatThreadProvider('c-1')), isFalse);
    },
  );

  test(
    'Đợt 10: tin báo lỗi nhưng máy chủ đã lưu ⇒ tải lại bỏ bong bóng lỗi',
    () async {
      var saved = false;
      final sent = <String>[];
      final backend = _backend(
        page: (_) => messagePageJson([
          messageJson(id: 'm-1', content: 'a'),
          if (saved)
            messageJson(
              id: 'srv-1',
              senderId: testUserId,
              content: 'xin chào',
              clientMessageId: sent.single,
              sentAt: '2030-01-07T11:00:00Z',
            ),
        ]),
        sentIds: sent,
        beforeSend: () async {
          // Máy chủ lưu xong nhưng phản hồi mất giữa đường.
          saved = true;
          throw Exception('mất kết nối');
        },
      );
      final c = await _signedIn(backend);
      c.listen(chatThreadProvider('c-1'), (_, _) {});
      await c.read(chatThreadProvider('c-1').future);
      final notifier = c.read(chatThreadProvider('c-1').notifier)
        ..send(text: 'xin chào');
      await Future<void>.delayed(const Duration(milliseconds: 20));
      expect(
        c.read(chatThreadProvider('c-1')).requireValue.pending.single.status,
        PendingStatus.failed,
      );

      await notifier.refresh();

      final s = c.read(chatThreadProvider('c-1')).requireValue;
      expect(s.pending, isEmpty);
      expect(s.messages.map((m) => m.id), contains('srv-1'));
    },
  );

  test('refresh sau reconnect không chồng lấn ⇒ thay hẳn danh sách', () async {
    var phase = 0;
    final backend = _backend(
      page: (q) {
        if (phase == 0) {
          return messagePageJson(
            [messageJson(id: 'm-old', content: 'cũ')],
            hasMore: true,
            nextBefore: 'cur-old',
          );
        }
        return messagePageJson(
          [
            messageJson(
              id: 'm-new',
              content: 'mới',
              sentAt: '2030-01-09T10:00:00Z',
            ),
          ],
          hasMore: true,
          nextBefore: 'cur-new',
        );
      },
    );
    final c = await _signedIn(backend);
    c.listen(chatThreadProvider('c-1'), (_, _) {});
    await c.read(chatThreadProvider('c-1').future);

    phase = 1;
    await c.read(chatThreadProvider('c-1').notifier).refresh();

    final s = c.read(chatThreadProvider('c-1')).requireValue;
    expect(s.messages.map((m) => m.id), ['m-new']);
    expect(s.nextBefore, 'cur-new');
    expect(s.hasMore, isTrue);
  });

  test('refresh có chồng lấn ⇒ gộp, giữ các trang cũ đã tải', () async {
    var phase = 0;
    final backend = _backend(
      page: (q) => phase == 0
          ? messagePageJson([messageJson(id: 'm-1', content: 'a')])
          : messagePageJson([
              messageJson(id: 'm-1', content: 'a'),
              messageJson(
                id: 'm-2',
                content: 'b',
                sentAt: '2030-01-07T10:05:00Z',
              ),
            ]),
    );
    final c = await _signedIn(backend);
    c.listen(chatThreadProvider('c-1'), (_, _) {});
    await c.read(chatThreadProvider('c-1').future);
    phase = 1;
    await c.read(chatThreadProvider('c-1').notifier).refresh();
    expect(
      c.read(chatThreadProvider('c-1')).requireValue.messages.map((m) => m.id),
      ['m-1', 'm-2'],
    );
  });
}
