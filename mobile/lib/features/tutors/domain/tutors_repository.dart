import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutors/data/dto/busy_slot.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_detail.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_review.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';

abstract class TutorsRepository {
  Future<PagedResult<TutorSummary>> search(
    TutorFilters filters, {
    required int page,
    required int pageSize,
  });

  /// Ném `AppException` status 404 nếu không có gia sư.
  Future<TutorDetail> detail(String id);

  Future<PagedResult<TutorReview>> reviews(
    String id, {
    required int page,
    required int pageSize,
  });

  /// Khung giờ bận trong [from, to) (UTC).
  Future<List<BusySlot>> busy(String id, DateTime from, DateTime to);
}
