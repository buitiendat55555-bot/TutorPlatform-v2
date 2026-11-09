import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:riverpod_annotation/riverpod_annotation.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/chat/data/dto/conversation.dart';
import 'package:tutorplatform/features/chat/data/dto/message.dart';
import 'package:tutorplatform/features/chat/domain/chat_repository.dart';

part 'chat_api.g.dart';

/// Tên enum trên dây (`"Text"`, `"Image"`, `"File"`).
String messageTypeWire(MessageType type) => switch (type) {
  MessageType.text || MessageType.unknown => 'Text',
  MessageType.image => 'Image',
  MessageType.file => 'File',
};

/// `/api/conversations*`.
class ChatApi implements ChatRepository {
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

  static Map<String, Object?> _map(Object? data) =>
      (data! as Map).cast<String, Object?>();

  @override
  Future<Conversation> start({String? tutorId, String? studentId}) => _call(
    () => _dio.post<Object?>(
      '/api/conversations',
      data: {'tutorId': tutorId, 'studentId': studentId},
    ),
    (data) => Conversation.fromJson(_map(data)),
  );

  @override
  Future<PagedResult<Conversation>> conversations({
    required int page,
    required int pageSize,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/conversations',
      queryParameters: {'page': page, 'pageSize': pageSize},
    ),
    (data) => PagedResult.fromJson(data, Conversation.fromJson),
  );

  @override
  Future<MessagePage> messages(
    String conversationId, {
    String? before,
    int limit = 30,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/conversations/$conversationId/messages',
      queryParameters: {'before': ?before, 'limit': limit},
    ),
    (data) => MessagePage.fromJson(_map(data)),
  );

  @override
  Future<ChatMessage> send(
    String conversationId, {
    required MessageType type,
    String? content,
    String? attachmentId,
    String? clientMessageId,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/conversations/$conversationId/messages',
      data: {
        'type': messageTypeWire(type),
        'content': content,
        'attachmentId': attachmentId,
        'clientMessageId': clientMessageId,
      },
    ),
    (data) => ChatMessage.fromJson(_map(data)),
  );

  @override
  Future<void> markRead(String conversationId, String? upToMessageId) => _call(
    () => _dio.post<Object?>(
      '/api/conversations/$conversationId/read',
      data: {'upToMessageId': upToMessageId},
    ),
    (_) {},
  );

  @override
  Future<ChatAttachment> upload(
    String conversationId, {
    required Uint8List bytes,
    required String fileName,
  }) => _call(
    () => _dio.post<Object?>(
      '/api/conversations/$conversationId/attachments',
      data: FormData.fromMap({
        'file': MultipartFile.fromBytes(bytes, filename: fileName),
      }),
    ),
    (data) => ChatAttachment.fromJson(_map(data)),
  );

  @override
  Future<Uint8List> download(String conversationId, String attachmentId) async {
    try {
      final response = await _dio.get<List<int>>(
        '/api/conversations/$conversationId/attachments/$attachmentId',
        options: Options(responseType: ResponseType.bytes),
      );
      return Uint8List.fromList(response.data ?? const []);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }
}

@Riverpod(keepAlive: true)
ChatRepository chatRepository(Ref ref) => ChatApi(ref.watch(apiDioProvider));
