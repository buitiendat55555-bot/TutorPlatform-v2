import 'dart:async';

import 'package:flutter/services.dart';

/// Rung nhẹ cho hành động quan trọng (Đợt 17): vào lớp, thanh toán, gửi đặt
/// lịch, xác nhận lịch, bắt đầu phiên tập trung. Android tự bỏ qua khi người
/// dùng tắt "Phản hồi khi chạm" trong Cài đặt; không chặn luồng (không await).
abstract final class AppHaptics {
  /// Số lần đã rung (chỉ để test kiểm, không dùng trong logic).
  static int debugCount = 0;

  static void important() {
    debugCount++;
    unawaited(HapticFeedback.mediumImpact());
  }

  /// Hành động nhỏ (chọn, lật thẻ).
  static void light() {
    debugCount++;
    unawaited(HapticFeedback.lightImpact());
  }
}
