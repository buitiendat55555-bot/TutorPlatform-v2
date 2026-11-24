// Lint `new` primary-constructor của dự án không áp dụng cho lớp này.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/push/push_gateway.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';

final pushGatewayProvider = Provider<PushGateway>(
  (ref) => FirebasePushGateway(),
);

/// Đăng ký/huỷ token FCM của thiết bị với API (`/api/devices/push-token`).
class PushRegistration {
  PushRegistration(this._gateway, this._dio);

  final PushGateway _gateway;
  final Dio _dio;

  StreamSubscription<String>? _refreshSub;
  String? _token;
  bool _available = false;

  /// Gọi sau khi đăng nhập. Mọi lỗi (mạng, bị từ chối quyền, thiếu Firebase)
  /// bị nuốt: push là phần bổ sung, không được làm hỏng đăng nhập.
  Future<void> start() async {
    try {
      _available = await _gateway.init();
      if (!_available) return;
      final token = await _gateway.requestToken();
      if (token != null) await _register(token);
      await _refreshSub?.cancel();
      _refreshSub = _gateway.onTokenRefresh.listen(
        (t) => unawaited(_register(t).catchError((Object _) {})),
      );
    } on Object {
      // Bỏ qua.
    }
  }

  Future<void> _register(String token) async {
    await _dio.put<Object?>(
      '/api/devices/push-token',
      data: {'token': token, 'platform': 'android'},
    );
    _token = token;
  }

  /// Gọi TRƯỚC khi xoá phiên (cần Bearer): gỡ token khỏi tài khoản này để
  /// thiết bị không nhận thông báo của người đã đăng xuất.
  Future<void> stop() async {
    await _refreshSub?.cancel();
    _refreshSub = null;
    final token = _token;
    _token = null;
    if (!_available || token == null) return;
    try {
      await _dio
          .delete<Object?>('/api/devices/push-token', data: {'token': token})
          .timeout(const Duration(seconds: 3));
    } on Object {
      // Server tự gỡ token mất hiệu lực lần gửi tới.
    }
  }
}

final pushRegistrationProvider = Provider<PushRegistration>(
  (ref) => PushRegistration(
    ref.watch(pushGatewayProvider),
    ref.watch(apiDioProvider),
  ),
);

/// Dựng một thông báo tối thiểu từ dữ liệu push để dùng chung
/// `notificationTarget` khi người dùng bấm vào thông báo hệ thống.
NotificationDto notificationFromPush(Map<String, String> data) {
  final typeName = data['type'] ?? '';
  final type = NotificationType.values.firstWhere(
    (t) => t.name.toLowerCase() == typeName.toLowerCase(),
    orElse: () => NotificationType.unknown,
  );
  final now = DateTime.now().toUtc();
  return NotificationDto(
    id: data['notificationId'] ?? '',
    type: type,
    title: '',
    body: '',
    createdAt: now,
    updatedAt: now,
    data: NotificationData(
      bookingId: data['bookingId'],
      sessionId: data['sessionId'],
      conversationId: data['conversationId'],
      messageId: data['messageId'],
      withdrawalId: data['withdrawalId'],
      disputeId: data['disputeId'],
      tutorProfileId: data['tutorProfileId'],
      assignmentId: data['assignmentId'],
    ),
  );
}
