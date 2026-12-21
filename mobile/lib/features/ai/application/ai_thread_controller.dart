// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

/// Gộp `delta` theo khung thời gian này (không setState từng token).
const Duration deltaFlush = Duration(milliseconds: 50);

/// Chờ trước khi thử lại một lần khi server còn đang kết thúc lượt trước (409).
const Duration conflictRetryDelay = Duration(milliseconds: 500);

/// Chờ server lưu phần dở sau khi huỷ rồi mới tải lại lịch sử.
const Duration stopRefetchDelay = Duration(milliseconds: 700);

enum EntryKind { question, answer }

/// Trạng thái của một khối trả lời.
enum EntryStatus {
  /// Đang nhận token.
  streaming,
  done,

  /// Người dùng bấm Dừng, rời màn hoặc app tạm dừng.
  stopped,
  failed,
  timedOut,
  moderated,
}

/// Một dòng trong thread: câu hỏi (dòng đề mục) hoặc khối trả lời.
class ThreadEntry {
  const new({
    required this.key,
    required this.kind,
    required this.text,
    this.mode = AiMode.hint,
    this.status = EntryStatus.done,
    this.citations = const [],
    this.grounded = true,
    this.error,
    this.createdAt,
  });

  /// Khoá ổn định (id server hoặc id cục bộ) cho `ListView`.
  final String key;
  final EntryKind kind;
  final String text;
  final AiMode mode;
  final EntryStatus status;
  final List<AiCitation> citations;
  final bool grounded;

  /// Lỗi khi `failed`/`timedOut` (AppException hoặc mã `ai.*` dạng chuỗi).
  final Object? error;
  final DateTime? createdAt;

  ThreadEntry copyWith({
    String? text,
    EntryStatus? status,
    List<AiCitation>? citations,
    bool? grounded,
    Object? error,
  }) => ThreadEntry(
    key: key,
    kind: kind,
    text: text ?? this.text,
    mode: mode,
    status: status ?? this.status,
    citations: citations ?? this.citations,
    grounded: grounded ?? this.grounded,
    error: error ?? this.error,
    createdAt: createdAt,
  );
}

class ThreadState {
  const new({required this.entries, this.nextBefore, this.loadingMore = false});

  /// Thứ tự thời gian TĂNG dần.
  final List<ThreadEntry> entries;
  final String? nextBefore;
  final bool loadingMore;

  bool get hasMore => nextBefore != null;
  bool get streaming => entries.any((e) => e.status == EntryStatus.streaming);

  ThreadState copyWith({
    List<ThreadEntry>? entries,
    String? nextBefore,
    bool clearNextBefore = false,
    bool? loadingMore,
  }) => ThreadState(
    entries: entries ?? this.entries,
    nextBefore: clearNextBefore ? null : (nextBefore ?? this.nextBefore),
    loadingMore: loadingMore ?? this.loadingMore,
  );
}

List<ThreadEntry> _fromHistory(Iterable<AiMessage> items) => [
  for (final m in items)
    if (m.role == AiMessageRole.user || m.role == AiMessageRole.assistant)
      ThreadEntry(
        key: m.id,
        kind: m.role == AiMessageRole.user
            ? EntryKind.question
            : EntryKind.answer,
        text: m.content,
        mode: switch (m.mode) {
          AiWireMode.explain => AiMode.explain,
          AiWireMode.answer => AiMode.answer,
          _ => AiMode.hint,
        },
        status: switch (m.status) {
          AiMessageStatus.cancelled => EntryStatus.stopped,
          AiMessageStatus.timedOut => EntryStatus.timedOut,
          AiMessageStatus.failed => EntryStatus.failed,
          AiMessageStatus.moderated => EntryStatus.moderated,
          _ => EntryStatus.done,
        },
        citations: [
          for (final c in m.citations)
            AiCitation(
              index: c.index,
              documentId: c.documentId,
              chunkId: c.chunkId,
              title: c.title,
              page: c.page,
            ),
        ],
        createdAt: m.createdAt,
      ),
];

/// Một hội thoại với trợ giảng: lịch sử theo con trỏ + lượt đang stream.
///
/// Vòng đời: provider là `autoDispose`, nên rời màn ⇒ huỷ `CancelToken` (server
/// dừng sinh). Màn hình gọi [stop] khi app `paused`.
class AiThreadController extends AsyncNotifier<ThreadState> {
  new(this.conversationId);

  final String conversationId;

  CancelToken? _token;
  StreamSubscription<AiChunk>? _sub;
  Timer? _flush;
  Timer? _refetch;
  final StringBuffer _pending = StringBuffer();
  String? _answerKey;
  int _seq = 0;
  bool _disposed = false;
  bool _userStopped = false;
  Completer<void>? _done;

