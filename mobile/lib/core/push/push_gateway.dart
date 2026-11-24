// FCM token của firebase_messaging 17 bị đánh dấu deprecated, nhưng bản thay
// thế (FID direct-send) không phải token FCM HTTP v1 mà backend gửi tới.
// ignore_for_file: deprecated_member_use, unnecessary_type_name_in_constructor
// ignore_for_file: async_return_with_no_await

import 'dart:async';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';

/// Cổng tới Firebase Cloud Messaging; test thay bằng bản giả.
abstract class PushGateway {
  /// Khởi tạo Firebase. `false` nếu bản build không có cấu hình Firebase
  /// (thiếu google-services.json) hoặc nền tảng không hỗ trợ: app vẫn chạy,
  /// chỉ không nhận push.
  Future<bool> init();

  /// Xin quyền thông báo (Android 13+) rồi lấy token; `null` nếu bị từ chối.
  Future<String?> requestToken();

  Stream<String> get onTokenRefresh;

  /// Dữ liệu của thông báo mà người dùng vừa bấm khi app đang ở nền.
  Stream<Map<String, String>> get onOpened;

  /// Thông báo đã mở app từ trạng thái tắt hẳn (nếu có).
  Future<Map<String, String>?> initialMessage();

  Future<void> deleteToken();
}

/// Bản dùng khi không có Firebase (test, build không cấu hình).
class NoopPushGateway implements PushGateway {
  const NoopPushGateway();

  @override
  Future<bool> init() async => false;

  @override
  Future<String?> requestToken() async => null;

  @override
  Stream<String> get onTokenRefresh => const Stream.empty();

  @override
  Stream<Map<String, String>> get onOpened => const Stream.empty();

  @override
  Future<Map<String, String>?> initialMessage() async => null;

  @override
  Future<void> deleteToken() async {}
}

class FirebasePushGateway implements PushGateway {
  FirebaseMessaging? _messaging;

  @override
  Future<bool> init() async {
    try {
      if (Firebase.apps.isEmpty) await Firebase.initializeApp();
      _messaging = FirebaseMessaging.instance;
      return true;
    } on Object {
      // Thiếu cấu hình Firebase hoặc plugin không có trên nền tảng này.
      return false;
    }
  }

  static Map<String, String> _data(RemoteMessage m) => {
    for (final e in m.data.entries) e.key: '${e.value}',
  };

  @override
  Future<String?> requestToken() async {
    final messaging = _messaging;
    if (messaging == null) return null;
    final settings = await messaging.requestPermission();
    if (settings.authorizationStatus == AuthorizationStatus.denied) return null;
    return messaging.getToken();
  }

  @override
  Stream<String> get onTokenRefresh =>
      _messaging?.onTokenRefresh ?? const Stream.empty();

  @override
  Stream<Map<String, String>> get onOpened =>
      FirebaseMessaging.onMessageOpenedApp.map(_data);

  @override
  Future<Map<String, String>?> initialMessage() async {
    final m = await _messaging?.getInitialMessage();
    return m == null ? null : _data(m);
  }

  @override
  Future<void> deleteToken() async {
    await _messaging?.deleteToken();
  }
}
