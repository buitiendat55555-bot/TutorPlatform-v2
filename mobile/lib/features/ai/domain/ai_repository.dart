import 'dart:typed_data';

import 'package:dio/dio.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_document.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_status.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/data/dto/tutor_recommendation.dart';

/// Kết quả chuyển giọng nói thành chữ.
class Transcription {
  const new({required this.text, this.durationMs = 0});

  final String text;
  final int durationMs;
}

/// REST của trợ giảng AI (`/api/ai/*`, trừ luồng SSE).
abstract class AiRepository {
  Future<AiStatus> status();

  Future<PagedResult<AiConversation>> conversations({
    required int page,
    required int pageSize,
  });

  Future<AiConversation> createConversation({String? title, String? bookingId});

  Future<AiConversation> conversation(String id);

  Future<void> deleteConversation(String id);

  Future<AiMessagePage> messages(String id, {String? before, int limit = 30});

  Future<PagedResult<LearningDocument>> documents({
    required int page,
    required int pageSize,
    String? bookingId,
  });

  Future<LearningDocument> uploadDocument({
    required Uint8List bytes,
    required String fileName,
    String? bookingId,
  });

  Future<LearningDocument> document(String id);

  Future<void> deleteDocument(String id);

  Future<DocumentChunk> chunk(String documentId, String chunkId);

  /// Văn bản đầy đủ của tài liệu loại ghi chú/văn bản (`GET .../file`, UTF-8).
  /// PDF/DOCX trả tệp nhị phân gốc nên không dùng được cho trình xem.
  Future<String> documentText(String id);

  Future<PagedResult<StudyItemSummary>> studyItems({
    required int page,
    required int pageSize,
    StudyItemKind? kind,
  });

  Future<StudyItem> studyItem(String id);

  Future<void> deleteStudyItem(String id);

  /// Sinh quiz (`kind == quiz`) hoặc flashcard từ tài liệu và/hoặc chủ đề.
  Future<StudyItem> generate({
    required StudyItemKind kind,
    List<String> documentIds = const [],
    String? bookingId,
    String? topic,
    int? count,
    CancelToken? cancelToken,
  });

  Future<QuizAttempt> submitQuiz(String id, List<int> answers);

  Future<TutorRecommendations> recommendTutors(String need);

  Future<Transcription> transcribe(Uint8List wav, {CancelToken? cancelToken});
}