  /// Câu hỏi gần nhất, để "Tiếp tục hỏi"/"Thử lại".
  String? lastQuestion;
  AiMode lastMode = AiMode.hint;
  List<String> lastDocumentIds = const [];

  /// Buổi học của lần hỏi "Em chưa hiểu" gần nhất (để Thử lại gửi lại đúng).
  String? lastLectureSessionId;

  @override
  Future<ThreadState> build() async {
    ref.watch(currentUserIdProvider);
    ref.onDispose(() {
      _disposed = true;
      _flush?.cancel();
      _refetch?.cancel();
      _token?.cancel('left');
      unawaited(_sub?.cancel());
      if (!(_done?.isCompleted ?? true)) _done!.complete();
    });
    final page = await ref.read(aiRepositoryProvider).messages(conversationId);
    return ThreadState(
      entries: _fromHistory(page.items.reversed),
      nextBefore: page.nextBefore,
    );
  }

  Future<void> loadMore() async {
    final current = state.value;
    if (current == null || current.loadingMore || !current.hasMore) return;
    state = AsyncData(current.copyWith(loadingMore: true));
    try {
      final page = await ref
          .read(aiRepositoryProvider)
          .messages(conversationId, before: current.nextBefore);
      final latest = state.value ?? current;
      state = AsyncData(
        latest.copyWith(
          entries: [..._fromHistory(page.items.reversed), ...latest.entries],
          nextBefore: page.nextBefore,
          clearNextBefore: page.nextBefore == null,
          loadingMore: false,
        ),
      );
    } on Object {
      final latest = state.value ?? current;
      state = AsyncData(latest.copyWith(loadingMore: false));
    }
  }

  void _update(ThreadEntry Function(ThreadEntry e) change, String key) {
    final current = state.value;
    if (current == null || _disposed) return;
    state = AsyncData(
      current.copyWith(
        entries: [
          for (final e in current.entries)
            if (e.key == key) change(e) else e,
        ],
      ),
    );
  }

  void _flushNow() {
    _flush?.cancel();
    _flush = null;
    final key = _answerKey;
    if (key == null || _pending.isEmpty) return;
    final text = _pending.toString();
    _pending.clear();
    _update((e) => e.copyWith(text: e.text + text), key);
  }

  /// Gửi câu hỏi. Bỏ qua nếu đang có lượt chạy.
  Future<void> send(
    String text, {
    required AiMode mode,
    List<String> documentIds = const [],
    String? lectureSessionId,
  }) async {
    final current = state.value;
    final question = text.trim();
    if (current == null || current.streaming || question.isEmpty) return;
    lastQuestion = question;
    lastMode = mode;
    lastDocumentIds = documentIds;
    lastLectureSessionId = lectureSessionId;
    _userStopped = false;
    _refetch?.cancel();
    final id = ++_seq;
    final qKey = 'local-q-$id';
    final aKey = 'local-a-$id';
    _answerKey = aKey;
    _pending.clear();
    state = AsyncData(
      current.copyWith(
        entries: [
          ...current.entries,
          ThreadEntry(
            key: qKey,
            kind: EntryKind.question,
            text: question,
            mode: mode,
          ),
          ThreadEntry(
            key: aKey,
            kind: EntryKind.answer,
            text: '',
            mode: mode,
            status: EntryStatus.streaming,
          ),
        ],
      ),
    );
    final done = _done = Completer<void>();
    _listen(
      aKey,
      question,
      mode,
      documentIds,
      done,
      retried: false,
      lectureSessionId: lectureSessionId,
    );
    await done.future;
  }

  void _listen(
    String aKey,
    String question,
    AiMode mode,
    List<String> documentIds,
    Completer<void> done, {
    required bool retried,
    String? lectureSessionId,
  }) {
    final token = CancelToken();
    _token = token;
    _sub = ref
        .read(aiChatRepositoryProvider)
        .ask(
          conversationId: conversationId,
          question: question,
          mode: mode,
          documentIds: documentIds,
          lectureSessionId: lectureSessionId,
          cancelToken: token,
        )
        .listen(
          (chunk) => _onChunk(chunk, aKey),
          onError: (Object e) {
            _flushNow();
            if (_userStopped ||
                (e is DioException && CancelToken.isCancel(e))) {
              _finish(aKey, EntryStatus.stopped);
            } else if (!retried &&
                !_disposed &&
                AppException.from(e).code == 'ai.generation_in_progress') {
              // Lượt trước (vừa Dừng) chưa kết thúc ở server: thử lại 1 lần.
              _token = null;
              unawaited(
                Future<void>.delayed(conflictRetryDelay).then((_) {
                  if (_disposed || _userStopped) {
                    if (!done.isCompleted) done.complete();
                    return;
                  }
                  _listen(
                    aKey,
                    question,
                    mode,
                    documentIds,
                    done,
                    retried: true,
                    lectureSessionId: lectureSessionId,
                  );
                }),
              );
              return;
            } else {
              _update(
                (x) => x.copyWith(status: EntryStatus.failed, error: e),
                aKey,
              );
              _afterTurn();
            }
            if (!done.isCompleted) done.complete();
          },
          onDone: () {
            _flushNow();
            // Luồng đóng mà không có sự kiện kết thúc: coi như bị ngắt.
            final entry = state.value?.entries
                .where((e) => e.key == aKey)
                .firstOrNull;
            if (entry != null && entry.status == EntryStatus.streaming) {
              _finish(
                aKey,
                _userStopped ? EntryStatus.stopped : EntryStatus.failed,
                error: _userStopped ? null : 'ai.unavailable',
              );
            }
            if (!done.isCompleted) done.complete();
          },
          cancelOnError: true,
        );
  }

