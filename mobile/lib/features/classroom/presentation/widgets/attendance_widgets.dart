import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/classroom/domain/attendance.dart';
import 'package:tutorplatform/features/classroom/domain/attendance_monitor.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Nhắc treo máy (ADR 0030), phía gia sư: đặt ngưỡng và xem từng học viên.
Future<void> showAttendanceSheet(
  BuildContext context, {
  required ClassroomRoomController room,
  required List<Participant> students,
}) => showModalBottomSheet<void>(
  context: context,
  isScrollControlled: true,
  showDragHandle: true,
  builder: (ctx) => AttendanceSheet(room: room, students: students),
);

/// Các câu mô tả tình trạng cần để ý của một học viên.
List<String> attendanceReasons(
  AppStrings l10n,
  StudentAttendance s,
  DateTime now,
) => [
  if (s.leftAlertAt(now))
    switch (s.leftMinutesAt(now)) {
      0 => l10n.attendanceStatusLeftNow,
      final minutes => l10n.attendanceStatusLeft(minutes),
    },
  if (s.report.camera == AttendanceCamera.away)
    l10n.attendanceStatusAway(s.cameraMinutesAt(now)),
  if (s.report.camera == AttendanceCamera.off)
    l10n.attendanceStatusCamOff(s.cameraMinutesAt(now)),
  if (s.report.idle) l10n.attendanceStatusIdle(s.idleMinutesAt(now)),
];

class AttendanceSheet extends StatefulWidget {
  const new({required this.room, required this.students, super.key});

  final ClassroomRoomController room;
  final List<Participant> students;

  @override
  State<AttendanceSheet> createState() => _AttendanceSheetState();
}

