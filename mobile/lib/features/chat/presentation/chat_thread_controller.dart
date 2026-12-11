// `ref.exists` bị đánh dấu deprecated nhưng `provider.exist` thay thế chưa có
// trong API công khai của riverpod 3.5.
// ignore_for_file: deprecated_member_use

// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';
import 'dart:math';
import 'dart:typed_data';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show KeepAliveLink;
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/core/realtime/realtime_errors.dart';
import 'package:tutorplatform/features/chat/data/chat_api.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/domain/attachment_rules.dart';
import 'package:tutorplatform/features/chat/domain/pending.dart';
import 'package:tutorplatform/features/chat/domain/typing_notifier.dart';
import 'package:tutorplatform/features/chat/presentation/conversations_controller.dart';

const int messagePageSize = 30;

/// Ẩn "đang nhập…" nếu không nhận thêm sự kiện trong khoảng này (đối phương
/// rớt mạng giữa chừng).
const Duration typingTimeout = Duration(seconds: 6);

/// Tệp người dùng đã chọn (đã đọc bytes).
class PickedAttachment {
  const new({required this.name, required this.bytes});

  final String name;
  final Uint8List bytes;
}

class ChatThreadState {
  const new({
    required this.messages,
    required this.hasMore,
    this.nextBefore,
    this.loadingMore = false,
    this.loadMoreError,
    this.pending = const [],
    this.peerTyping = false,
    this.peerReadAt,
  });

  /// Tin đã xác nhận, thứ tự thời gian TĂNG dần.
  final List<ChatMessage> messages;
  final bool hasMore;
  final String? nextBefore;
  final bool loadingMore;
  final Object? loadMoreError;
  final List<PendingMessage> pending;
  final bool peerTyping;
  final DateTime? peerReadAt;

  ChatThreadState copyWith({
    List<ChatMessage>? messages,
    bool? hasMore,
    String? nextBefore,
    bool? loadingMore,
    Object? loadMoreError,
    bool clearLoadMoreError = false,
    List<PendingMessage>? pending,
    bool? peerTyping,
    DateTime? peerReadAt,
  }) => ChatThreadState(
    messages: messages ?? this.messages,
    hasMore: hasMore ?? this.hasMore,
    nextBefore: nextBefore ?? this.nextBefore,
    loadingMore: loadingMore ?? this.loadingMore,
    loadMoreError: clearLoadMoreError
        ? null
        : (loadMoreError ?? this.loadMoreError),
    pending: pending ?? this.pending,
    peerTyping: peerTyping ?? this.peerTyping,
    peerReadAt: peerReadAt ?? this.peerReadAt,
  );
}

int _byTime(ChatMessage a, ChatMessage b) {
  final c = a.sentAt.compareTo(b.sentAt);
  return c != 0 ? c : a.id.compareTo(b.id);
}

/// Gộp tin, bỏ trùng theo `id`, sắp theo `(sentAt, id)`. Tin đến qua hub có
/// thể có `sentAt` cũ hơn tin đã có (hợp đồng §1: commit muộn).
List<ChatMessage> mergeMessages(
  Iterable<ChatMessage> a,
  Iterable<ChatMessage> b,
) {
  final byId = <String, ChatMessage>{};
  for (final m in a) {
    byId[m.id] = m;
  }
  for (final m in b) {
    byId[m.id] = m;
  }
  return byId.values.toList()..sort(_byTime);
}

String _newClientId() =>
    '${DateTime.now().microsecondsSinceEpoch.toRadixString(36)}'
    '${Random().nextInt(1 << 32).toRadixString(36)}';

/// Một cuộc trò chuyện: lịch sử theo con trỏ `before`, tin đến qua hub, tin
/// đang gửi (lạc quan), gõ phím, đã xem. Dựng lại (tải lại lịch sử) mỗi lần mở.
class ChatThreadController extends AsyncNotifier<ChatThreadState> {
  new(this.conversationId);

  final String conversationId;

  final List<ChatMessage> _early = [];
  final Map<String, Uint8List> _files = {};
  Timer? _typingTimer;
  String? _lastMarked;
  late TypingNotifier _typing;
  bool _disposed = false;

  /// Giữ notifier sống tới khi hàng đợi gửi trống (rời màn khi đang gửi không
  /// được làm mất tin hay dùng `ref` sau dispose).
  KeepAliveLink? _sendLink;
  int _sending = 0;

  String get _myId => ref.read(currentUserIdProvider) ?? '';

