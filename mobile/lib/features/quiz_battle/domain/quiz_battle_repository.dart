import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';

/// `/api/quiz-battle/*` (chỉ học viên).
abstract class QuizBattleRepository {
  Future<List<QuizBattleSubject>> subjects();

  /// Tạo phòng riêng.
  Future<MatchTicket> create({String? subjectKey});

  /// Vào bằng mã (không phân biệt hoa/thường).
  Future<MatchTicket> join(String code);

  /// Ghép nhanh: vào phòng chờ công khai hoặc tạo phòng và chờ.
  Future<MatchTicket> quick({String? subjectKey});

  Future<PagedResult<MyMatch>> mine({required int page, required int pageSize});

  /// [period]: `week` hoặc `all`.
  Future<PagedResult<LeaderboardEntry>> leaderboard({
    required String period,
    required int page,
    required int pageSize,
  });
}
