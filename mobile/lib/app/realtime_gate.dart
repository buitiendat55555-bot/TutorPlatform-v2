import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/app/navigation.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/push/push_registration.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';
import 'package:tutorplatform/features/notifications/presentation/notifications_controller.dart';
import 'package:tutorplatform/features/notifications/presentation/realtime_binding.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Khoá ScaffoldMessenger gốc để hiện snackbar từ bất kỳ màn nào.
final rootMessengerKeyProvider = Provider<GlobalKey<ScaffoldMessengerState>>(
  (ref) => GlobalKey<ScaffoldMessengerState>(),
);

/// Snackbar báo có thông báo mới, tự ẩn sau 5 giây kể cả khi có nút "Xem".
///
/// Đợt 19: Flutter giữ mãi snackbar có nút (`persist` mặc định `true` khi có
/// `action`) ⇒ "Bài ôn đã sẵn sàng · Xem" nằm đè nút "Gợi ý tiếp" ở đáy màn
/// chụp bài tập tới khi người dùng bấm "Xem".
SnackBar notificationSnackBar({
  required String title,
  required String viewLabel,
  VoidCallback? onView,
}) => SnackBar(
  content: Text(title, maxLines: 2, overflow: TextOverflow.ellipsis),
  duration: const Duration(seconds: 5),
  persist: false,
  action: onView == null
      ? null
      : SnackBarAction(label: viewLabel, onPressed: onView),
);

/// Ngắt hub sau chừng này khi app ở nền (Android giết socket nền, tiết kiệm
/// pin); quay lại thì nối lại + tải lại.
final hubPauseDelayProvider = Provider<Duration>(
  (ref) => const Duration(seconds: 30),
);

/// Cổng realtime của ứng dụng, bọc quanh router:
/// - đã đăng nhập ⇒ giữ hub thông báo mở, nối sự kiện vào cache, hiện snackbar
///   "Xem" khi có thông báo mới;
/// - đăng xuất ⇒ ngắt MỌI hub (kết nối của phiên sau là mới);
/// - vòng đời: `paused` quá [hubPauseDelayProvider] ⇒ ngắt; `resumed` ⇒ nối
///   lại (các màn tải lại qua `HubManager.reconnects`).
class RealtimeGate extends ConsumerStatefulWidget {
  const new({required this.child, super.key});

  final Widget child;

  @override
  ConsumerState<RealtimeGate> createState() => _RealtimeGateState();
}

class _RealtimeGateState extends ConsumerState<RealtimeGate>
    with WidgetsBindingObserver {
  Timer? _pauseTimer;
  bool _hubsPaused = false;

  StreamSubscription<Map<String, String>>? _pushOpenedSub;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    // Phiên đã khôi phục sẵn lúc mở app (không có thay đổi để listen bắt).
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted && ref.read(currentUserIdProvider) != null) {
        unawaited(_startPush());
      }
    });
  }

  /// Bấm thông báo đẩy (từ nền hoặc app tắt hẳn) ⇒ mở đúng màn.
  void _openFromPush(Map<String, String> data) {
    final auth = ref.read(authControllerProvider);
    if (auth is! AuthAuthenticated) return;
    final target = notificationTarget(
      notificationFromPush(data),
      auth.activeRole,
    );
    if (target != null) {
      unawaited(openLocation<void>(ref.read(routerProvider), target));
    }
  }

  Future<void> _startPush() async {
    await ref.read(pushRegistrationProvider).start();
    final gateway = ref.read(pushGatewayProvider);
    await _pushOpenedSub?.cancel();
    _pushOpenedSub = gateway.onOpened.listen(_openFromPush);
    final initial = await gateway.initialMessage();
    if (initial != null) _openFromPush(initial);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _pauseTimer?.cancel();
    unawaited(_pushOpenedSub?.cancel());
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    final manager = ref.read(hubManagerProvider);
    switch (state) {
      case AppLifecycleState.paused:
        _pauseTimer?.cancel();
        _pauseTimer = Timer(ref.read(hubPauseDelayProvider), () {
          _hubsPaused = true;
          manager.pauseAll();
        });
      case AppLifecycleState.resumed:
        _pauseTimer?.cancel();
        _pauseTimer = null;
        if (_hubsPaused) {
          _hubsPaused = false;
          manager.resumeAll();
        }
      case AppLifecycleState.inactive ||
          AppLifecycleState.hidden ||
          AppLifecycleState.detached:
        break;
    }
  }

  void _showSnack(NotificationDto n) {
    final messenger = ref.read(rootMessengerKeyProvider).currentState;
    if (messenger == null) return;
    final auth = ref.read(authControllerProvider);
    final role = auth is AuthAuthenticated ? auth.activeRole : null;
    final target = notificationTarget(n, role);
    final l10n = context.l10n;
    messenger
      ..hideCurrentSnackBar()
      ..showSnackBar(
        notificationSnackBar(
          title: n.title,
          viewLabel: l10n.notificationsView,
          onView: target == null
              ? null
              : () {
                  unawaited(
                    ref.read(notificationsProvider.notifier).markRead(n.id),
                  );
                  unawaited(
                    openLocation<void>(ref.read(routerProvider), target),
                  );
                },
        ),
      );
  }

  @override
  Widget build(BuildContext context) {
    final userId = ref.watch(currentUserIdProvider);
    if (userId != null) {
      ref
        ..watch(hubLeaseProvider(HubName.notifications))
        ..watch(realtimeBinderProvider);
    }
    ref
      ..listen(currentUserIdProvider, (previous, next) {
        if (previous != null && previous != next) {
          ref.read(hubManagerProvider).stopAll();
        }
        if (next != null && next != previous) unawaited(_startPush());
      })
      ..listen(incomingNotificationProvider, (_, next) {
        if (next != null) _showSnack(next);
      });
    return widget.child;
  }
}
