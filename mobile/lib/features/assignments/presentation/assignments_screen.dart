import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/auth/auth_controller.dart';
import 'package:tutorplatform/core/auth/auth_state.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/assignments/presentation/assignments_controllers.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_labels.dart';
import 'package:tutorplatform/features/assignments/presentation/widgets/assignment_tile.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/bai-tap`: danh sách bài tập, dùng chung học viên (bài được giao) và gia
/// sư (bài đã giao) theo vai trò đang dùng. Lọc theo trạng thái, cuộn vô hạn.
class AssignmentsScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<AssignmentsScreen> createState() => _AssignmentsScreenState();
}

class _AssignmentsScreenState extends ConsumerState<AssignmentsScreen> {
  AssignmentStatus? _filter;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final auth = ref.watch(authControllerProvider);
    final tutor = auth is AuthAuthenticated && auth.activeRole == AppRole.tutor;
    final list = ref.watch(assignmentsProvider(_filter));

    return Scaffold(
      appBar: AppBar(
        title: Text(
          tutor ? l10n.assignmentsTitleTutor : l10n.assignmentsTitleStudent,
        ),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              context.canPop() ? context.pop() : context.go(AppRoutes.account),
        ),
      ),
      body: SafeArea(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(
                AppSpacing.lg,
                AppSpacing.sm,
                AppSpacing.lg,
                0,
              ),
              child: Text(
                tutor
                    ? l10n.assignmentsDescriptionTutor
                    : l10n.assignmentsDescriptionStudent,
                style: Theme.of(context).textTheme.bodyMedium
                    ?.copyWith(color: context.appColors.muted),
              ),
            ),
            _FilterBar(
              selected: _filter,
              onChanged: (v) => setState(() => _filter = v),
            ),
            Expanded(
              child: list.when(
                loading: () => Semantics(
                  label: l10n.assignmentsLoading,
                  child: const _ListSkeleton(),
                ),
                error: (e, _) => ErrorState(
                  error: e,
                  onRetry: () => ref.invalidate(assignmentsProvider(_filter)),
                ),
                data: (state) {
                  final notifier = ref.read(
                    assignmentsProvider(_filter).notifier,
                  );
                  if (state.items.isEmpty) {
                    return RefreshIndicator(
                      onRefresh: notifier.refresh,
                      child: LayoutBuilder(
                        builder: (context, box) => SingleChildScrollView(
                          physics: const AlwaysScrollableScrollPhysics(),
                          child: SizedBox(
                            height: box.maxHeight,
                            child: EmptyState(
                              icon: AppIcons.clipboardText,
                              title: l10n.assignmentEmptyTitle(
                                _filter,
                                tutor: tutor,
                              ),
                              message: l10n.assignmentEmptyBody(
                                _filter,
                                tutor: tutor,
                              ),
                              actionLabel: tutor && _filter == null
                                  ? l10n.assignmentsToTeaching
                                  : null,
                              onAction: () =>
                                  context.go(AppRoutes.tutorSchedule),
                            ),
                          ),
                        ),
                      ),
                    );
                  }
                  return TickingNow(
                    builder: (context, now) => PagedListView<AssignmentSummary>(
                      items: state.items,
                      hasMore: state.hasMore,
                      onLoadMore: notifier.loadMore,
                      onRefresh: notifier.refresh,
                      footer: state.loadMoreError == null
                          ? null
                          : Center(
                              child: TextButton(
                                onPressed: notifier.loadMore,
                                child: Text(l10n.commonRetry),
                              ),
                            ),
                      itemBuilder: (context, item) => AssignmentTile(
                        assignment: item,
                        now: now,
                        forTutor: tutor,
                      ),
                    ),
                  );
                },
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _FilterBar extends StatelessWidget {
  const new({required this.selected, required this.onChanged});

  final AssignmentStatus? selected;
  final ValueChanged<AssignmentStatus?> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return Semantics(
      container: true,
      label: l10n.assignmentsFilterLabel,
      child: SizedBox(
        height: 64,
        child: ListView.separated(
          scrollDirection: Axis.horizontal,
          padding: const EdgeInsets.symmetric(
            horizontal: AppSpacing.lg,
            vertical: AppSpacing.sm,
          ),
          itemCount: assignmentFilters.length,
          separatorBuilder: (_, _) => const SizedBox(width: AppSpacing.sm),
          itemBuilder: (context, i) {
            final f = assignmentFilters[i];
            return Center(
              child: ConstrainedBox(
                constraints: const BoxConstraints(minHeight: 48),
                child: ChoiceChip(
                  label: Text(l10n.assignmentFilterLabel(f)),
                  selected: selected == f,
                  onSelected: (_) => onChanged(f),
                ),
              ),
            );
          },
        ),
      ),
    );
  }
}

class _ListSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => ListView(
    padding: const EdgeInsets.all(AppSpacing.lg),
    physics: const NeverScrollableScrollPhysics(),
    children: const [
      Skeleton(height: 132),
      SizedBox(height: AppSpacing.md),
      Skeleton(height: 132),
      SizedBox(height: AppSpacing.md),
      Skeleton(height: 132),
    ],
  );
}
