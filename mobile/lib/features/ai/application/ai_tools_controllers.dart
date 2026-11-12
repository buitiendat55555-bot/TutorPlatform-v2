import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/ai/application/ai_providers.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/data/dto/tutor_recommendation.dart';

/// Sinh quiz/flashcard: chậm (vài chục giây trên CPU) nên cho huỷ bằng
/// `CancelToken`. `state` là `null` khi chưa chạy.
class GenerateController extends Notifier<AsyncValue<StudyItem>?> {
  CancelToken? _token;

  @override
  AsyncValue<StudyItem>? build() {
    ref.onDispose(() => _token?.cancel('left'));
    return null;
  }

  Future<StudyItem?> run({
    required StudyItemKind kind,
    List<String> documentIds = const [],
    String? bookingId,
    String? topic,
    int? count,
  }) async {
    if (state is AsyncLoading) return null;
    final token = _token = CancelToken();
    state = const AsyncLoading();
    try {
      final item = await ref
          .read(aiRepositoryProvider)
          .generate(
            kind: kind,
            documentIds: documentIds,
            bookingId: bookingId,
            topic: topic,
            count: count,
            cancelToken: token,
          );
      state = AsyncData(item);
      ref
        ..invalidate(studyItemsProvider)
        ..invalidate(aiStatusProvider);
      return item;
    } on Object catch (e, st) {
      final cancelled = e is DioException && CancelToken.isCancel(e);
      state = cancelled ? null : AsyncError(AppException.from(e), st);
      return null;
    } finally {
      _token = null;
    }
  }

  void cancel() => _token?.cancel('user');
}

final NotifierProvider<GenerateController, AsyncValue<StudyItem>?>
generateControllerProvider =
    NotifierProvider.autoDispose<GenerateController, AsyncValue<StudyItem>?>(
      GenerateController.new,
    );

/// Gợi ý gia sư bằng mô tả nhu cầu.
class TutorMatchController extends Notifier<AsyncValue<TutorRecommendations>?> {
  @override
  AsyncValue<TutorRecommendations>? build() => null;

  Future<void> run(String need) async {
    if (state is AsyncLoading) return;
    state = const AsyncLoading();
    try {
      final result = await ref
          .read(aiRepositoryProvider)
          .recommendTutors(need.trim());
      state = AsyncData(result);
      ref.invalidate(aiStatusProvider);
    } on Object catch (e, st) {
      state = AsyncError(AppException.from(e), st);
    }
  }
}

final NotifierProvider<TutorMatchController, AsyncValue<TutorRecommendations>?>
tutorMatchControllerProvider =
    NotifierProvider.autoDispose<
      TutorMatchController,
      AsyncValue<TutorRecommendations>?
    >(TutorMatchController.new);