class _AttendanceSheetState extends State<AttendanceSheet> {
  late bool _cameraOn;
  late bool _idleOn;
  late bool _exitOn;
  late int _camera;
  late int _idle;
  bool _busy = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    final w = widget.room.attendanceWatch;
    // Lần đầu mở: bật sẵn cả ba với mức gợi ý, gia sư chỉ cần bấm "Bật nhắc".
    _cameraOn = !w.enabled || w.cameraMinutes != null;
    _idleOn = !w.enabled || w.idleMinutes != null;
    _exitOn = !w.enabled || w.appExit;
    _camera = w.cameraMinutes ?? AttendanceLimits.suggestedCameraMinutes;
    _idle = w.idleMinutes ?? AttendanceLimits.suggestedIdleMinutes;
    unawaited(widget.room.refreshAttendance());
  }

  Future<void> _save({
    required int? camera,
    required int? idle,
    required bool exit,
  }) async {
    AppHaptics.important();
    setState(() {
      _busy = true;
      _error = null;
    });
    final error = await widget.room.setAttendanceWatch(
      cameraMinutes: camera,
      idleMinutes: idle,
      appExit: exit,
    );
    if (!mounted) return;
    setState(() {
      _busy = false;
      _error = error;
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return SafeArea(
      child: ConstrainedBox(
        constraints: BoxConstraints(
          maxHeight: MediaQuery.sizeOf(context).height * 0.85,
        ),
        child: ListenableBuilder(
          listenable: widget.room,
          builder: (context, _) {
            final watch = widget.room.attendanceWatch;
            final camera = _cameraOn ? _camera : null;
            final idle = _idleOn ? _idle : null;
            final changed =
                camera != watch.cameraMinutes ||
                idle != watch.idleMinutes ||
                _exitOn != watch.appExit;
            return SingleChildScrollView(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.xl,
                0,
                AppSpacing.xl,
                AppSpacing.xl,
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Text(l10n.attendanceTitle, style: theme.textTheme.titleLarge),
                  const SizedBox(height: AppSpacing.xs),
                  Text(
                    l10n.attendanceLead,
                    style: theme.textTheme.bodyMedium?.copyWith(
                      color: context.appColors.muted,
                    ),
                  ),
                  const SizedBox(height: AppSpacing.lg),
                  _ThresholdRow(
                    label: l10n.attendanceCameraItem,
                    hint: l10n.attendanceCameraHint,
                    enabled: _cameraOn,
                    minutes: _camera,
                    onToggle: (v) => setState(() => _cameraOn = v),
                    onMinutes: (v) => setState(() => _camera = v),
                  ),
                  const Divider(height: AppSpacing.xl),
                  _ThresholdRow(
                    label: l10n.attendanceIdleItem,
                    hint: l10n.attendanceIdleHint,
                    enabled: _idleOn,
                    minutes: _idle,
                    onToggle: (v) => setState(() => _idleOn = v),
                    onMinutes: (v) => setState(() => _idle = v),
                  ),
                  const Divider(height: AppSpacing.xl),
                  _WatchSwitch(
                    label: l10n.attendanceExitItem,
                    hint: l10n.attendanceExitHint,
                    value: _exitOn,
                    onChanged: (v) => setState(() => _exitOn = v),
                  ),
                  if (_error case final error?) ...[
                    const SizedBox(height: AppSpacing.sm),
                    Text(
                      error,
                      style: TextStyle(color: theme.colorScheme.error),
                    ),
                  ],
                  const SizedBox(height: AppSpacing.lg),
                  Row(
                    children: [
                      if (watch.enabled) ...[
                        Expanded(
                          child: OutlinedButton(
                            onPressed: _busy
                                ? null
                                : () => _save(
                                    camera: null,
                                    idle: null,
                                    exit: false,
                                  ),
                            child: Text(l10n.attendanceStop),
                          ),
                        ),
                        const SizedBox(width: AppSpacing.md),
                      ],
                      Expanded(
                        child: FilledButton(
                          onPressed:
                              _busy ||
                                  !changed ||
                                  !(_cameraOn || _idleOn || _exitOn)
                              ? null
                              : () => _save(
                                  camera: camera,
                                  idle: idle,
                                  exit: _exitOn,
                                ),
                          child: Text(
                            watch.enabled
                                ? l10n.attendanceUpdate
                                : l10n.attendanceStart,
                          ),
                        ),
                      ),
                    ],
                  ),
                  if (watch.enabled) ...[
                    const SizedBox(height: AppSpacing.xl),
                    Text(
                      l10n.attendanceStudents,
                      style: theme.textTheme.titleMedium,
                    ),
                    const SizedBox(height: AppSpacing.sm),
                    TickingNow(
                      interval: const Duration(seconds: 10),
                      builder: (context, now) => Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          for (final s in widget.students)
                            _StudentRow(
                              name: s.fullName,
                              present: widget.room.peers.any(
                                (p) => p.userId == s.userId,
                              ),
                              attendance: widget.room.attendance[s.userId],
                              now: now,
                            ),
                        ],
                      ),
                    ),
                    const SizedBox(height: AppSpacing.sm),
                    Text(
                      l10n.attendanceWebNote,
                      style: theme.textTheme.bodySmall?.copyWith(
                        color: context.appColors.muted,
                      ),
                    ),
                  ],
                ],
              ),
            );
          },
        ),
      ),
    );
  }
}

/// Một mục theo dõi: công tắc và số phút (1–60, bước 1 phút dưới 5, bước 5
/// phút từ 5 trở lên).
class _ThresholdRow extends StatelessWidget {
  const new({
    required this.label,
    required this.hint,
    required this.enabled,
    required this.minutes,
    required this.onToggle,
    required this.onMinutes,
  });

  final String label;
  final String hint;
  final bool enabled;
  final int minutes;
  final ValueChanged<bool> onToggle;
  final ValueChanged<int> onMinutes;

