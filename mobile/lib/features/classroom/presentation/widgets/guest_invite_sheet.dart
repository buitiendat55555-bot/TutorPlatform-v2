import 'dart:async';

import 'package:flutter/material.dart';
import 'package:qr_flutter/qr_flutter.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_colors.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/core/theme/edged_border.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_repository.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Gia sư bấm "Mời khách" (Đợt 16): mã QR + mã 6 số cho khách mở trang web
/// `/khach/{code}` trên điện thoại. Danh sách khách tự cập nhật mỗi vài giây.
Future<void> showGuestInviteSheet(
  BuildContext context, {
  required ClassroomRepository repository,
  required String sessionId,
  Duration refreshEvery = const Duration(seconds: 5),
}) => showModalBottomSheet<void>(
  context: context,
  isScrollControlled: true,
  showDragHandle: true,
  builder: (ctx) => GuestInviteSheet(
    repository: repository,
    sessionId: sessionId,
    refreshEvery: refreshEvery,
  ),
);

class GuestInviteSheet extends StatefulWidget {
  const new({
    required this.repository,
    required this.sessionId,
    this.refreshEvery = const Duration(seconds: 5),
    super.key,
  });

  final ClassroomRepository repository;
  final String sessionId;
  final Duration refreshEvery;

  @override
  State<GuestInviteSheet> createState() => _GuestInviteSheetState();
}

class _GuestInviteSheetState extends State<GuestInviteSheet> {
  GuestInvite? _invite;
  String? _error;
  bool _busy = true;
  Timer? _poll;

  @override
  void initState() {
    super.initState();
    unawaited(_open());
  }

  @override
  void dispose() {
    _poll?.cancel();
    super.dispose();
  }

  /// Còn lời mời ⇒ dùng lại (khách đang xem không bị mời ra); chưa có ⇒ tạo.
  Future<void> _open() => _run(() async {
    final current = await widget.repository.guestInvite(widget.sessionId);
    return current ??
        await widget.repository.createGuestInvite(widget.sessionId);
  });

  Future<void> _renew() =>
      _run(() => widget.repository.createGuestInvite(widget.sessionId));

