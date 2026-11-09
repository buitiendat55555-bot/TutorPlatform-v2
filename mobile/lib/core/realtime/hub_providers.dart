// Provider family: kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'dart:async';

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_manager.dart';
import 'package:tutorplatform/core/realtime/signalr_hub_connection.dart';

/// Nhà máy dựng kết nối; test thay bằng `FakeHubFactory`.
final hubFactoryProvider = Provider<HubFactory>((ref) => createSignalRHub);

/// Bộ quản lý kết nối dùng chung. `accessToken` luôn lấy token còn hạn từ
/// `TokenRefresher` (refresh nếu còn < 60 giây).
final hubManagerProvider = Provider<HubManager>((ref) {
  final manager = HubManager(
    factory: ref.watch(hubFactoryProvider),
    accessToken: () => ref.read(tokenRefresherProvider).validAccessToken(),
  );
  ref.onDispose(() => unawaited(manager.dispose()));
  return manager;
});

/// Trạng thái kết nối của một hub (cho dải "Đang kết nối lại…").
final hubStatusProvider = StreamProvider.autoDispose.family<HubStatus, HubName>(
  (ref, name) async* {
    final manager = ref.watch(hubManagerProvider);
    yield manager.statusOf(name);
    await for (final change in manager.statusChanges) {
      if (change.$1 == name) yield change.$2;
    }
  },
);

/// Giữ hub mở chừng nào còn người `watch` (đếm tham chiếu); autoDispose nhả.
final hubLeaseProvider = Provider.autoDispose.family<void, HubName>((
  ref,
  name,
) {
  final release = ref.watch(hubManagerProvider).acquire(name);
  ref.onDispose(release);
});
