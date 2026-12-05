import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/format/name_initial.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/group_call_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Lưới video của lớp nhóm (≤ 5 ô: mình + tối đa 4 người). Ô của gia sư đứng
/// đầu và có nhãn "Gia sư"; học viên đang giơ tay có biểu tượng bàn tay. Người
/// trong danh sách lớp chưa vào phòng hiện ô mờ "Chưa vào lớp".
class GroupVideoGrid extends ConsumerWidget {
  const new({
    required this.room,
    required this.call,
    required this.info,
    required this.myId,
    required this.reactions,
    required this.nameOf,
    required this.controls,
    super.key,
  });

  final ClassroomRoomController room;
  final GroupCallController call;
  final ClassroomSessionInfo info;
  final String myId;
  final ReactionsController reactions;
  final String Function(String userId) nameOf;
  final Widget controls;

  String get _tutorId => info.isTutor ? myId : info.counterpartId;

  /// Tên thật của mình cho chữ trên ảnh đại diện (nhãn ô vẫn là "Bạn"): theo
  /// danh sách lớp như mọi người thấy; thiếu thì lấy tên tài khoản đăng nhập.
  String _myName(WidgetRef ref) {
    for (final m in info.members) {
      if (m.userId == myId && m.fullName.trim().isNotEmpty) return m.fullName;
    }
    final auth = ref.watch(authControllerProvider);
    return auth is AuthAuthenticated ? auth.user.fullName : '';
  }

  /// Thứ tự ô: gia sư, rồi học viên theo danh sách lớp, rồi người có mặt mà
  /// danh sách chưa có (vừa đặt chỗ sau khi mở phòng).
  List<String> _others() {
    final present = {for (final p in room.peers) p.userId};
    final ordered = <String>[
      if (!info.isTutor) _tutorId,
      for (final m in info.members)
        if (m.userId != myId && m.userId != _tutorId) m.userId,
    ];
    for (final id in present) {
      if (!ordered.contains(id)) ordered.add(id);
    }
    return ordered.take(maxMeshPeers).toList();
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final view = ref.watch(videoViewBuilderProvider);
    final myInitial = nameInitial(_myName(ref));
    return ListenableBuilder(
      listenable: Listenable.merge([room, call, reactions]),
      builder: (context, _) {
        final present = {for (final p in room.peers) p.userId};
        final raised = reactions.raisedBy.toSet();
        final tiles = <Widget>[
          _Tile(
            name: context.l10n.classroomYou,
            initial: myInitial,
            stream: call.camOn ? call.localStream : null,
            view: view,
            mirror: true,
            isTutor: info.isTutor,
            status: call.hasLocalVideo && call.camOn
                ? null
                : context.l10n.groupTileCameraOff,
            handRaised: !info.isTutor && reactions.handRaised,
          ),
          for (final id in _others())
            _Tile(
              name: nameOf(id),
              initial: nameInitial(nameOf(id)),
              stream: call.hungUp ? null : call.remoteOf(id),
              view: view,
              isTutor: id == _tutorId,
              handRaised: raised.contains(id),
              status: !present.contains(id)
                  ? context.l10n.groupTileAbsent
                  : call.hungUp
                  ? context.l10n.classroomCallEnded
                  : call.remoteOf(id)?.hasVideo ?? false
                  ? null
                  : call.connectingTo(id) || call.remoteOf(id) == null
                  ? context.l10n.classroomVideoConnecting
                  : context.l10n.groupTileCameraOff,
              dimmed: !present.contains(id),
            ),
        ];
        return Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            children: [
              Expanded(child: _grid(tiles)),
              const SizedBox(height: AppSpacing.lg),
              controls,
            ],
          ),
        );
      },
    );
  }

  /// 1 ô: toàn khung; 2: hai hàng; 3–4: lưới 2×2; 5: 2×3.
  Widget _grid(List<Widget> tiles) => LayoutBuilder(
    builder: (context, box) {
      final count = tiles.length;
      final columns = count <= 2 ? 1 : 2;
      final rows = (count / columns).ceil();
      const gap = AppSpacing.sm;
      final width = (box.maxWidth - gap * (columns - 1)) / columns;
      final height = (box.maxHeight - gap * (rows - 1)) / rows;
      return Wrap(
        spacing: gap,
        runSpacing: gap,
        children: [
          for (final t in tiles)
            SizedBox(
              width: width,
              height: height.clamp(48, double.infinity),
              child: t,
            ),
        ],
      );
    },
  );
}

class _Tile extends StatelessWidget {
  const new({
    required this.name,
    required this.initial,
    required this.stream,
    required this.view,
    required this.isTutor,
    required this.handRaised,
    this.status,
    this.mirror = false,
    this.dimmed = false,
  });

  final String name;

  /// Chữ trên ảnh đại diện khi không có hình (chữ đầu của tên).
  final String initial;
  final MediaStreamHandle? stream;
  final VideoViewBuilder view;
  final bool isTutor;
  final bool handRaised;
  final String? status;
  final bool mirror;
  final bool dimmed;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final colors = context.appColors;
    final s = stream;
    final showVideo = s != null && s.hasVideo && status == null;
    final label = [
      name,
      if (isTutor) l10n.groupTileTutor,
      if (handRaised) l10n.groupTileHand,
      ?status,
    ].join(', ');
    return Semantics(
      label: label,
      excludeSemantics: true,
      child: Opacity(
        opacity: dimmed ? 0.6 : 1,
        child: ClipRRect(
          borderRadius: BorderRadius.circular(AppRadius.control),
          child: DecoratedBox(
            decoration: BoxDecoration(
              color: scheme.surface,
              border: Border.all(
                color: handRaised ? colors.accent : scheme.outline,
                width: handRaised ? 2 : 1,
              ),
              borderRadius: BorderRadius.circular(AppRadius.control),
            ),
            child: Stack(
              fit: StackFit.expand,
              children: [
                if (showVideo)
                  view(context, s, mirror: mirror)
                else
                  Center(
                    child: Padding(
                      padding: const EdgeInsets.all(AppSpacing.sm),
                      child: Column(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          CircleAvatar(
                            radius: 20,
                            backgroundColor: scheme.primary.withValues(
                              alpha: 0.12,
                            ),
                            child: Text(
                              initial,
                              style: theme.textTheme.titleMedium?.copyWith(
                                color: scheme.primary,
                              ),
                            ),
                          ),
                          if (status case final text?) ...[
                            const SizedBox(height: AppSpacing.xs),
                            Text(
                              text,
                              maxLines: 2,
                              overflow: TextOverflow.ellipsis,
                              textAlign: TextAlign.center,
                              style: theme.textTheme.bodySmall?.copyWith(
                                color: colors.muted,
                              ),
                            ),
                          ],
                        ],
                      ),
                    ),
                  ),
                Positioned(
                  left: AppSpacing.xs,
                  right: AppSpacing.xs,
                  bottom: AppSpacing.xs,
                  child: Row(
                    children: [
                      Flexible(
                        child: Container(
                          padding: const EdgeInsets.symmetric(
                            horizontal: AppSpacing.xs,
                            vertical: 2,
                          ),
                          decoration: BoxDecoration(
                            color: scheme.surface.withValues(alpha: 0.85),
                            borderRadius: BorderRadius.circular(4),
                          ),
                          child: Text(
                            isTutor ? '$name · ${l10n.groupTileTutor}' : name,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: theme.textTheme.labelSmall,
                          ),
                        ),
                      ),
                      if (handRaised) ...[
                        const SizedBox(width: AppSpacing.xs),
                        Icon(AppIcons.hand, size: 18, color: colors.accent),
                      ],
                    ],
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
