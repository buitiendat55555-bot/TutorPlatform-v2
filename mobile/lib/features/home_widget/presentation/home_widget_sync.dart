import 'dart:async';

import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/bookings_api.dart';
import 'package:tutorplatform/features/home_widget/data/plugin_home_widget_gateway.dart';
import 'package:tutorplatform/features/home_widget/domain/next_session_widget.dart';
import 'package:tutorplatform/features/notifications/presentation/realtime_binding.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Giữ widget màn hình chính "Buổi học tới" khớp với lịch: đồng bộ lúc mở
/// app, khi quay lại app, khi đổi tài khoản/vai trò và khi có thông báo mới;
/// đăng xuất ⇒ xoá tên người học/gia sư khỏi màn hình chính. Chạm widget ⇒
/// mở lịch học/lịch dạy.
class HomeWidgetSync extends ConsumerStatefulWidget {
  const new({required this.child, super.key});

  final Widget child;

  @override
  ConsumerState<HomeWidgetSync> createState() => _HomeWidgetSyncState();
}

class _HomeWidgetSyncState extends ConsumerState<HomeWidgetSync>
    with WidgetsBindingObserver {
  late final HomeWidgetGateway? _gateway = ref.read(homeWidgetGatewayProvider);
  final AppStrings _strings = lookupAppStrings(const Locale('vi'));
  StreamSubscription<Uri?>? _clicks;
  Future<void>? _running;
  var _again = false;

  @override
  void initState() {
    super.initState();
    final gateway = _gateway;
    if (gateway == null) return;
    WidgetsBinding.instance.addObserver(this);
    ref
      ..listenManual(authControllerProvider, (_, _) => sync())
      ..listenManual(incomingNotificationProvider, (_, _) => sync());
    _clicks = gateway.clicks.listen(_open, onError: (Object _) {});
    WidgetsBinding.instance.addPostFrameCallback((_) async {
      if (!mounted) return;
      sync();
      _open(await gateway.initialLaunch());
    });
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) sync();
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    unawaited(_clicks?.cancel());
    super.dispose();
  }

  void _open(Uri? uri) {
    final route = uri?.queryParameters['route'];
    if (!mounted || route == null || !route.startsWith('/')) return;
    ref.read(routerProvider).go(route);
  }

  /// Gộp các yêu cầu dồn dập thành tối đa một lần chạy tiếp theo.
  void sync() {
    if (_running != null) {
      _again = true;
      return;
    }
    _running = _syncOnce().whenComplete(() {
      _running = null;
      if (_again && mounted) {
        _again = false;
        sync();
      }
    });
  }

  Future<void> _syncOnce() async {
    final gateway = _gateway;
    if (gateway == null) return;
    final auth = ref.read(authControllerProvider);
    switch (auth) {
      case AuthUnknown():
        return; // đang khôi phục phiên: giữ nội dung cũ.
      case AuthAnonymous():
        await gateway.show(signedOutCard(_strings));
      case AuthAuthenticated(:final activeRole):
        if (activeRole == AppRole.admin) {
          await gateway.show(signedOutCard(_strings));
          return;
        }
        final tutor = activeRole == AppRole.tutor;
        try {
          final page = await ref
              .read(bookingsRepositoryProvider)
              .list(
                status: BookingStatus.confirmed,
                page: 1,
                pageSize: 50,
                as: tutor ? 'tutor' : 'student',
              );
          final now = ref.read(homeWidgetClockProvider)();
          await gateway.show(
            nextSessionCard(
              pickNextSession(page.items, now),
              _strings,
              now,
              route: tutor
                  ? AppRoutes.tutorSchedule
                  : AppRoutes.studentSchedule,
            ),
          );
        } on Object catch (e) {
          // Mất mạng: giữ nội dung cũ; widget native tự báo khi buổi đã qua.
          debugPrint('HomeWidgetSync: cannot load (${e.runtimeType})');
        }
    }
  }

  @override
  Widget build(BuildContext context) => widget.child;
}