  @override
  Future<ChatThreadState> build() async {
    ref.watch(currentUserIdProvider);
    final manager = ref.read(hubManagerProvider);
    _typing = TypingNotifier(({required isTyping}) {
      if (!manager.isConnected(HubName.chat)) return;
      unawaited(
        manager
            .invoke(HubName.chat, 'Typing', [conversationId, isTyping])
            .then<void>((_) {})
            .onError<Object>((_, _) {}),
      );
    });
    final offs = [
      manager.on(HubName.chat, 'MessageReceived', _onMessage),
      manager.on(HubName.chat, 'TypingChanged', _onTyping),
      manager.on(HubName.chat, 'ConversationRead', _onRead),
    ];
    final sub = manager.reconnects.listen((name) {
      if (name == HubName.chat) unawaited(refresh());
    });
    ref.onDispose(() {
      _disposed = true;
      for (final off in offs) {
        off();
      }
      unawaited(sub.cancel());
      _typingTimer?.cancel();
      _typing.dispose();
    });

    final page = await ref
        .read(chatRepositoryProvider)
        .messages(conversationId, limit: messagePageSize);
    if (_disposed) throw StateError('disposed');
    final early = List.of(_early);
    _early.clear();
    return ChatThreadState(
      messages: mergeMessages(page.items, early),
      hasMore: page.hasMore && page.nextBefore != null,
      nextBefore: page.nextBefore,
    );
  }

  // ---- Sự kiện hub ----

  void _onMessage(List<Object?>? args) {
    final message = parseHubMessage(args);
    if (message == null || message.conversationId != conversationId) return;
    final current = state.value;
    if (current == null) {
      _early.add(message);
      return;
    }
    // Tin đến nghĩa là đối phương đã gửi xong ⇒ tắt "đang nhập…".
    final fromPeer = message.senderId != _myId;
    if (fromPeer) _typingTimer?.cancel();
    state = AsyncData(
      current.copyWith(
        messages: mergeMessages(current.messages, [message]),
        peerTyping: !fromPeer && current.peerTyping,
      ),
    );
    if (!fromPeer) _settleDelivered([message]);
  }

  void _onTyping(List<Object?>? args) {
    final map = args != null && args.isNotEmpty && args.first is Map
        ? (args.first! as Map).cast<String, Object?>()
        : null;
    final current = state.value;
    if (map == null ||
        current == null ||
        map['conversationId'] != conversationId ||
        map['userId'] == _myId) {
      return;
    }
    final typing = map['isTyping'] == true;
    _typingTimer?.cancel();
    if (typing) {
      _typingTimer = Timer(typingTimeout, () {
        final s = state.value;
        if (s != null) state = AsyncData(s.copyWith(peerTyping: false));
      });
    }
    state = AsyncData(current.copyWith(peerTyping: typing));
  }

  void _onRead(List<Object?>? args) {
    final map = args != null && args.isNotEmpty && args.first is Map
        ? (args.first! as Map).cast<String, Object?>()
        : null;
    final current = state.value;
    if (map == null ||
        current == null ||
        map['conversationId'] != conversationId ||
        map['userId'] == _myId) {
      return;
    }
    final at = DateTime.tryParse('${map['lastReadAt']}');
    if (at == null) return;
    final prev = current.peerReadAt;
    if (prev != null && !at.isAfter(prev)) return;
    state = AsyncData(current.copyWith(peerReadAt: at));
  }

  /// Nối lại hub ⇒ tải lại trang mới nhất rồi gộp (lấp khoảng hở), không làm
  /// mất tin đang gửi hay các trang cũ đã tải.
  Future<void> refresh() async {
    try {
      final page = await ref
          .read(chatRepositoryProvider)
          .messages(conversationId, limit: messagePageSize);
      if (_disposed) return;
      _settleDelivered(page.items);
      final current = state.value;
      if (current == null) return;
      final known = {for (final m in current.messages) m.id};
      final overlaps =
          current.messages.isEmpty ||
          page.items.any((m) => known.contains(m.id));
      if (overlaps || page.items.isEmpty) {
        state = AsyncData(
          current.copyWith(
            messages: mergeMessages(current.messages, page.items),
          ),
        );
      } else {
        // Ngắt quãng quá lâu: trang mới không chạm danh sách cũ ⇒ thay hẳn để
        // không để khoảng trống; giữ tin hub mới hơn trang vừa tải.
        final oldest = page.items
            .map((m) => m.sentAt)
            .reduce((a, b) => a.isBefore(b) ? a : b);
        state = AsyncData(
          current.copyWith(
            messages: mergeMessages(
              page.items,
              current.messages.where((m) => !m.sentAt.isBefore(oldest)),
            ),
            hasMore: page.hasMore && page.nextBefore != null,
            nextBefore: page.nextBefore,
            clearLoadMoreError: true,
          ),
        );
      }
    } on Object {
      // Giữ dữ liệu hiện có.
    }
  }

