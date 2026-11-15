// Provider thủ công (notifier có tham số); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/assignments/data/assignments_api.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';

const int assignmentsPageSize = 10;

/// Danh sách bài tập theo một bộ lọc trạng thái (null = tất cả). Dùng chung
/// học viên và gia sư: API tự lọc theo người gọi.
class AssignmentsController extends PagedNotifier<AssignmentSummary> {
  new(this.status);

  final AssignmentStatus? status;

  @override
  Object? keyOf(AssignmentSummary item) => item.id;

  @override
  Future<PagedResult<AssignmentSummary>> fetch(int page) => ref
      .read(assignmentRepositoryProvider)
      .list(status: status, page: page, pageSize: assignmentsPageSize);
}

final assignmentsProvider = AsyncNotifierProvider.autoDispose
    .family<
      AssignmentsController,
      PagedState<AssignmentSummary>,
      AssignmentStatus?
    >(AssignmentsController.new);

/// Chi tiết một bài tập.
final assignmentDetailProvider = FutureProvider.autoDispose
    .family<Assignment, String>((ref, id) {
      ref.watch(currentUserIdProvider); // dữ liệu theo người dùng
      return ref.watch(assignmentRepositoryProvider).get(id);
    });

/// Thao tác trên bài tập; sau mỗi thao tác làm mới danh sách và chi tiết.
class AssignmentActions {
  const new(this._ref);

  final Ref _ref;

  void _changed(String id) {
    _ref
      ..invalidate(assignmentsProvider)
      ..invalidate(assignmentDetailProvider(id));
  }

  /// Làm mới khi có thông báo bài tập (giao, nộp, chấm).
  void refreshAll() {
    _ref
      ..invalidate(assignmentsProvider)
      ..invalidate(assignmentDetailProvider);
  }

  Future<Assignment> create(
    String bookingId, {
    required String title,
    required String instructions,
    required DateTime dueAt,
  }) async {
    final a = await _ref
        .read(assignmentRepositoryProvider)
        .create(
          bookingId,
          title: title,
          instructions: instructions,
          dueAt: dueAt,
        );
    _changed(a.id);
    return a;
  }

  Future<Assignment> submit(String id, {required String text}) async {
    final a = await _ref
        .read(assignmentRepositoryProvider)
        .submit(id, text: text);
    _changed(id);
    return a;
  }

  Future<Assignment> aiGrade(String id) async {
    final a = await _ref.read(assignmentRepositoryProvider).aiGrade(id);
    _changed(id);
    return a;
  }

  Future<Assignment> grade(
    String id, {
    required double score,
    String? feedback,
  }) async {
    final a = await _ref
        .read(assignmentRepositoryProvider)
        .grade(id, score: score, feedback: feedback);
    _changed(id);
    return a;
  }
}

final assignmentActionsProvider = Provider<AssignmentActions>(
  AssignmentActions.new,
);
