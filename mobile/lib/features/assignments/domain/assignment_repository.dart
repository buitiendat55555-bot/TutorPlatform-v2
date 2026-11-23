import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';

abstract class AssignmentRepository {
  /// Danh sách bài tập của người dùng (học viên: bài được giao; gia sư: bài
  /// đã giao); [status] null = tất cả.
  Future<PagedResult<AssignmentSummary>> list({
    required int page,
    required int pageSize,
    AssignmentStatus? status,
  });

  Future<Assignment> get(String id);

  /// Gia sư giao bài trên một lịch; [dueAt] là mốc UTC ở tương lai.
  Future<Assignment> create(
    String bookingId, {
    required String title,
    required String instructions,
    required DateTime dueAt,
  });

  /// Học viên nộp hoặc nộp lại.
  Future<Assignment> submit(String id, {required String text});

  /// AI chấm sơ bộ (chỉ tham khảo).
  Future<Assignment> aiGrade(String id);

  /// Gia sư chốt điểm cuối.
  Future<Assignment> grade(
    String id, {
    required double score,
    String? feedback,
  });
}