  /// Đợt 10: tin "lỗi" thực ra đã tới máy chủ (rớt mạng sau khi lưu) ⇒ lịch sử
  /// hoặc hub trả tin cùng `clientMessageId` ⇒ bỏ bong bóng lỗi, tránh người
  /// dùng bấm "Gửi lại" vô ích.
  void _settleDelivered(Iterable<ChatMessage> messages) {
    final current = state.value;
    if (current == null) return;
    final delivered = {
      for (final m in messages)
        if (m.senderId == _myId) ?m.clientMessageId,
    };
    if (!current.pending.any(
      (p) =>
          p.status == PendingStatus.failed &&
          delivered.contains(p.clientMessageId),
    )) {
      return;
    }
    for (final p in current.pending) {
      if (p.status == PendingStatus.failed &&
          delivered.contains(p.clientMessageId)) {
        _removePending(p.clientMessageId);
      }
    }
  }

  // ---- Lịch sử ----

  Future<void> loadMore() async {
    final current = state.value;
    final before = current?.nextBefore;
    if (current == null ||
        current.loadingMore ||
        !current.hasMore ||
        before == null) {
      return;
    }
    state = AsyncData(
      current.copyWith(loadingMore: true, clearLoadMoreError: true),
    );
    try {
      final page = await ref
          .read(chatRepositoryProvider)
          .messages(conversationId, before: before, limit: messagePageSize);
      if (_disposed) return;
      final latest = state.value ?? current;
      state = AsyncData(
        latest.copyWith(
          messages: mergeMessages(latest.messages, page.items),
          hasMore: page.hasMore && page.nextBefore != null,
          nextBefore: page.nextBefore,
          loadingMore: false,
        ),
      );
    } on Object catch (e) {
      if (_disposed) return;
      final latest = state.value ?? current;
      state = AsyncData(latest.copyWith(loadingMore: false, loadMoreError: e));
    }
  }

  // ---- Gửi ----

  void _patchPending(
    String clientId,
    PendingMessage Function(PendingMessage p) change,
  ) {
    final current = state.value;
    if (_disposed || current == null) return;
    state = AsyncData(
      current.copyWith(
        pending: [
          for (final p in current.pending)
            if (p.clientMessageId == clientId) change(p) else p,
        ],
      ),
    );
  }

  void _removePending(String clientId) {
    final current = state.value;
    _files.remove(clientId);
    if (_disposed || current == null) return;
    state = AsyncData(
      current.copyWith(
        pending: current.pending
            .where((p) => p.clientMessageId != clientId)
            .toList(),
      ),
    );
  }

  /// Gửi văn bản và/hoặc một tệp. Trả `false` nếu không có gì để gửi hoặc tệp
  /// bị chặn phía client (loại/dung lượng) — bên gọi báo lỗi bằng
  /// [validateAttachment].
  bool send({String text = '', PickedAttachment? file}) {
    final current = state.value;
    final content = text.trim();
    if (current == null || (content.isEmpty && file == null)) return false;
    if (content.length > maxMessageLength) return false;
    if (file != null &&
        validateAttachment(file.name, file.bytes.length) != null) {
      return false;
    }
    final p = PendingMessage(
      clientMessageId: _newClientId(),
      type: file == null ? MessageType.text : attachmentMessageType(file.name),
      content: content.isEmpty ? null : content,
      fileName: file?.name,
      fileSize: file?.bytes.length,
      sentAt: DateTime.now().toUtc(),
      status: file == null ? PendingStatus.sending : PendingStatus.uploading,
    );
    if (file != null) _files[p.clientMessageId] = file.bytes;
    _typing.stop();
    state = AsyncData(current.copyWith(pending: [...current.pending, p]));
    unawaited(_deliver(p));
    return true;
  }

