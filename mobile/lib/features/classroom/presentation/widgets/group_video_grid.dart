import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/group_call_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/reactions.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/media_widgets.dart';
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
    final myName = _myName(ref);
    return ListenableBuilder(
      listenable: Listenable.merge([room, call, reactions]),
      builder: (context, _) {
        final present = {for (final p in room.peers) p.userId};
        final raised = reactions.raisedBy.toSet();
        final tiles = <Widget>[
          _Tile(
            name: context.l10n.classroomYou,
            realName: myName,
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
              realName: nameOf(id),
              stream: call.hungUp ? null : call.remoteOf(id),
              view: view,
              isTutor: id == _tutorId,
              handRaised: raised.contains(id),
              status: !present.contains(id)
                  ? context.l10n.groupTileAbsent
                  : call.hungUp
                  ? context.l10n.classroomCallEnded
                  // Đợt 15: người đó báo tắt camera ⇒ không vẽ khung đen.
                  : call.cameraOffOf(id)
                  ? context.l10n.groupTileCameraOff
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

  /// Xếp ô thành hàng (Đợt 12: không còn ô trống lệch): 1 ô toàn khung; 2 ô
  /// hai hàng; số lẻ ≥ 3 thì ô đầu (gia sư/mình) chiếm trọn hàng trên, còn lại
  /// từng cặp; số chẵn ≥ 4 lưới 2 cột.
  @visibleForTesting
  static List<int> rowSizes(int count) {
    if (count <= 0) return const [];
    if (count <= 2) return List.filled(count, 1);
    final rows = <int>[if (count.isOdd) 1];
    for (var left = count.isOdd ? count - 1 : count; left > 0; left -= 2) {
      rows.add(2);
    }
    return rows;
  }

  Widget _grid(List<Widget> tiles) {
    const gap = AppSpacing.sm;
    final rows = rowSizes(tiles.length);
    var i = 0;
    return Column(
      children: [
        for (final (r, size) in rows.indexed) ...[
          if (r > 0) const SizedBox(height: gap),
          Expanded(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                for (var c = 0; c < size; c++) ...[
                  if (c > 0) const SizedBox(width: gap),
                  Expanded(child: tiles[i++]),
                ],
              ],
            ),
          ),
        ],
      ],
    );
  }
}

class _Tile extends StatelessWidget {
  const new({
    required this.name,
    required this.realName,
    required this.stream,
    required this.view,
    required this.isTutor,
    required this.handRaised,
    this.status,
    this.mirror = false,
    this.dimmed = false,
  });

  final String name;

  /// Họ tên thật để vẽ chân dung khi không có hình.
  final String realName;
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
        child: VideoFrame(
          borderColor: handRaised
              ? colors.accent
              : mirror
              ? scheme.primary
              : null,
          borderWidth: handRaised || mirror ? 2 : 1,
          child: Stack(
            fit: StackFit.expand,
            children: [
              if (showVideo)
                view(context, s, mirror: mirror)
              else
                // Đợt 12: trang vở + chân dung vẽ tay theo tên thật (ô của
                // mình vẽ theo tên mình, không theo nhãn "Bạn").
                NoVideoCard(name: realName, status: status, showName: false),
              Positioned(
                left: AppSpacing.xs,
                right: AppSpacing.xs,
                bottom: AppSpacing.xs,
                child: Row(
                  children: [
                    Flexible(
                      child: NamePill(
                        isTutor ? '$name · ${l10n.groupTileTutor}' : name,
                      ),
                    ),
                  ],
                ),
              ),
              if (handRaised)
                const Positioned(
                  top: AppSpacing.xs,
                  right: AppSpacing.xs,
                  child: HandBadge(),
                ),
            ],
          ),
        ),
      ),
    );
  }
}
