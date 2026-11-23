// Provider family/thủ công; kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';
import 'package:tutorplatform/features/quiz_battle/data/quiz_battle_api.dart';

const int quizBattlePageSize = 20;

/// Các môn có đủ câu hỏi để đấu.
final quizBattleSubjectsProvider =
    FutureProvider.autoDispose<List<QuizBattleSubject>>((ref) {
      ref.watch(currentUserIdProvider);
      return ref.watch(quizBattleRepositoryProvider).subjects();
    });

/// Môn đang chọn ở sảnh (`null` = mọi môn).
class SelectedBattleSubject extends Notifier<String?> {
  @override
  String? build() => null;

  // ignore: use_setters_to_change_properties, hàm đặt giá trị cho notifier.
  void set(String? key) => state = key;
}

final selectedBattleSubjectProvider =
    NotifierProvider.autoDispose<SelectedBattleSubject, String?>(
      SelectedBattleSubject.new,
    );

/// Lịch sử trận của tôi (mới nhất trước).
class MyMatchesController extends PagedNotifier<MyMatch> {
  @override
  Object? keyOf(MyMatch item) => item.matchId;

  @override
  Future<PagedResult<MyMatch>> fetch(int page) => ref
      .read(quizBattleRepositoryProvider)
      .mine(page: page, pageSize: quizBattlePageSize);
}

final myMatchesProvider =
    AsyncNotifierProvider.autoDispose<MyMatchesController, PagedState<MyMatch>>(
      MyMatchesController.new,
    );

/// Bảng xếp hạng theo kỳ: `week` hoặc `all`.
class LeaderboardController extends PagedNotifier<LeaderboardEntry> {
  new(this.period);

  final String period;

  @override
  Object? keyOf(LeaderboardEntry item) => item.rank;

  @override
  Future<PagedResult<LeaderboardEntry>> fetch(int page) => ref
      .read(quizBattleRepositoryProvider)
      .leaderboard(period: period, page: page, pageSize: quizBattlePageSize);
}

final leaderboardProvider = AsyncNotifierProvider.autoDispose
    .family<LeaderboardController, PagedState<LeaderboardEntry>, String>(
      LeaderboardController.new,
    );