  Future<void> _run(Future<GuestInvite> Function() action) async {
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final invite = await action();
      if (!mounted) return;
      setState(() => _invite = invite);
      _poll ??= Timer.periodic(
        widget.refreshEvery,
        (_) => unawaited(_refresh()),
      );
    } on Object catch (e) {
      if (mounted) setState(() => _error = errorMessage(e));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _refresh() async {
    try {
      final invite = await widget.repository.guestInvite(widget.sessionId);
      if (mounted && invite != null) setState(() => _invite = invite);
    } on Object {
      // Lần sau thử lại.
    }
  }

  Future<void> _revoke() async {
    setState(() => _busy = true);
    try {
      await widget.repository.revokeGuestInvite(widget.sessionId);
      if (!mounted) return;
      final messenger = ScaffoldMessenger.maybeOf(context);
      Navigator.pop(context);
      messenger?.showSnackBar(
        SnackBar(content: Text(context.l10n.guestInviteRevoked)),
      );
    } on Object catch (e) {
      if (mounted) {
        setState(() {
          _busy = false;
          _error = errorMessage(e);
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final invite = _invite;
    return SafeArea(
      child: SingleChildScrollView(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.page,
          0,
          AppSpacing.page,
          AppSpacing.lg,
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          mainAxisSize: MainAxisSize.min,
          children: [
            Text(l10n.guestInviteTitle, style: theme.textTheme.titleLarge),
            const SizedBox(height: AppSpacing.xs),
            Text(
              l10n.guestInviteLead,
              style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
            ),
            const SizedBox(height: AppSpacing.md),
            if (_error case final error?)
              Padding(
                padding: const EdgeInsets.only(bottom: AppSpacing.sm),
                child: Text(
                  error,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: theme.colorScheme.error,
                  ),
                ),
              ),
            if (invite == null)
              SizedBox(
                height: 240,
                child: Center(
                  child: _busy
                      ? const CircularProgressIndicator()
                      : FilledButton(
                          onPressed: () => unawaited(_open()),
                          child: Text(l10n.guestInviteRenew),
                        ),
                ),
              )
            else ...[
              _QrCard(invite: invite),
              const SizedBox(height: AppSpacing.md),
              _GuestList(invite: invite),
              const SizedBox(height: AppSpacing.md),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: _busy ? null : () => unawaited(_renew()),
                      icon: const Icon(AppIcons.arrowsClockwise),
                      label: Text(l10n.guestInviteRenew),
                    ),
                  ),
                  const SizedBox(width: AppSpacing.sm),
                  Expanded(
                    child: TextButton(
                      style: TextButton.styleFrom(
                        foregroundColor: theme.colorScheme.error,
                      ),
                      onPressed: _busy ? null : () => unawaited(_revoke()),
                      child: Text(l10n.guestInviteRevoke),
                    ),
                  ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// Thẻ giấy trắng (cả ở chế độ tối, để máy ảnh quét chắc) chứa mã QR + mã số.
class _QrCard extends StatelessWidget {
  const new({required this.invite});

  final GuestInvite invite;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final code = invite.code;
    final spaced = code.length == 6
        ? '${code.substring(0, 3)} ${code.substring(3)}'
        : code;
    const ink = AppColors.light;
    return DecoratedBox(
      decoration: ShapeDecoration(
        color: AppColors.brandPage,
        shape: EdgedBorder(
          radius: AppRadius.card,
          edgeColor: ink.primaryStrong,
          side: const BorderSide(color: AppColors.brandRule),
        ),
      ),
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.md),
        child: Column(
          children: [
            QrImageView(
              data: invite.joinUrl,
              size: 220,
              // Vùng trắng quanh mã (cùng lề thẻ) để máy ảnh nhận ra mép QR.
              padding: const EdgeInsets.all(AppSpacing.sm),
              backgroundColor: AppColors.brandPage,
              errorCorrectionLevel: QrErrorCorrectLevel.M,
              semanticsLabel: l10n.guestInviteQrLabel(code),
              eyeStyle: const QrEyeStyle(
                eyeShape: QrEyeShape.square,
                color: AppColors.brandEdge,
              ),
              // Mô-đun vuông: bản 4.1 mặc định chấm tròn, máy ảnh quét kém hơn.
              dataModuleStyle: QrDataModuleStyle(
                dataModuleShape: QrDataModuleShape.square,
                color: ink.foreground,
              ),
            ),
            const SizedBox(height: AppSpacing.md),
            Text(
              l10n.guestInviteCodeLabel,
              style: theme.textTheme.bodySmall?.copyWith(color: ink.muted),
            ),
            Semantics(
              label: code.split('').join(' '),
              excludeSemantics: true,
              child: Text(
                spaced,
                style: theme.textTheme.displaySmall?.copyWith(
                  color: ink.foreground,
                  fontWeight: FontWeight.w800,
                  letterSpacing: 4,
                  fontFeatures: AppTypography.tabular,
                ),
              ),
            ),
            const SizedBox(height: AppSpacing.xs),
            Wrap(
              alignment: WrapAlignment.center,
              crossAxisAlignment: WrapCrossAlignment.center,
              spacing: AppSpacing.sm,
              children: [
                HandNote(l10n.guestInviteHandNote, size: 20, color: ink.ink),
                Text(
                  l10n.guestInviteExpires(formatTime(invite.expiresAt)),
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: ink.muted,
                    fontFeatures: AppTypography.tabular,
                  ),
                ),
              ],
            ),
            const SizedBox(height: AppSpacing.sm),
            Text(
              l10n.guestInvitePresent,
              textAlign: TextAlign.center,
              style: theme.textTheme.bodySmall?.copyWith(color: ink.muted),
            ),
            SelectableText(
              presentUrl(invite.joinUrl),
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyMedium?.copyWith(color: ink.ink),
            ),
          ],
        ),
      ),
    );
  }
}

/// Đường dẫn màn trình chiếu (Đợt 17): cùng gốc web với link khách.
String presentUrl(String joinUrl) => joinUrl.replaceFirstMapped(
  RegExp(r'/khach/(\d+)$'),
  (m) => '/trinh-chieu/${m.group(1)}',
);

class _GuestList extends StatelessWidget {
  const new({required this.invite});

  final GuestInvite invite;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Icon(AppIcons.usersThree, size: 20, color: colors.muted),
            const SizedBox(width: AppSpacing.xs),
            Text(
              l10n.guestInviteCount(invite.guests.length, invite.maxGuests),
              style: theme.textTheme.titleSmall?.copyWith(
                fontFeatures: AppTypography.tabular,
              ),
            ),
          ],
        ),
        const SizedBox(height: AppSpacing.xs),
        if (invite.guests.isEmpty)
          Text(
            l10n.guestInviteNone,
            style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
          )
        else
          Wrap(
            spacing: AppSpacing.xs,
            runSpacing: AppSpacing.xs,
            children: [
              for (final name in invite.guests)
                Chip(label: Text(name), visualDensity: VisualDensity.compact),
            ],
          ),
      ],
    );
  }
}