  int get _down =>
      math.max(AttendanceLimits.minMinutes, minutes - (minutes > 5 ? 5 : 1));
  int get _up =>
      math.min(AttendanceLimits.maxMinutes, minutes + (minutes >= 5 ? 5 : 1));

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        _WatchSwitch(
          label: label,
          hint: hint,
          value: enabled,
          onChanged: onToggle,
        ),
        if (enabled)
          Row(
            mainAxisAlignment: MainAxisAlignment.end,
            children: [
              IconButton.outlined(
                tooltip: l10n.attendanceDecrease(label),
                onPressed: minutes > AttendanceLimits.minMinutes
                    ? () => onMinutes(_down)
                    : null,
                icon: const Icon(AppIcons.minus),
              ),
              ConstrainedBox(
                constraints: const BoxConstraints(minWidth: 96),
                child: Text(
                  l10n.attendanceMinutes(minutes),
                  textAlign: TextAlign.center,
                  style: theme.textTheme.titleMedium?.copyWith(
                    fontFeatures: AppTypography.tabular,
                  ),
                ),
              ),
              IconButton.outlined(
                tooltip: l10n.attendanceIncrease(label),
                onPressed: minutes < AttendanceLimits.maxMinutes
                    ? () => onMinutes(_up)
                    : null,
                icon: const Icon(AppIcons.plus),
              ),
            ],
          ),
      ],
    );
  }
}

/// Công tắc của một mục theo dõi.
class _WatchSwitch extends StatelessWidget {
  const new({
    required this.label,
    required this.hint,
    required this.value,
    required this.onChanged,
  });

  final String label;
  final String hint;
  final bool value;
  final ValueChanged<bool> onChanged;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return SwitchListTile(
      contentPadding: EdgeInsets.zero,
      title: Text(label, style: theme.textTheme.titleSmall),
      subtitle: Text(
        hint,
        style: theme.textTheme.bodySmall?.copyWith(
          color: context.appColors.muted,
        ),
      ),
      value: value,
      onChanged: onChanged,
    );
  }
}

class _StudentRow extends StatelessWidget {
  const new({
    required this.name,
    required this.present,
    required this.attendance,
    required this.now,
  });

  final String name;
  final bool present;
  final StudentAttendance? attendance;
  final DateTime now;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final a = attendance;
    final (IconData icon, Color color, String text) = switch (a) {
      _ when !present && !(a?.leftAlertAt(now) ?? false) => (
        AppIcons.userCircle,
        colors.muted,
        l10n.attendanceStatusAbsent,
      ),
      null => (AppIcons.hourglass, colors.muted, l10n.attendanceStatusWaiting),
      _ when a.staleAt(now) => (
        AppIcons.hourglass,
        colors.muted,
        l10n.attendanceStatusStale,
      ),
      _ when a.flaggedAt(now) => (
        AppIcons.warningCircle,
        colors.warning,
        attendanceReasons(l10n, a, now).join('\n'),
      ),
      _ when a.report.camera == AttendanceCamera.unavailable => (
        AppIcons.eyeSlash,
        colors.muted,
        l10n.attendanceStatusUnavailable,
      ),
      _ => (AppIcons.checkCircle, colors.success, l10n.attendanceStatusOk),
    };
    return MergeSemantics(
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: AppSpacing.sm),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(icon, size: 22, color: color),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(name, style: theme.textTheme.titleSmall),
                  Text(
                    text,
                    style: theme.textTheme.bodySmall?.copyWith(
                      color: colors.muted,
                      fontFeatures: AppTypography.tabular,
                    ),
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

/// Khung thông báo của nhắc treo máy: cùng kiểu với các dải trong phòng học.
class _NoticeCard extends StatelessWidget {
  const new({
    required this.icon,
    required this.title,
    required this.lines,
    this.warn = false,
    this.action,
    this.below,
    this.close,
  });

  final IconData icon;
  final String title;
  final List<String> lines;
  final bool warn;

  /// Nút cạnh chữ.
  final Widget? action;

  /// Nút dưới chữ (chữ dài, màn hẹp).
  final Widget? below;
  final Widget? close;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final surface = theme.colorScheme.surface;
    final radius = BorderRadius.circular(AppRadius.card);
    return Material(
      color: warn
          ? Color.alphaBlend(colors.warning.withValues(alpha: 0.12), surface)
          : surface,
      shape: RoundedRectangleBorder(
        borderRadius: radius,
        side: BorderSide(
          color: warn ? colors.warning : theme.colorScheme.outline,
        ),
      ),
      child: Padding(
        padding: EdgeInsets.fromLTRB(
          AppSpacing.md,
          AppSpacing.sm,
          action == null && close == null ? AppSpacing.md : AppSpacing.xs,
          AppSpacing.sm,
        ),
        child: Row(
          crossAxisAlignment: below == null
              ? CrossAxisAlignment.center
              : CrossAxisAlignment.start,
          children: [
            Icon(
              icon,
              size: 22,
              color: warn ? colors.warning : theme.colorScheme.primary,
            ),
            const SizedBox(width: AppSpacing.md),
            Expanded(
              child: Semantics(
                container: true,
                liveRegion: true,
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: theme.textTheme.titleSmall),
                    for (final line in lines)
                      Text(
                        line,
                        style: theme.textTheme.bodySmall?.copyWith(
                          fontFeatures: AppTypography.tabular,
                        ),
                      ),
                    if (below case final button?) ...[
                      const SizedBox(height: AppSpacing.sm),
                      button,
                    ],
                  ],
                ),
              ),
            ),
            ?action,
            ?close,
          ],
        ),
      ),
    );
  }
}

