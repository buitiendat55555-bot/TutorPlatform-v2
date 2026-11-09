import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/app_scaffold.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/entry_window.dart';
import 'package:tutorplatform/features/classroom/domain/lobby_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';
import 'package:tutorplatform/features/classroom/presentation/lobby_view.dart';
import 'package:tutorplatform/features/classroom/presentation/room_view.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Phòng học `/phong-hoc/:sessionId`: tải thông tin buổi, sảnh chờ, rồi phòng.
class ClassroomScreen extends ConsumerWidget {
  const new({required this.sessionId, super.key});

  final String sessionId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final session = ref.watch(classroomSessionProvider(sessionId));
    return session.when(
      loading: () => AppScaffold(
        title: l10n.classroomLobbyTitle,
        showBack: true,
        body: const _LoadingBody(),
      ),
      error: (error, _) {
        final code = error is AppException ? error.code : null;
        if (code == 'classroom.session_unavailable') {
          return _EndedBody(message: l10n.classroomEndedUnavailable);
        }
        final notFound = error is AppException && error.status == 404;
        return AppScaffold(
          title: l10n.classroomLobbyTitle,
          showBack: true,
          body: notFound
              ? EmptyState(
                  icon: AppIcons.warningCircle,
                  title: l10n.classroomNotFound,
                  actionLabel: l10n.classroomBackToSchedule,
                  onAction: () => _home(context),
                )
              : ErrorState(
                  error: error,
                  onRetry: () =>
                      ref.invalidate(classroomSessionProvider(sessionId)),
                ),
        );
      },
      data: (info) => _Flow(info: info),
    );
  }
}

void _home(BuildContext context) {
  if (context.canPop()) {
    context.pop();
  } else {
    context.go('/hoc-vien/lich-hoc');
  }
}

class _LoadingBody extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Skeleton(width: 220, height: 28),
        SizedBox(height: AppSpacing.sm),
        Skeleton(width: 160),
        SizedBox(height: AppSpacing.lg),
        Skeleton(height: 220, radius: AppRadius.card),
      ],
    ),
  );
}

class _EndedBody extends StatelessWidget {
  const new({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return AppScaffold(
      showBack: true,
      onBack: () => _home(context),
      body: EmptyState(
        icon: AppIcons.check,
        title: l10n.classroomEndedTitle,
        message: message,
        actionLabel: l10n.classroomBackToSchedule,
        onAction: () => _home(context),
      ),
    );
  }
}

/// Sảnh → phòng. Giữ [LobbyController] suốt vòng đời để luồng xem trước chuyển
/// sang phòng mà không phải mở lại camera.
class _Flow extends ConsumerStatefulWidget {
  const new({required this.info});

  final ClassroomSessionInfo info;

  @override
  ConsumerState<_Flow> createState() => _FlowState();
}

class _FlowState extends ConsumerState<_Flow> with WidgetsBindingObserver {
  late final LobbyController _lobby;
  Timer? _timer;
  late DateTime _now;
  MediaStreamHandle? _media;
  bool _entered = false;
  bool _refetched = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _lobby = LobbyController(
      permissions: ref.read(mediaPermissionServiceProvider),
      source: ref.read(localMediaSourceProvider),
    );
    unawaited(_lobby.init());
    _now = ref.read(nowProvider)().toUtc();
    _timer = Timer.periodic(const Duration(seconds: 1), (_) => _tick());
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _timer?.cancel();
    _lobby.dispose();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    // Quay lại từ cài đặt hệ thống: kiểm lại quyền.
    if (state == AppLifecycleState.resumed && !_entered) {
      unawaited(_lobby.refresh());
    }
  }

  void _tick() {
    if (!mounted || _entered) return;
    setState(() => _now = ref.read(nowProvider)().toUtc());
    // Tới giờ mở lớp mà server chưa xác nhận: hỏi lại (canJoinNow do server).
    final info = widget.info;
    if (!_refetched && !info.canJoinNow && !_now.isBefore(info.canJoinFrom)) {
      _refetched = true;
      ref.invalidate(classroomSessionProvider(info.sessionId));
    }
  }

  void _join() {
    _media = _lobby.takeMedia();
    setState(() => _entered = true);
  }

  @override
  Widget build(BuildContext context) {
    final info = widget.info;
    if (_entered) {
      return RoomView(
        info: info,
        myId: ref.watch(currentUserIdProvider) ?? '',
        media: _media,
        onLeft: () => _home(context),
      );
    }
    if (entryPhase(info, _now) == EntryPhase.ended) {
      return _EndedBody(message: context.l10n.classroomEndedBody);
    }
    return LobbyView(
      info: info,
      lobby: _lobby,
      now: _now,
      onJoin: _join,
      onBack: () => _home(context),
    );
  }
}
