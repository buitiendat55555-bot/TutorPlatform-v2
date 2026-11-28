import 'dart:async';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/features/ai/data/document_picker.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';

import 'fake_http.dart';
import 'test_backend.dart';

/// Một lần gọi `ask`.
class AskCall {
  const new({
    required this.conversationId,
    required this.question,
    required this.mode,
    required this.documentIds,
    required this.token,
    this.lectureSessionId,
  });

  final String conversationId;
  final String question;
  final AiMode mode;
  final List<String> documentIds;
  final CancelToken? token;
  final String? lectureSessionId;
}

/// Kho chat giả: test tự đẩy [AiChunk] qua [emit] và đóng bằng [close].
class FakeAiChat implements AiChatRepository {
  final List<AskCall> calls = [];
  StreamController<AiChunk>? _controller;

  /// Ném ngay (trước khi mở luồng), như 429/503 của server.
  Object? failWith;

  /// Lỗi ném lần lượt cho các lần `ask` đầu, rồi chạy bình thường.
  final List<Object> failuresOnce = [];

  bool get cancelled => calls.lastOrNull?.token?.isCancelled ?? false;

  @override
  Stream<AiChunk> ask({
    required String conversationId,
    required String question,
    required AiMode mode,
    List<String> documentIds = const [],
    String? lectureSessionId,
    CancelToken? cancelToken,
  }) {
    calls.add(
      AskCall(
        conversationId: conversationId,
        question: question,
        mode: mode,
        documentIds: documentIds,
        token: cancelToken,
        lectureSessionId: lectureSessionId,
      ),
    );
    if (failuresOnce.isNotEmpty) {
      return Stream<AiChunk>.error(failuresOnce.removeAt(0));
    }
    if (failWith != null) return Stream<AiChunk>.error(failWith!);
    return (_controller = StreamController<AiChunk>()).stream;
  }

  void emit(AiChunk chunk) => _controller?.add(chunk);

  Future<void> close() async {
    await _controller?.close();
  }

  /// Một lượt hoàn chỉnh: meta -> citations -> delta... -> done.
  void emitAll(
    List<String> deltas, {
    List<AiCitation> citations = const [],
    bool done = true,
  }) {
    emit(const AiMetaChunk(mode: AiMode.hint, grounded: true));
    emit(AiCitationChunk(citations));
    deltas.map(AiTextChunk.new).forEach(emit);
    if (done) emit(const AiDoneChunk(citationsUsed: [1]));
  }
}

/// Máy ghi âm giả.
class FakeVoiceRecorder implements VoiceRecorder {
  bool started = false;
  bool cancelled = false;
  Uint8List? wav = Uint8List.fromList(List<int>.filled(64, 1));
  Exception? startError;
  final StreamController<double> levelsController =
      StreamController<double>.broadcast();

  @override
  Future<void> start() async {
    final error = startError;
    if (error != null) throw error;
    started = true;
  }

  @override
  Stream<double> levels(Duration interval) => levelsController.stream;

  @override
  Future<Uint8List?> stop() async => wav;

  @override
  Future<void> cancel() async => cancelled = true;

  @override
  Future<void> dispose() async {}
}

/// Trình chọn tài liệu giả.
class FakeDocumentPicker implements DocumentPicker {
  new(this.result);

  PickedDocument? result;
  int picks = 0;

  @override
  Future<PickedDocument?> pick() async {
    picks++;
    return result;
  }
}

Map<String, Object?> aiStatusJson({
  bool available = true,
  bool enabled = true,
  bool speech = true,
  int chatRemaining = 72,
}) => {
  'available': available,
  'enabled': enabled,
  'chat': available,
  'embeddings': available,
  'speech': speech,
  'model': 'qwen2.5:7b-instruct',
  'local': true,
  'quota': {
    'chatLimit': 80,
    'chatRemaining': chatRemaining,
    'generateLimit': 20,
    'generateRemaining': 20,
    'transcribeLimit': 40,
    'transcribeRemaining': 40,
    'outputTokenLimit': 60000,
    'outputTokensRemaining': 58000,
    'resetsAt': '2026-11-10T17:00:00+00:00',
  },
};

