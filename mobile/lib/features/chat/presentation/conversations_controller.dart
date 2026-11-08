// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/features/chat/data/chat_api.dart';
import 'package:tutorplatform/features/chat/data/dto/conversation.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';

const int conversationsPageSize = 50;

/// Hội thoại đang mở (không tăng số chưa đọc khi tin đến).
class OpenConversation extends Notifier<String?> {
  @override
  String? build() => null;

  // Hàm đặt giá trị, không phải setter: chữ ký `set(id)` đủ rõ.
  // ignore: use_setters_to_change_properties
  void set(String? id) => state = id;
}

final openConversationProvider = NotifierProvider<OpenConversation, String?>(
  OpenConversation.new,
);

/// Phân tích `ChatMessage` từ tham số sự kiện hub; `null` nếu sai định dạng.
ChatMessage? parseHubMessage(List<Object?>? args) {
  if (args == null || args.isEmpty || args.first is! Map) return null;
  try {
    return ChatMessage.fromJson((args.first! as Map).cast<String, Object?>());
  } on Object {
    return null;
  }
}

/// Danh sách hội thoại, tin mới nhất trước. Tin đến qua hub cập nhật tin cuối,
/// đưa lên đầu và tăng số chưa đọc; nối lại hub ⇒ tải lại.
class ConversationsController extends PagedNotifier<Conversation> {
  @override
  Object? keyOf(Conversation item) => item.id;

  @override
  void prepare() {
    ref.watch(currentUserIdProvider);
    final manager = ref.read(hubManagerProvider);
    final off = manager.on(HubName.chat, 'MessageReceived', (args) {
      final message = parseHubMessage(args);
      if (message == null) return;
      final known = applyMessage(
        message,
        myId: ref.read(currentUserIdProvider) ?? '',
        openId: ref.read(openConversationProvider),
      );
      if (!known) ref.invalidateSelf();
    });
    final sub = manager.reconnects.listen((name) {
      if (name == HubName.chat) ref.invalidateSelf();
    });
    ref.onDispose(() {
      off();
      unawaited(sub.cancel());
    });
  }

  @override
  Future<PagedResult<Conversation>> fetch(int page) => ref
      .read(chatRepositoryProvider)
      .conversations(page: page, pageSize: conversationsPageSize);

  /// Trả `false` nếu hội thoại chưa có trong danh sách (bên gọi tải lại).
  bool applyMessage(
    ChatMessage message, {
    required String myId,
    String? openId,
  }) {
    final current = state.value;
    if (current == null) return true;
    final existing = current.items
        .where((c) => c.id == message.conversationId)
        .firstOrNull;
    if (existing == null) return false;
    final lastAt = existing.lastMessageAt;
    final newer = lastAt == null || !message.sentAt.isBefore(lastAt);
    final incoming = message.senderId != myId;
    final isOpen = openId == message.conversationId;
    final preview = message.content;
    final updated = existing.copyWith(
      lastMessage: newer
          ? LastMessage(
              id: message.id,
              senderId: message.senderId,
              type: message.type,
              sentAt: message.sentAt,
              preview: preview == null || preview.length <= 100
                  ? preview
                  : preview.substring(0, 100),
            )
          : existing.lastMessage,
      lastMessageAt: newer ? message.sentAt : existing.lastMessageAt,
      unreadCount: incoming && !isOpen
          ? existing.unreadCount + 1
          : existing.unreadCount,
    );
    final others = current.items.where((c) => c.id != existing.id);
    state = AsyncData(
      current.copyWith(
        items: newer
            ? [updated, ...others]
            : [
                for (final c in current.items)
                  if (c.id == existing.id) updated else c,
              ],
      ),
    );
    return true;
  }

  void clearUnread(String conversationId) {
    final current = state.value;
    if (current == null) return;
    state = AsyncData(
      current.copyWith(
        items: [
          for (final c in current.items)
            if (c.id == conversationId) c.copyWith(unreadCount: 0) else c,
        ],
      ),
    );
  }

  /// Hội thoại vừa mở: chèn ngay để màn chat tìm được tên đối phương.
  void add(Conversation conversation) {
    final current = state.value;
    if (current == null || current.items.any((c) => c.id == conversation.id)) {
      return;
    }
    state = AsyncData(
      current.copyWith(
        items: [conversation, ...current.items],
        totalCount: current.totalCount + 1,
      ),
    );
  }
}

final conversationsProvider =
    AsyncNotifierProvider.autoDispose<
      ConversationsController,
      PagedState<Conversation>
    >(ConversationsController.new);