  /// "Gửi lại" một tin lỗi (giữ `clientMessageId`).
  void retry(String clientMessageId) {
    final p = state.value?.pending
        .where((x) => x.clientMessageId == clientMessageId)
        .firstOrNull;
    if (p == null || p.status != PendingStatus.failed) return;
    _patchPending(
      clientMessageId,
      (x) => x.copyWith(
        status: x.fileName != null && x.attachmentId == null
            ? PendingStatus.uploading
            : PendingStatus.sending,
        clearError: true,
      ),
    );
    unawaited(_deliver(p));
  }

  void discard(String clientMessageId) => _removePending(clientMessageId);

  Future<void> _deliver(PendingMessage p) async {
    _sendLink ??= ref.keepAlive();
    _sending++;
    try {
      await _deliverInner(p);
    } finally {
      _sending--;
      if (_sending == 0) {
        _sendLink?.close();
        _sendLink = null;
      }
    }
  }

  Future<void> _deliverInner(PendingMessage p) async {
    final id = p.clientMessageId;
    try {
      final repo = ref.read(chatRepositoryProvider);
      var attachmentId = p.attachmentId;
      final bytes = _files[id];
      if (bytes != null && attachmentId == null) {
        _patchPending(id, (x) => x.copyWith(status: PendingStatus.uploading));
        attachmentId = (await repo.upload(
          conversationId,
          bytes: bytes,
          fileName: p.fileName!,
        )).id;
        _patchPending(
          id,
          (x) => x.copyWith(
            attachmentId: attachmentId,
            status: PendingStatus.sending,
          ),
        );
      }
      final manager = ref.read(hubManagerProvider);
      final ChatMessage message;
      if (manager.isConnected(HubName.chat)) {
        final result = await manager.invoke(HubName.chat, 'SendMessage', [
          conversationId,
          {
            'type': messageTypeWire(p.type),
            'content': p.content,
            'attachmentId': attachmentId,
            'clientMessageId': id,
          },
        ]);
        message = ChatMessage.fromJson(
          (result! as Map).cast<String, Object?>(),
        );
      } else {
        message = await repo.send(
          conversationId,
          type: p.type,
          content: p.content,
          attachmentId: attachmentId,
          clientMessageId: id,
        );
      }
      if (_disposed) return;
      _accept(message);
      _removePending(id);
    } on Object catch (e) {
      if (_disposed) return;
      _patchPending(
        id,
        (x) => x.copyWith(
          status: PendingStatus.failed,
          error: realtimeErrorMessage(e),
        ),
      );
    }
  }

  /// Ghi nhận tin (kết quả gửi hoặc từ hub) vào lịch sử và danh sách hội thoại.
  void _accept(ChatMessage message) {
    final current = state.value;
    if (current != null) {
      state = AsyncData(
        current.copyWith(messages: mergeMessages(current.messages, [message])),
      );
    }
    if (ref.exists(conversationsProvider)) {
      ref
          .read(conversationsProvider.notifier)
          .applyMessage(
            message,
            myId: _myId,
            openId: ref.read(openConversationProvider),
          );
    }
  }

  // ---- Gõ phím, đã đọc ----

  void typing() => _typing.input();

  void stopTyping() => _typing.stop();

  /// Đánh dấu đã đọc tới tin mới nhất của đối phương (gọi khi đang xem và app
  /// ở foreground). Bỏ qua nếu đã đánh dấu tin đó.
  Future<void> markRead() async {
    final current = state.value;
    if (current == null) return;
    final latest = current.messages
        .where((m) => m.senderId != _myId)
        .lastOrNull;
    if (latest == null || latest.id == _lastMarked) {
      if (ref.exists(conversationsProvider)) {
        ref.read(conversationsProvider.notifier).clearUnread(conversationId);
      }
      return;
    }
    _lastMarked = latest.id;
    try {
      final manager = ref.read(hubManagerProvider);
      if (manager.isConnected(HubName.chat)) {
        await manager.invoke(HubName.chat, 'MarkRead', [
          conversationId,
          latest.id,
        ]);
      } else {
        await ref
            .read(chatRepositoryProvider)
            .markRead(conversationId, latest.id);
      }
    } on Object {
      _lastMarked = null;
    }
    if (_disposed) return;
    if (ref.exists(conversationsProvider)) {
      ref.read(conversationsProvider.notifier).clearUnread(conversationId);
    }
  }
}

final chatThreadProvider = AsyncNotifierProvider.autoDispose
    .family<ChatThreadController, ChatThreadState, String>(
      ChatThreadController.new,
    );