/// Dải cảnh báo ở phòng học của GIA SƯ khi có học viên quá ngưỡng. Ẩn được;
/// hiện lại khi có người mới hoặc lý do mới. Rung một lần cho mỗi cảnh báo mới.
class AttendanceAlertBanner extends ConsumerStatefulWidget {
  const new({
    required this.room,
    required this.nameOf,
    required this.onOpen,
    super.key,
  });

  final ClassroomRoomController room;
  final String Function(String userId) nameOf;
  final VoidCallback onOpen;

  @override
  ConsumerState<AttendanceAlertBanner> createState() =>
      _AttendanceAlertBannerState();
}

class _AttendanceAlertBannerState extends ConsumerState<AttendanceAlertBanner> {
  /// Cảnh báo đã rung / đã ẩn: "học viên + lý do". Lý do hết thì quên, để lần
  /// sau báo lại.
  Set<String> _known = {};
  Set<String> _hidden = {};

  /// Hẹn xem lại khi có người vừa rời app mà chưa đủ lâu để cảnh báo.
  Timer? _due;

  DateTime get _now => ref.read(nowProvider)();

  @override
  void initState() {
    super.initState();
    widget.room.addListener(_onRoom);
    _onRoom();
  }

  @override
  void dispose() {
    _due?.cancel();
    widget.room.removeListener(_onRoom);
    super.dispose();
  }

  static Set<String> _keys(StudentAttendance s, DateTime now) => {
    if (s.leftAlertAt(now)) '${s.userId}/left',
    if (s.cameraAlert) '${s.userId}/camera',
    if (s.report.idle) '${s.userId}/idle',
  };

  void _onRoom() {
    final now = _now;
    final keys = <String>{};
    Duration? next;
    for (final s in widget.room.attendance.values) {
      keys.addAll(_keys(s, now));
      final due = s.leftDueIn(now);
      if (due != null && due > Duration.zero && (next == null || due < next)) {
        next = due;
      }
    }
    _due?.cancel();
    _due = next == null ? null : Timer(next, _onRoom);
    if (keys.difference(_known).isNotEmpty) AppHaptics.important();
    _known = keys;
    _hidden = _hidden.intersection(keys);
    if (mounted) setState(() {});
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final asOf = _now;
    final flagged = [
      for (final s in widget.room.attendance.values)
        if (_keys(s, asOf).difference(_hidden).isNotEmpty) s,
    ];
    if (flagged.isEmpty) return const SizedBox.shrink();
    return Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.sm,
        AppSpacing.lg,
        0,
      ),
      child: TickingNow(
        builder: (context, now) {
          final live = [
            for (final s in flagged)
              if (!s.staleAt(now)) s,
          ];
          if (live.isEmpty) return const SizedBox.shrink();
          final one = live.length == 1 ? live.first : null;
          return _NoticeCard(
            icon: AppIcons.warningCircle,
            warn: true,
            title: one != null
                ? l10n.attendanceAlertOne(widget.nameOf(one.userId))
                : l10n.attendanceAlertMany(live.length),
            lines: one != null
                ? attendanceReasons(l10n, one, now)
                : [live.map((s) => widget.nameOf(s.userId)).join(', ')],
            action: TextButton(
              onPressed: widget.onOpen,
              child: Text(l10n.attendanceAlertView),
            ),
            close: IconButton(
              tooltip: l10n.attendanceAlertHide,
              icon: const Icon(AppIcons.close),
              onPressed: () => setState(() => _hidden = {..._known}),
            ),
          );
        },
      ),
    );
  }
}

