import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:permission_handler/permission_handler.dart';

/// Quyền thiết bị cần cho phòng học.
enum MediaPermission { camera, microphone }

/// Trạng thái quyền, đã chuẩn hoá khỏi `permission_handler`.
enum PermissionResult {
  granted,

  /// Chưa hỏi hoặc vừa bị từ chối (hỏi lại được).
  denied,

  /// Từ chối vĩnh viễn hoặc bị hạn chế bởi hệ điều hành: chỉ mở được cài đặt.
  permanentlyDenied,
}

/// Cổng tới hệ điều hành; test thay bằng bản giả.
abstract class PermissionGateway {
  Future<PermissionResult> status(MediaPermission permission);
  Future<PermissionResult> request(MediaPermission permission);
  Future<bool> openSettings();
}

/// Quyền camera + micro tại một thời điểm.
@immutable
class MediaAccess {
  const new({required this.camera, required this.microphone});

  final PermissionResult camera;
  final PermissionResult microphone;

  bool get cameraGranted => camera == PermissionResult.granted;
  bool get microphoneGranted => microphone == PermissionResult.granted;
  bool get allGranted => cameraGranted && microphoneGranted;
  bool get anyGranted => cameraGranted || microphoneGranted;

  /// Có quyền bị từ chối vĩnh viễn: phải dẫn người dùng vào cài đặt.
  bool get needsSettings =>
      camera == PermissionResult.permanentlyDenied ||
      microphone == PermissionResult.permanentlyDenied;

  PermissionResult of(MediaPermission p) =>
      p == MediaPermission.camera ? camera : microphone;
}

/// Kiểm tra / xin quyền. Quy trình đúng chuẩn: màn hình tự giải thích lý do
/// TRƯỚC (rationale), chỉ khi người dùng đồng ý mới gọi [request]; kiểm tra
/// ([check]) thì không bao giờ hiện hộp thoại hệ thống.
class MediaPermissionService {
  const new(this._gateway);

  final PermissionGateway _gateway;

  Future<MediaAccess> check() async => MediaAccess(
    camera: await _gateway.status(MediaPermission.camera),
    microphone: await _gateway.status(MediaPermission.microphone),
  );

  /// Xin các quyền chưa có (hiện hộp thoại hệ thống), trả trạng thái mới.
  /// Quyền đã bị từ chối vĩnh viễn không được hỏi lại (hệ điều hành bỏ qua).
  Future<MediaAccess> request() async {
    var cam = await _gateway.status(MediaPermission.camera);
    var mic = await _gateway.status(MediaPermission.microphone);
    if (cam == PermissionResult.denied) {
      cam = await _gateway.request(MediaPermission.camera);
    }
    if (mic == PermissionResult.denied) {
      mic = await _gateway.request(MediaPermission.microphone);
    }
    return MediaAccess(camera: cam, microphone: mic);
  }

  Future<bool> openSettings() => _gateway.openSettings();
}

/// Cài đặt thật bằng `permission_handler`.
class PermissionHandlerGateway implements PermissionGateway {
  const new();

  Permission _map(MediaPermission p) => switch (p) {
    MediaPermission.camera => Permission.camera,
    MediaPermission.microphone => Permission.microphone,
  };

  PermissionResult _result(PermissionStatus s) {
    if (s.isGranted || s.isLimited) return PermissionResult.granted;
    if (s.isPermanentlyDenied || s.isRestricted) {
      return PermissionResult.permanentlyDenied;
    }
    return PermissionResult.denied;
  }

  @override
  Future<PermissionResult> status(MediaPermission permission) async =>
      _result(await _map(permission).status);

  @override
  Future<PermissionResult> request(MediaPermission permission) async =>
      _result(await _map(permission).request());

  @override
  Future<bool> openSettings() => openAppSettings();
}

final permissionGatewayProvider = Provider<PermissionGateway>(
  (ref) => const PermissionHandlerGateway(),
);

final mediaPermissionServiceProvider = Provider<MediaPermissionService>(
  (ref) => MediaPermissionService(ref.watch(permissionGatewayProvider)),
);
