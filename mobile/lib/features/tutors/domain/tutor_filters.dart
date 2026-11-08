// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';

part 'tutor_filters.freezed.dart';

/// Giá trị `sort` của `GET /api/tutors`.
enum TutorSort {
  rating('rating'),
  priceAsc('price_asc'),
  priceDesc('price_desc'),
  experience('experience'),
  newest('newest');

  TutorSort(this.wire);

  final String wire;
}

/// Mốc giá tối đa của thanh trượt (VND/giờ); trượt hết cỡ = không giới hạn.
const int rateSliderMax = 1000000;
const int rateSliderStep = 50000;

/// Bộ lọc tìm gia sư. Bất biến: đổi bộ lọc tạo giá trị mới nên provider
/// (family theo bộ lọc) tự tải lại từ trang 1.
@freezed
abstract class TutorFilters with _$TutorFilters {
  const factory TutorFilters({
    String? q,
    String? subjectId,
    String? gradeLevelId,
    int? minRate,
    int? maxRate,
    double? minRating,

    /// Chỉ `online`/`offline` (không lọc theo `both`).
    TeachingMode? mode,
    String? area,
    @Default(TutorSort.rating) TutorSort sort,
  }) = _TutorFilters;

  const TutorFilters._();

  /// Số bộ lọc đang bật (không tính từ khoá và sắp xếp).
  int get activeCount => [
    subjectId,
    gradeLevelId,
    if (minRate != null || maxRate != null) 'rate',
    minRating,
    mode,
    area,
  ].where((v) => v != null).length;

  /// Tham số query `GET /api/tutors`.
  Map<String, Object?> toQuery({required int page, required int pageSize}) => {
    'sort': sort.wire,
    'page': page,
    'pageSize': pageSize,
    if (subjectId != null) 'subjectId': subjectId,
    if (gradeLevelId != null) 'gradeLevelId': gradeLevelId,
    if (minRate != null) 'minRate': minRate,
    if (maxRate != null) 'maxRate': maxRate,
    if (minRating != null) 'minRating': minRating,
    if (mode != null) 'mode': _modeWire(mode!),
    if (area != null && area!.trim().isNotEmpty) 'area': area!.trim(),
    if (q != null && q!.trim().isNotEmpty) 'q': q!.trim(),
  };

  /// Xoá mọi bộ lọc, giữ từ khoá và sắp xếp.
  TutorFilters cleared() => TutorFilters(q: q, sort: sort);
}

String _modeWire(TeachingMode mode) => switch (mode) {
  TeachingMode.online => 'Online',
  TeachingMode.offline => 'Offline',
  TeachingMode.both => 'Both',
};
