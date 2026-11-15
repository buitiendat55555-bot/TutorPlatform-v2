// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'public_config.freezed.dart';
part 'public_config.g.dart';

/// `PublicConfigDto` của `GET /api/config`: các tham số chính sách công khai.
/// Client chỉ dùng để hiển thị và đặt cửa sổ vào lớp; quyết định thật do API.
@freezed
abstract class PublicConfig with _$PublicConfig {
  const factory PublicConfig({
    required int paymentTimeoutMinutes,
    required int freeCancellationHours,
    required int disputeWindowHours,
    required int classroomJoinBeforeMinutes,
    required int classroomJoinAfterMinutes,
    required String timeZone,
    @Default(2) int minLeadTimeHours,
    @Default(60) int maxAdvanceDays,
  }) = _PublicConfig;

  const PublicConfig._();

  factory PublicConfig.fromJson(Map<String, Object?> json) =>
      _$PublicConfigFromJson(json);

  /// Giá trị mặc định của backend, CHỈ dùng khi chưa tải được `/api/config`
  /// (offline/lỗi). Mốc huỷ và hạn giữ chỗ không dùng giá trị này mà lấy từ DTO.
  static const fallback = PublicConfig(
    paymentTimeoutMinutes: 15,
    freeCancellationHours: 24,
    disputeWindowHours: 24,
    classroomJoinBeforeMinutes: 15,
    classroomJoinAfterMinutes: 30,
    timeZone: 'Asia/Ho_Chi_Minh',
  );

  Duration get joinBefore => Duration(minutes: classroomJoinBeforeMinutes);
  Duration get minLead => Duration(hours: minLeadTimeHours);
  Duration get maxAdvance => Duration(days: maxAdvanceDays);
  Duration get joinAfter => Duration(minutes: classroomJoinAfterMinutes);
}
