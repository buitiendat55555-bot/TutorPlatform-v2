import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/entry_window.dart';
import 'package:tutorplatform/features/classroom/domain/lobby_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/media_widgets.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Sảnh chờ: đếm ngược tới giờ mở lớp, xem trước camera, bật/tắt mic/cam,
/// đổi camera, loa ngoài, giải thích + xin quyền. Vào lớp không media vẫn được.
class LobbyView extends ConsumerWidget {
  const new({
    required this.info,
    required this.lobby,
    required this.now,
    required this.onJoin,
    required this.onBack,
    super.key,
  });

  final ClassroomSessionInfo info;
  final LobbyController lobby;
  final DateTime now;
  final VoidCallback onJoin;
  final VoidCallback onBack;

  Future<void> _allow(BuildContext context) async {
    if (await showMediaRationale(context)) await lobby.requestAccess();
  }

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final phase = entryPhase(info, now);
    final open = phase == EntryPhase.open;
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.classroomLobbyTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: onBack,
        ),
      ),
      body: SafeArea(
        child: ListenableBuilder(
          listenable: lobby,
          builder: (context, _) => Column(
            children: [
              Expanded(
                child: ListView(
                  padding: const EdgeInsets.all(AppSpacing.lg),
                  children: [
                    Text(
                      // Lớp nhóm: tên lớp như trong phòng (Đợt 12).
                      info.isGroup
                          ? info.groupTitle ?? info.subjectName
                          : l10n.classroomTitleLine(
                              info.subjectName,
                              info.counterpartName,
                            ),
                      style: theme.textTheme.titleLarge,
                    ),
                    const SizedBox(height: AppSpacing.xs),
                    Text(
                      '${formatDate(info.startsAt)} · '
                      '${formatTime(info.startsAt)} – '
                      '${formatTime(info.endsAt)}',
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: context.appColors.muted,
                      ),
                    ),
                    const SizedBox(height: AppSpacing.lg),
                    _Preview(lobby: lobby),
                    const SizedBox(height: AppSpacing.lg),
                    _PermissionCard(
                      lobby: lobby,
                      onAllow: () => _allow(context),
                      onSettings: lobby.openSettings,
                    ),
                    _EntryStatus(info: info, now: now, phase: phase),
                  ],
                ),
              ),
              // Thanh dưới cố định: nút Vào lớp luôn trong tầm tay.
              Padding(
                padding: const EdgeInsets.fromLTRB(
                  AppSpacing.lg,
                  AppSpacing.sm,
                  AppSpacing.lg,
                  AppSpacing.md,
                ),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    if (!lobby.hasMedia && !lobby.checking) ...[
                      Text(
                        l10n.classroomJoinNoMediaHint,
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: context.appColors.muted,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.sm),
                    ],
                    FilledButton.icon(
                      onPressed: open ? onJoin : null,
                      icon: const Icon(AppIcons.videoCamera, size: 20),
                      label: Text(l10n.classroomJoin),
                    ),
                    if (info.fallbackMeetingUrl != null)
                      TextButton.icon(
                        onPressed: () {
                          final uri = Uri.tryParse(info.fallbackMeetingUrl!);
                          if (uri != null) {
                            ref.read(urlOpenerProvider)(uri).ignore();
                          }
                        },
                        icon: const Icon(AppIcons.globe, size: 18),
                        label: Text(l10n.classroomFallbackLink),
                      ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _Preview extends ConsumerWidget {
  const new({required this.lobby});

  final LobbyController lobby;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final stream = lobby.stream;
    final showVideo = lobby.camOn && stream != null;
    final String caption;
    if (lobby.checking) {
      caption = l10n.classroomChecking;
    } else if (stream != null && !lobby.camOn) {
      caption = l10n.classroomPreviewCameraOff;
    } else {
      caption = l10n.classroomPreviewNoCamera;
    }
    return AspectRatio(
      aspectRatio: 16 / 10,
      child: VideoFrame(
        radius: AppRadius.hero,
        child: Stack(
          fit: StackFit.expand,
          children: [
            if (showVideo)
              ref.watch(videoViewBuilderProvider)(context, stream, mirror: true)
            else
              Center(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      AppIcons.videoCameraSlash,
                      size: 40,
                      color: context.appColors.muted,
                    ),
                    const SizedBox(height: AppSpacing.sm),
                    Text(
                      caption,
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: context.appColors.muted,
                      ),
                    ),
                  ],
                ),
              ),
            Positioned(
              left: 0,
              right: 0,
              bottom: AppSpacing.md,
              child: Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  RoundControl(
                    icon: lobby.micOn
                        ? AppIcons.microphone
                        : AppIcons.microphoneSlash,
                    label: lobby.micOn
                        ? l10n.classroomMicMute
                        : l10n.classroomMicUnmute,
                    off: !lobby.micOn,
                    onPressed: lobby.stream?.hasAudio ?? false
                        ? lobby.toggleMic
                        : null,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  RoundControl(
                    icon: lobby.camOn
                        ? AppIcons.videoCamera
                        : AppIcons.videoCameraSlash,
                    label: lobby.camOn
                        ? l10n.classroomCamOff
                        : l10n.classroomCamOn,
                    off: !lobby.camOn,
                    onPressed: lobby.stream?.hasVideo ?? false
                        ? lobby.toggleCamera
                        : null,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  RoundControl(
                    icon: AppIcons.cameraRotate,
                    label: l10n.classroomSwitchCamera,
                    onPressed: lobby.stream?.hasVideo ?? false
                        ? () => lobby.switchCamera().ignore()
                        : null,
                  ),
                  const SizedBox(width: AppSpacing.md),
                  RoundControl(
                    icon: AppIcons.speakerHigh,
                    label: lobby.speakerOn
                        ? l10n.classroomSpeakerOff
                        : l10n.classroomSpeakerOn,
                    off: !lobby.speakerOn,
                    onPressed: () {
                      lobby.toggleSpeaker();
                      ref
                          .read(audioRouterProvider)
                          .setSpeakerOn(on: lobby.speakerOn)
                          .ignore();
                    },
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _PermissionCard extends StatelessWidget {
  const new({
    required this.lobby,
    required this.onAllow,
    required this.onSettings,
  });

  final LobbyController lobby;
  final VoidCallback onAllow;
  final VoidCallback onSettings;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final problem = lobby.problem;
    if (lobby.checking || lobby.access == null) return const SizedBox.shrink();

    final String? title;
    final String? body;
    VoidCallback? action;
    String? actionLabel;
    if (lobby.needsSettings) {
      title = l10n.classroomPermDeniedTitle;
      body = l10n.classroomPermDeniedBody;
      action = onSettings;
      actionLabel = l10n.classroomOpenSettings;
    } else if (lobby.needsPermission) {
      title = l10n.classroomPermTitle;
      body = lobby.hasMedia
          ? l10n.classroomPermPartialBody
          : l10n.classroomPermBody;
      action = onAllow;
      actionLabel = l10n.classroomPermAllow;
    } else if (problem == MediaProblem.missing) {
      title = null;
      body = l10n.classroomMediaMissing;
    } else if (problem == MediaProblem.pending) {
      title = null;
      body = l10n.classroomMediaPending;
    } else {
      return const SizedBox.shrink();
    }

    return Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.lg),
      child: PaperCard(
        tone: PaperTone.raised,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Icon(
                  lobby.needsSettings ? AppIcons.shieldWarning : AppIcons.info,
                  color: lobby.needsSettings
                      ? context.appColors.warning
                      : theme.colorScheme.primary,
                ),
                const SizedBox(width: AppSpacing.md),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      if (title != null)
                        Text(title, style: theme.textTheme.titleMedium),
                      if (title != null) const SizedBox(height: AppSpacing.xs),
                      Text(body, style: theme.textTheme.bodyMedium),
                    ],
                  ),
                ),
              ],
            ),
            if (action != null && actionLabel != null) ...[
              const SizedBox(height: AppSpacing.md),
              OutlinedButton(onPressed: action, child: Text(actionLabel)),
            ],
          ],
        ),
      ),
    );
  }
}

