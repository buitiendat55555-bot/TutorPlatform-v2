import 'package:flutter/services.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_repository.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/live_quiz.dart';

/// Kiểm tra nhanh trên app thật: bắt đầu qua REST (AI soạn câu lâu, không giữ
/// lời gọi hub), còn trả lời/lấy trạng thái/dừng qua hub phòng học.
class RoomLiveQuizPort implements LiveQuizPort {
  new({
    required this._repository,
    required this._room,
    required this._sessionId,
  });

  final ClassroomRepository _repository;
  final ClassroomRoomController Function() _room;
  final String _sessionId;

  @override
  Future<Object?> start() => _repository.startLiveQuiz(_sessionId);

  @override
  Future<Object?> answer(String quizId, int questionIndex, int choice) =>
      _room().answerLiveQuiz(quizId, questionIndex, choice);

  @override
  Future<Object?> fetch() => _room().getLiveQuiz();

  @override
  Future<void> stop() => _room().stopLiveQuiz();
}

/// Rung phản hồi của kiểm tra nhanh.
Future<void> liveQuizHaptic(LiveQuizHaptic kind) => switch (kind) {
  LiveQuizHaptic.select => HapticFeedback.selectionClick(),
  LiveQuizHaptic.question => HapticFeedback.lightImpact(),
  LiveQuizHaptic.correct => HapticFeedback.mediumImpact(),
  LiveQuizHaptic.wrong => HapticFeedback.vibrate(),
  LiveQuizHaptic.win => HapticFeedback.heavyImpact(),
};
