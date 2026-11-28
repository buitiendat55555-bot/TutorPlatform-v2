import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_status.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/data/dto/tutor_recommendation.dart';
import 'package:tutorplatform/features/ai/data/sse_parser.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/ai_repository.dart';

part 'ai_api.g.dart';

Map<String, Object?> _map(Object? data) =>
    (data! as Map).cast<String, Object?>();

/// `/api/ai/*` (REST).
class AiApi implements AiRepository {
  new(this._dio);

  final Dio _dio;

  Future<T> _call<T>(
    Future<Response<Object?>> Function() call,
    T Function(Object? data) parse,
  ) async {
    try {
      return parse((await call()).data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<AiStatus> status() => _call(
    () => _dio.get<Object?>('/api/ai/status'),
    (d) => AiStatus.fromJson(_map(d)),
  );

  @override
  Future<PagedResult<AiConversation>> conversations({
    required int page,
    required int pageSize,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/ai/conversations',
      queryParameters: {'page': page, 'pageSize': pageSize},
    ),
    (d) => PagedResult.fromJson(d, AiConversation.fromJson),
  );

  @override
  Future<AiConversation> createConversation({
    String? title,
    String? bookingId,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/ai/conversations',
      data: {'title': ?title, 'bookingId': ?bookingId},
    ),
    (d) => AiConversation.fromJson(_map(d)),
  );

  @override
  Future<AiConversation> conversation(String id) => _call(
    () => _dio.get<Object?>('/api/ai/conversations/$id'),
    (d) => AiConversation.fromJson(_map(d)),
  );

  @override
  Future<void> deleteConversation(String id) =>
      _call(() => _dio.delete<Object?>('/api/ai/conversations/$id'), (_) {});

  @override
  Future<AiMessagePage> messages(String id, {String? before, int limit = 30}) =>
      _call(
        () => _dio.get<Object?>(
          '/api/ai/conversations/$id/messages',
          queryParameters: {'before': ?before, 'limit': limit},
        ),
        (d) => AiMessagePage.fromJson(_map(d)),
      );

  @override
  Future<PagedResult<LearningDocument>> documents({
    required int page,
    required int pageSize,
    String? bookingId,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/ai/documents',
      queryParameters: {
        'bookingId': ?bookingId,
        'page': page,
        'pageSize': pageSize,
      },
    ),
    (d) => PagedResult.fromJson(d, LearningDocument.fromJson),
  );

  @override
  Future<LearningDocument> uploadDocument({
    required Uint8List bytes,
    required String fileName,
    String? bookingId,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/ai/documents',
      data: FormData.fromMap({
        'file': MultipartFile.fromBytes(bytes, filename: fileName),
        'bookingId': ?bookingId,
      }),
    ),
    (d) => LearningDocument.fromJson(_map(d)),
  );

  @override
  Future<LearningDocument> document(String id) => _call(
    () => _dio.get<Object?>('/api/ai/documents/$id'),
    (d) => LearningDocument.fromJson(_map(d)),
  );

  @override
  Future<void> deleteDocument(String id) =>
      _call(() => _dio.delete<Object?>('/api/ai/documents/$id'), (_) {});

  @override
  Future<DocumentChunk> chunk(String documentId, String chunkId) => _call(
    () => _dio.get<Object?>('/api/ai/documents/$documentId/chunks/$chunkId'),
    (d) => DocumentChunk.fromJson(_map(d)),
  );

  @override
  Future<String> documentText(String id) async {
    try {
      final res = await _dio.get<List<int>>(
        '/api/ai/documents/$id/file',
        options: Options(responseType: ResponseType.bytes),
      );
      return utf8.decode(res.data ?? const <int>[], allowMalformed: true);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<PagedResult<StudyItemSummary>> studyItems({
    required int page,
    required int pageSize,
    StudyItemKind? kind,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/ai/study-items',
      queryParameters: {
        if (kind != null) 'kind': _kindWire(kind),
        'page': page,
        'pageSize': pageSize,
      },
    ),
    (d) => PagedResult.fromJson(d, StudyItemSummary.fromJson),
  );

  @override
  Future<StudyItem> studyItem(String id) => _call(
    () => _dio.get<Object?>('/api/ai/study-items/$id'),
    (d) => StudyItem.fromJson(_map(d)),
  );

  @override
  Future<void> deleteStudyItem(String id) =>
      _call(() => _dio.delete<Object?>('/api/ai/study-items/$id'), (_) {});

  static String _kindWire(StudyItemKind kind) => switch (kind) {
    StudyItemKind.quiz => 'Quiz',
    StudyItemKind.flashcards => 'Flashcards',
    StudyItemKind.summary => 'Summary',
    StudyItemKind.studyPlan => 'StudyPlan',
    StudyItemKind.unknown => '',
  };

  @override
  Future<StudyItem> generate({
    required StudyItemKind kind,
    List<String> documentIds = const [],
    String? bookingId,
    String? topic,
    int? count,
    CancelToken? cancelToken,
  }) {
    final path = kind == StudyItemKind.flashcards
        ? '/api/ai/flashcards'
        : '/api/ai/quizzes';
    // Sinh trên CPU có thể mất vài chục giây: nới thời hạn nhận.
    return _call(
      () => _dio.post<Object?>(
        path,
        data: {
          if (documentIds.isNotEmpty) 'documentIds': documentIds,
          'bookingId': ?bookingId,
          'topic': ?topic,
          'count': ?count,
        },
        cancelToken: cancelToken,
        options: Options(receiveTimeout: const Duration(minutes: 3)),
      ),
      (d) => StudyItem.fromJson(_map(d)),
    );
  }

  @override
  Future<QuizAttempt> submitQuiz(String id, List<int> answers) => _call(
    () => _dio.post<Object?>(
      '/api/ai/study-items/$id/quiz-attempts',
      data: {'answers': answers},
    ),
    (d) => QuizAttempt.fromJson(_map(d)),
  );

  @override
  Future<TutorRecommendations> recommendTutors(String need) => _call(
    () => _dio.post<Object?>(
      '/api/ai/tutor-recommendations',
      data: {'need': need},
      options: Options(receiveTimeout: const Duration(minutes: 2)),
    ),
    (d) => TutorRecommendations.fromJson(_map(d)),
  );

  @override
  Future<Transcription> transcribe(Uint8List wav, {CancelToken? cancelToken}) =>
      _call(
        () => _dio.post<Object?>(
          '/api/ai/transcriptions',
          data: FormData.fromMap({
            'file': MultipartFile.fromBytes(
              wav,
              filename: 'cau-hoi.wav',
              contentType: DioMediaType('audio', 'wav'),
            ),
          }),
          cancelToken: cancelToken,
          options: Options(receiveTimeout: const Duration(seconds: 90)),
        ),
        (d) {
          final m = _map(d);
          return Transcription(
            text: (m['text'] as String?) ?? '',
            durationMs: (m['durationMs'] as num?)?.toInt() ?? 0,
          );
        },
      );
}

/// Hỏi trợ giảng qua SSE: `POST` với `ResponseType.stream`, đi qua cùng
/// `Dio` (nên có `AuthInterceptor`: gắn Bearer, tự refresh khi 401).
class DioAiChatRepository implements AiChatRepository {
  new(this._dio);

  final Dio _dio;

  @override
  Stream<AiChunk> ask({
    required String conversationId,
    required String question,
    required AiMode mode,
    List<String> documentIds = const [],
    String? lectureSessionId,
    CancelToken? cancelToken,
  }) async* {
    final Response<ResponseBody> response;
    try {
      response = await _dio.post<ResponseBody>(
        '/api/ai/conversations/$conversationId/messages',
        data: {
          'content': question,
          'mode': mode.wire,
          if (documentIds.isNotEmpty) 'documentIds': documentIds,
          'lectureSessionId': ?lectureSessionId,
        },
        cancelToken: cancelToken,
        options: Options(
          responseType: ResponseType.stream,
          headers: const {'Accept': 'text/event-stream'},
          // Luồng dài: không để receiveTimeout 30 s cắt giữa chừng.
          receiveTimeout: const Duration(minutes: 3),
        ),
      );
    } on DioException catch (e) {
      throw await _problem(e);
    }
    final body = response.data;
    if (body == null) return;
    await for (final event in parseSse(body.stream)) {
      final chunk = parseAiEvent(event);
      if (chunk != null) yield chunk;
    }
  }

  /// Với `ResponseType.stream`, thân lỗi (ProblemDetails) cũng là luồng: đọc
  /// hết rồi dựng lại `AppException`.
  static Future<AppException> _problem(DioException e) async {
    final response = e.response;
    final raw = response?.data;
    if (response == null || raw is! ResponseBody) return AppException.from(e);
    try {
      final bytes = <int>[];
      await raw.stream.forEach(bytes.addAll);
      final decoded = jsonDecode(utf8.decode(bytes));
      return AppException.fromResponse(
        Response<Object?>(
          requestOptions: response.requestOptions,
          statusCode: response.statusCode,
          headers: response.headers,
          data: decoded,
        ),
      );
    } on Object {
      return AppException(status: response.statusCode ?? -1);
    }
  }
}

/// Đổi một sự kiện SSE thành [AiChunk]; sự kiện lạ hoặc JSON hỏng ⇒ `null`.
AiChunk? parseAiEvent(SseEvent event) {
  Map<String, Object?> json;
  try {
    final decoded = jsonDecode(event.data);
    if (decoded is! Map) return null;
    json = decoded.cast<String, Object?>();
  } on FormatException {
    return null;
  }
  switch (event.event) {
    case 'meta':
      return AiMetaChunk(
        conversationId: json['conversationId'] as String?,
        userMessageId: json['userMessageId'] as String?,
        assistantMessageId: json['assistantMessageId'] as String?,
        mode: AiMode.fromWire(json['mode'] as String?),
        promptVersion: json['promptVersion'] as String?,
        model: json['model'] as String?,
        grounded: json['grounded'] == true,
      );
    case 'citations':
      final items = json['items'];
      return AiCitationChunk([
        if (items is List)
          for (final i in items.whereType<Map<dynamic, dynamic>>())
            AiCitation(
              index: (i['index'] as num?)?.toInt() ?? 0,
              documentId: '${i['documentId']}',
              chunkId: '${i['chunkId']}',
              title: (i['title'] as String?) ?? '',
              page: (i['page'] as num?)?.toInt(),
              snippet: i['snippet'] as String?,
            ),
      ]);
    case 'delta':
      final text = json['text'];
      return text is String ? AiTextChunk(text) : null;
    case 'done':
      final used = json['citationsUsed'];
      return AiDoneChunk(
        finishReason: (json['finishReason'] as String?) ?? 'stop',
        citationsUsed: [
          if (used is List) ...used.whereType<num>().map((n) => n.toInt()),
        ],
        ttftMs: (json['ttftMs'] as num?)?.toInt(),
      );
    case 'error':
      return AiErrorChunk((json['code'] as String?) ?? 'ai.internal');
    case 'moderated':
      return AiModeratedChunk((json['replacement'] as String?) ?? '');
    default:
      return null;
  }
}

@Riverpod(keepAlive: true)
AiRepository aiRepository(Ref ref) => AiApi(ref.watch(apiDioProvider));

@Riverpod(keepAlive: true)
AiChatRepository aiChatRepository(Ref ref) =>
    DioAiChatRepository(ref.watch(apiDioProvider));