class _EntryStatus extends StatelessWidget {
  const new({required this.info, required this.now, required this.phase});

  final ClassroomSessionInfo info;
  final DateTime now;
  final EntryPhase phase;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final waiting = phase == EntryPhase.waiting;
    final colors = context.appColors;
    if (!waiting) {
      return PaperCard(
        tone: PaperTone.soft,
        child: Row(
          children: [
            Icon(AppIcons.checkCircle, color: theme.colorScheme.primary),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    l10n.classroomLobbyOpenTitle,
                    style: theme.textTheme.titleMedium,
                  ),
                  const SizedBox(height: AppSpacing.xs),
                  Text(
                    l10n.classroomLobbyOpenBody,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: colors.muted,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
      );
    }
    return PaperCard(
      tone: PaperTone.primary,
      radius: AppRadius.hero,
      child: Row(
        children: [
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  l10n.classroomLobbyWaitingTitle,
                  style: theme.textTheme.titleMedium?.copyWith(
                    color: colors.heroForeground,
                  ),
                ),
                const SizedBox(height: AppSpacing.xs),
                Text(
                  l10n.classroomOpensAt(formatTime(info.canJoinFrom)),
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: colors.heroForeground,
                  ),
                ),
                const SizedBox(height: AppSpacing.sm),
                Text(
                  formatCountdown(info.canJoinFrom.difference(now)),
                  style: theme.textTheme.displayMedium?.copyWith(
                    fontFeatures: AppTypography.tabular,
                    color: colors.heroForeground,
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(width: AppSpacing.sm),
          const Illustration(IllustrationKind.calendar, size: 72),
        ],
      ),
    );
  }
}
