import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';

abstract class ClassroomRepository {
  /// `GET /api/classroom/sessions/{sessionId}`. 404 ⇒ không phải buổi của
  /// mình (IDOR); 400 `classroom.session_unavailable` ⇒ buổi không còn mở.
  Future<ClassroomSessionInfo> session(String sessionId);

  /// `POST /api/classroom/sessions/{sessionId}/live-quiz` (gia sư): AI soạn 3
  /// câu kiểm tra nhanh; trả `LiveQuizDto` thô (kèm đáp án).
  Future<Object?> startLiveQuiz(String sessionId);
}
