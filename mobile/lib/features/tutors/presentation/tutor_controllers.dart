// Provider thủ công (notifier có tham số bộ lọc); kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/paging/paged_notifier.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_review.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';
import 'package:tutorplatform/features/tutors/data/tutors_api.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';

const int tutorPageSize = 10;
const int reviewPageSize = 5;

/// Kết quả tìm gia sư theo một bộ lọc (family theo bộ lọc ⇒ đổi lọc là tải
/// lại từ trang 1, nội dung cũ được dọn khi không còn ai xem).
class TutorSearchController extends PagedNotifier<TutorSummary> {
  new(this.filters);

  final TutorFilters filters;

  @override
  bool get userScoped => false;

  @override
  Object? keyOf(TutorSummary item) => item.id;

  @override
  Future<PagedResult<TutorSummary>> fetch(int page) => ref
      .read(tutorsRepositoryProvider)
      .search(filters, page: page, pageSize: tutorPageSize);
}

final tutorSearchProvider = AsyncNotifierProvider.autoDispose
    .family<TutorSearchController, PagedState<TutorSummary>, TutorFilters>(
      TutorSearchController.new,
    );

/// Đánh giá của một gia sư, "Xem thêm" nối trang sau.
class TutorReviewsController extends PagedNotifier<TutorReview> {
  new(this.tutorId);

  final String tutorId;

  @override
  bool get userScoped => false;

  @override
  Object? keyOf(TutorReview item) => item.id;

  @override
  Future<PagedResult<TutorReview>> fetch(int page) => ref
      .read(tutorsRepositoryProvider)
      .reviews(tutorId, page: page, pageSize: reviewPageSize);
}

final tutorReviewsProvider = AsyncNotifierProvider.autoDispose
    .family<TutorReviewsController, PagedState<TutorReview>, String>(
      TutorReviewsController.new,
    );

/// Gia sư nổi bật ở trang chủ: `sort=rating&pageSize=4`.
final featuredTutorsProvider = FutureProvider.autoDispose<List<TutorSummary>>((
  ref,
) async {
  final result = await ref
      .watch(tutorsRepositoryProvider)
      .search(const TutorFilters(), page: 1, pageSize: 4);
  return result.items;
});