/// Dải báo cho HỌC VIÊN biết gia sư đã bật nhắc treo máy và app xem những gì.
/// Hiện lại mỗi lần gia sư đổi ngưỡng.
class AttendanceNoticeBanner extends StatefulWidget {
  const new({required this.watch, super.key});

  final AttendanceWatch watch;

  @override
  State<AttendanceNoticeBanner> createState() => _AttendanceNoticeBannerState();
}

class _AttendanceNoticeBannerState extends State<AttendanceNoticeBanner> {
  AttendanceWatch? _acknowledged;

  @override
  Widget build(BuildContext context) {
    final watch = widget.watch;
    if (!watch.enabled || watch == _acknowledged) {
      return const SizedBox.shrink();
    }
    final l10n = context.l10n;
    final camera = watch.cameraMinutes;
    final idle = watch.idleMinutes;
    return Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.sm,
        AppSpacing.lg,
        0,
      ),
      child: _NoticeCard(
        icon: AppIcons.eye,
        title: l10n.attendanceNoticeTitle,
        lines: [
          if (camera != null && idle != null)
            l10n.attendanceNoticeBoth(camera, idle)
          else if (camera != null)
            l10n.attendanceNoticeCamera(camera)
          else if (idle != null)
            l10n.attendanceNoticeIdle(idle),
          if (watch.appExit) l10n.attendanceNoticeExit,
          if (camera != null) l10n.attendanceNoticePrivacy,
        ],
        below: OutlinedButton(
          onPressed: () => setState(() => _acknowledged = watch),
          child: Text(l10n.attendanceNoticeOk),
        ),
      ),
    );
  }
}

/// Lời nhắc nổi trên phòng học của HỌC VIÊN trước khi gia sư được báo.
class AttendancePromptCard extends StatelessWidget {
  const new({
    required this.prompt,
    required this.onStillHere,
    required this.onTurnOnCamera,
    super.key,
  });

  final AttendancePrompt prompt;
  final VoidCallback onStillHere;
  final VoidCallback onTurnOnCamera;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final (
      IconData icon,
      String title,
      String body,
      Widget? action,
    ) = switch (prompt) {
      AttendancePrompt.none => (AppIcons.eye, '', '', null),
      AttendancePrompt.idle => (
        AppIcons.handPalm,
        l10n.attendancePromptIdleTitle,
        l10n.attendancePromptIdleBody,
        FilledButton(
          onPressed: onStillHere,
          child: Text(l10n.attendancePromptIdleAction),
        ),
      ),
      AttendancePrompt.cameraAway => (
        AppIcons.eyes,
        l10n.attendancePromptAwayTitle,
        l10n.attendancePromptAwayBody,
        null,
      ),
      AttendancePrompt.cameraOff => (
        AppIcons.videoCameraSlash,
        l10n.attendancePromptCamOffTitle,
        l10n.attendancePromptCamOffBody,
        FilledButton(
          onPressed: onTurnOnCamera,
          child: Text(l10n.attendancePromptCamOffAction),
        ),
      ),
    };
    if (prompt == AttendancePrompt.none) return const SizedBox.shrink();
    return Align(
      alignment: Alignment.topCenter,
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.md),
        child: _NoticeCard(
          icon: icon,
          warn: true,
          title: title,
          lines: [body],
          below: action,
        ),
      ),
    );
  }
}