Map<String, Object?> aiConversationJson({
  String id = 'c-1',
  String title = 'Đạo hàm cơ bản',
  String? bookingId,
}) => {
  'id': id,
  'title': title,
  'subjectId': null,
  'bookingId': bookingId,
  'messageCount': 2,
  'createdAt': '2026-11-09T12:00:00Z',
  'lastMessageAt': '2026-11-09T12:02:00Z',
};

Map<String, Object?> aiMessageJson({
  required String id,
  required String role,
  required String content,
  String status = 'Completed',
  String mode = 'Hint',
  List<Map<String, Object?>> citations = const [],
}) => {
  'id': id,
  'role': role,
  'mode': mode,
  'content': content,
  'status': status,
  'citations': citations,
  'promptVersion': 'hint@1',
  'model': 'fake',
  'ttftMs': 120,
  'createdAt': '2026-11-09T12:01:00Z',
};

Map<String, Object?> aiDocumentJson({
  String id = 'd-1',
  String title = 'dao-ham-co-ban.pdf',
  String status = 'Ready',
  String? errorCode,
}) => {
  'id': id,
  'title': title,
  'kind': 'Pdf',
  'status': status,
  'errorCode': errorCode,
  'fileName': title,
  'sizeBytes': 20480,
  'pageCount': 6,
  'chunkCount': 14,
  'bookingId': null,
  'isMine': true,
  'canDelete': true,
  'createdAt': '2026-11-09T10:00:00Z',
  'processedAt': '2026-11-09T10:01:00Z',
};

Map<String, Object?> quizJson({String id = 'q-1'}) => {
  'id': id,
  'kind': 'Quiz',
  'title': 'Đạo hàm: 2 câu',
  'bookingId': null,
  'sharedWithBooking': false,
  'isMine': true,
  'sourceDocumentIds': <String>[],
  'createdAt': '2026-11-09T10:00:00Z',
  'quiz': {
    'questions': [
      {
        'question': 'Đạo hàm của x^2 là?',
        'options': ['x', '2x', 'x^2', '2'],
        'correctIndex': 1,
        'explanation': "Áp dụng (x^n)' = n x^(n-1).",
        'citation': null,
      },
      {
        'question': 'Đạo hàm của hằng số là?',
        'options': ['0', '1', 'x', 'C'],
        'correctIndex': 0,
        'explanation': 'Hằng số không đổi.',
        'citation': null,
      },
    ],
  },
};

Map<String, Object?> flashcardsJson({String id = 'f-1'}) => {
  'id': id,
  'kind': 'Flashcards',
  'title': 'Thẻ: Đạo hàm',
  'sharedWithBooking': false,
  'isMine': true,
  'sourceDocumentIds': <String>[],
  'createdAt': '2026-11-09T10:00:00Z',
  'flashcards': {
    'cards': [
      {'front': 'Đạo hàm là gì?', 'back': 'Tốc độ biến thiên tức thời.'},
      {'front': "(x^2)'", 'back': '2x'},
    ],
  },
};

/// Backend giả đã đăng nhập (học viên) với các route AI cơ bản.
TestBackend aiBackend({
  String role = 'Student',
  Map<String, Object?>? status,
  List<Map<String, Object?>>? conversations,
}) {
  final b = TestBackend(refreshToken: 'rt', role: role)
    ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
    ..on('GET /api/catalog/subjects', (_) => jsonBody(<Object?>[]))
    ..on('GET /api/catalog/grade-levels', (_) => jsonBody(<Object?>[]))
    ..on(
      'GET /api/tutors',
      (_) => jsonBody({
        'items': <Object?>[],
        'page': 1,
        'pageSize': 10,
        'totalCount': 0,
        'totalPages': 0,
      }),
    )
    ..on('GET /api/ai/status', (_) => jsonBody(status ?? aiStatusJson()))
    ..on(
      'GET /api/ai/conversations',
      (_) => jsonBody(_page(conversations ?? [aiConversationJson()])),
    );
  return b;
}

Map<String, Object?> _page(List<Map<String, Object?>> items) => {
  'items': items,
  'page': 1,
  'pageSize': 20,
  'totalCount': items.length,
  'totalPages': 1,
};

Map<String, Object?> pageJson(List<Map<String, Object?>> items) => _page(items);