  void _onChunk(AiChunk chunk, String key) {
    switch (chunk) {
      case AiMetaChunk(:final grounded):
        _update((e) => e.copyWith(grounded: grounded), key);
      case AiCitationChunk(:final items):
        _update((e) => e.copyWith(citations: items), key);
      case AiTextChunk(:final text):
        _pending.write(text);
        _flush ??= Timer(deltaFlush, _flushNow);
      case AiDoneChunk():
        _flushNow();
        _finish(key, EntryStatus.done);
      case AiErrorChunk(:final code):
        _flushNow();
        _finish(
          key,
          code == 'ai.timeout' ? EntryStatus.timedOut : EntryStatus.failed,
          error: code,
        );
      case AiModeratedChunk(:final replacement):
        _pending.clear();
        _flush?.cancel();
        _flush = null;
        _update(
          (e) => e.copyWith(text: replacement, status: EntryStatus.moderated),
          key,
        );
        _afterTurn();
    }
  }

  void _finish(String key, EntryStatus status, {Object? error}) {
    _update((e) => e.copyWith(status: status, error: error), key);
    _afterTurn();
  }

  void _afterTurn() {
    _token = null;
    // Hạn mức đổi sau mỗi lượt.
    if (!_disposed) ref.invalidate(aiStatusProvider);
  }

  /// Bấm Dừng, hoặc app `paused`: ngắt kết nối (server huỷ yêu cầu tới
  /// Ollama), giữ phần đã nhận và đánh dấu "Đã dừng".
  void stop() {
    final key = _answerKey;
    final token = _token;
    if (token == null || key == null) return;
    _userStopped = true;
    token.cancel('stopped');
    _flushNow();
    _finish(key, EntryStatus.stopped);
    unawaited(_sub?.cancel());
    if (!(_done?.isCompleted ?? true)) _done!.complete();
    _refetch?.cancel();
    _refetch = Timer(stopRefetchDelay, () => unawaited(_refetchHistory()));
  }

  /// Sau khi Dừng, server lưu phần dở: tải lại trang mới nhất để khớp server
  /// (id thật, trạng thái "Cancelled"). Bỏ qua nếu đã có lượt mới.
  Future<void> _refetchHistory() async {
    if (_disposed || (state.value?.streaming ?? true)) return;
    try {
      final page = await ref
          .read(aiRepositoryProvider)
          .messages(conversationId);
      final current = state.value;
      if (_disposed || current == null || current.streaming) return;
      final fresh = _fromHistory(page.items.reversed);
      final freshKeys = {for (final e in fresh) e.key};
      final older = <ThreadEntry>[];
      for (final e in current.entries) {
        if (e.key.startsWith('local-') || freshKeys.contains(e.key)) break;
        older.add(e);
      }
      state = AsyncData(
        current.copyWith(
          entries: [...older, ...fresh],
          nextBefore: older.isEmpty ? page.nextBefore : current.nextBefore,
          clearNextBefore: older.isEmpty && page.nextBefore == null,
        ),
      );
    } on Object {
      // Giữ trạng thái cục bộ; lần mở lại sẽ đồng bộ.
    }
  }

  /// "Tiếp tục hỏi" / "Thử lại": hỏi lại câu gần nhất.
  Future<void> retry() {
    final q = lastQuestion;
    if (q == null) return Future<void>.value();
    return send(
      q,
      mode: lastMode,
      documentIds: lastDocumentIds,
      lectureSessionId: lastLectureSessionId,
    );
  }
}

final aiThreadProvider = AsyncNotifierProvider.autoDispose
    .family<AiThreadController, ThreadState, String>(AiThreadController.new);
