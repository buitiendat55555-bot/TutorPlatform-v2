import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/format/money.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/paper_card.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/join_class_button.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/session_review_entry.dart';
import 'package:tutorplatform/features/group_classes/data/group_classes_api.dart';
import 'package:tutorplatform/features/group_classes/presentation/create_group_class_sheet.dart';
import 'package:tutorplatform/features/group_classes/presentation/group_classes_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Cửa sổ vào phòng khớp backend (`ClassroomSettings`: 15 phút trước, 30 phút
/// sau giờ kết thúc).
const Duration groupJoinBefore = Duration(minutes: 15);
const Duration groupJoinAfter = Duration(minutes: 30);

/// `/lop-nhom`: lớp học nhóm. Học viên: tab "Đang mở" (đặt chỗ) + "Lớp của
/// tôi" (vào lớp, huỷ chỗ). Gia sư: lớp mình mở (vào lớp, huỷ lớp) + nút
/// mở lớp.
class GroupClassesScreen extends ConsumerWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final auth = ref.watch(authControllerProvider);
    final tutor = auth is AuthAuthenticated && auth.activeRole == AppRole.tutor;
    final back = IconButton(
      tooltip: l10n.commonBack,
      icon: const Icon(AppIcons.arrowLeft),
      onPressed: () =>
          context.canPop() ? context.pop() : context.go(AppRoutes.account),
    );
    final intro = Padding(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.sm,
        AppSpacing.lg,
        AppSpacing.sm,
      ),
      child: Text(
        tutor ? l10n.groupClassesIntroTutor : l10n.groupClassesIntroStudent,
        style: Theme.of(context).textTheme.bodyMedium
            ?.copyWith(color: context.appColors.muted),
      ),
    );

    if (tutor) {
      return Scaffold(
        appBar: AppBar(leading: back, title: Text(l10n.groupClassesTitle)),
        floatingActionButton: FloatingActionButton.extended(
          onPressed: () => unawaited(showCreateGroupClassSheet(context)),
          icon: const Icon(AppIcons.plus),
          label: Text(l10n.groupClassCreate),
        ),
        body: SafeArea(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              intro,
              Expanded(
                child: _ClassList(
                  provider: myGroupClassesProvider,
                  empty: l10n.groupClassesEmptyMine,
                ),
              ),
            ],
          ),
        ),
      );
    }

    return DefaultTabController(
      length: 2,
      child: Scaffold(
        appBar: AppBar(
          leading: back,
          title: Text(l10n.groupClassesTitle),
          bottom: TabBar(
            tabAlignment: TabAlignment.fill,
            tabs: [
              Tab(text: l10n.groupClassesTabOpen),
              Tab(text: l10n.groupClassesTabMine),
            ],
          ),
        ),
        body: SafeArea(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              intro,
              Expanded(
                child: TabBarView(
                  children: [
                    _ClassList(
                      provider: openGroupClassesProvider,
                      empty: l10n.groupClassesEmptyOpen,
                    ),
                    _ClassList(
                      provider: myGroupClassesProvider,
                      empty: l10n.groupClassesEmptyMine,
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

class _ClassList extends ConsumerWidget {
  const new({required this.provider, required this.empty});

  final FutureProvider<List<GroupClass>> provider;
  final String empty;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final list = ref.watch(provider);
    return list.when(
      loading: () => ListView(
        padding: const EdgeInsets.all(AppSpacing.lg),
        children: const [
          Skeleton(height: 148),
          SizedBox(height: AppSpacing.md),
          Skeleton(height: 148),
        ],
      ),
      error: (e, _) =>
          ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
      data: (items) => RefreshIndicator(
        onRefresh: () => ref.refresh(provider.future),
        child: items.isEmpty
            ? ListView(
                children: [EmptyState(icon: AppIcons.usersThree, title: empty)],
              )
            : ListView.separated(
                padding: const EdgeInsets.fromLTRB(
                  AppSpacing.lg,
                  AppSpacing.sm,
                  AppSpacing.lg,
                  96,
                ),
                itemCount: items.length,
                separatorBuilder: (_, _) =>
                    const SizedBox(height: AppSpacing.md),
                itemBuilder: (_, i) => GroupClassCard(groupClass: items[i]),
              ),
      ),
    );
  }
}

/// Thẻ một lớp nhóm: tên, môn + gia sư, giờ, số chỗ, học phí, thao tác.
class GroupClassCard extends ConsumerStatefulWidget {
  const new({required this.groupClass, super.key});

  final GroupClass groupClass;

  @override
  ConsumerState<GroupClassCard> createState() => _GroupClassCardState();
}

class _GroupClassCardState extends ConsumerState<GroupClassCard> {
  bool _busy = false;

  Future<void> _run(
    Future<void> Function(GroupClassActions a) action,
    String done,
  ) async {
    final messenger = ScaffoldMessenger.of(context);
    setState(() => _busy = true);
    try {
      await action(ref.read(groupClassActionsProvider));
      messenger
        ..hideCurrentSnackBar()
        ..showSnackBar(SnackBar(content: Text(done)));
    } on Object catch (e) {
      messenger
        ..hideCurrentSnackBar()
        ..showSnackBar(SnackBar(content: Text(errorMessage(e))));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _cancel() async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.groupClassCancelTitle),
        content: Text(l10n.groupClassCancelBody),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(l10n.groupClassKeep),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.groupClassCancel),
          ),
        ],
      ),
    );
    if (!(ok ?? false) || !mounted) return;
    await _run((a) => a.cancel(widget.groupClass.id), l10n.groupClassCancelled);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final g = widget.groupClass;
    final now = ref.watch(nowProvider)().toUtc();
    final started = !now.isBefore(g.startsAt);
    final joinable =
        !g.cancelled &&
        g.isMine &&
        !now.isBefore(g.startsAt.subtract(groupJoinBefore)) &&
        now.isBefore(g.endsAt.add(groupJoinAfter));
    final seats = g.seatsLeft > 0
        ? l10n.groupClassSeats(g.seatsLeft, g.capacity)
        : l10n.groupClassFull;
    final price = g.pricePerStudent == 0
        ? l10n.groupClassFree
        : l10n.groupClassPrice(formatVnd(g.pricePerStudent));

    final actions = <Widget>[
      if (joinable)
        FilledButton.icon(
          onPressed: _busy
              ? null
              : () => unawaited(context.push(classroomPath(g.id))),
          icon: const Icon(AppIcons.videoCamera, size: 18),
          label: Text(l10n.groupClassJoin),
        ),
      if (!g.cancelled && !g.isMine && !started && g.seatsLeft > 0)
        FilledButton(
          onPressed: _busy
              ? null
              : () => _run((a) => a.enroll(g.id), l10n.groupClassEnrolled),
          child: Text(l10n.groupClassEnroll),
        ),
      if (!g.cancelled && g.myRole == 'Student' && !started)
        OutlinedButton(
          onPressed: _busy
              ? null
              : () => _run((a) => a.leave(g.id), l10n.groupClassLeft),
          child: Text(l10n.groupClassLeave),
        ),
      if (!g.cancelled && g.amTutor && now.isBefore(g.endsAt))
        OutlinedButton(
          onPressed: _busy ? null : _cancel,
          child: Text(l10n.groupClassCancel),
        ),
    ];

    Widget meta(IconData icon, String text) => Padding(
      padding: const EdgeInsets.only(top: AppSpacing.xs),
      child: Row(
        children: [
          Icon(icon, size: 16, color: colors.muted),
          const SizedBox(width: AppSpacing.sm),
          Expanded(
            child: Text(
              text,
              style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
            ),
          ),
        ],
      ),
    );

    return PaperCard(
      tone: PaperTone.raised,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: Text(g.title, style: theme.textTheme.titleMedium),
              ),
              // Khoảng cách tối thiểu: tiêu đề dài từng dính sát "Còn 1/4 chỗ" (ảnh Đợt 5).
              const SizedBox(width: AppSpacing.md),
              if (g.cancelled)
                Text(
                  l10n.groupClassCancelled,
                  style: theme.textTheme.labelMedium?.copyWith(
                    color: theme.colorScheme.error,
                  ),
                )
              else
                DecoratedBox(
                  decoration: BoxDecoration(
                    color: g.seatsLeft > 0
                        ? colors.primarySoft
                        : colors.surfaceAlt,
                    borderRadius: BorderRadius.circular(AppRadius.pill),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(
                      horizontal: AppSpacing.sm,
                      vertical: AppSpacing.xs,
                    ),
                    child: Text(
                      seats,
                      style: theme.textTheme.labelMedium?.copyWith(
                        color: g.seatsLeft > 0
                            ? theme.colorScheme.primary
                            : colors.muted,
                      ),
                    ),
                  ),
                ),
            ],
          ),
          meta(
            AppIcons.chalkboardTeacher,
            '${g.subjectName} · ${l10n.groupClassBy(g.tutorName)}',
          ),
          meta(
            AppIcons.calendarBlank,
            '${formatDate(g.startsAt)} · '
            '${formatTime(g.startsAt)} – ${formatTime(g.endsAt)}',
          ),
          meta(AppIcons.wallet, price),
          if (g.amTutor)
            meta(
              AppIcons.usersThree,
              g.students.isEmpty
                  ? l10n.groupClassNoStudents
                  : l10n.groupClassStudents(g.students.join(', ')),
            ),
          if (g.description case final d? when d.isNotEmpty)
            Padding(
              padding: const EdgeInsets.only(top: AppSpacing.sm),
              child: Text(
                d,
                maxLines: 3,
                overflow: TextOverflow.ellipsis,
                style: theme.textTheme.bodyMedium,
              ),
            ),
          if (actions.isNotEmpty) ...[
            const SizedBox(height: AppSpacing.md),
            Wrap(
              spacing: AppSpacing.sm,
              runSpacing: AppSpacing.sm,
              children: actions,
            ),
          ],
          // Đợt 7: lớp đã xong ⇒ học viên tạo bài ôn từ lời giảng của buổi.
          if (!g.cancelled && g.myRole == 'Student' && !now.isBefore(g.endsAt))
            SessionReviewEntry(sessionId: g.id, title: g.title),
        ],
      ),
    );
  }
}
