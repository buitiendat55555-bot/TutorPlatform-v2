import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/paged_list_view.dart';
import 'package:tutorplatform/core/widgets/scroll_hint_tab_bar.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/core/widgets/ticking_now.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/dto/booking_summary.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_tile.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/review_sheet.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/hoc-vien/lich-hoc`: bốn tab Sắp tới / Chờ xác nhận / Đã xong / Đã huỷ,
/// mỗi tab gọi API với đúng một `status`.
class MyBookingsScreen extends StatefulWidget {
  const new({super.key});

  @override
  State<MyBookingsScreen> createState() => _MyBookingsScreenState();
}

class _MyBookingsScreenState extends State<MyBookingsScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabs = TabController(
    length: BookingTab.values.length,
    vsync: this,
  )..addListener(() => setState(() {}));
  EndedKind _ended = EndedKind.cancelled;

  @override
  void dispose() {
    _tabs.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final tab = BookingTab.values[_tabs.index];
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.bookingsTitle),
        actions: const [NotificationBell()],
        bottom: ScrollHintTabBar(
          tabBar: TabBar(
            controller: _tabs,
            isScrollable: true,
            labelPadding: const EdgeInsets.symmetric(horizontal: AppSpacing.md),
            tabs: [
              Tab(text: l10n.bookingsTabUpcoming),
              Tab(text: l10n.bookingsTabPending),
              Tab(text: l10n.bookingsTabCompleted),
              Tab(text: l10n.bookingsTabCancelled),
            ],
          ),
        ),
      ),
      body: SafeArea(
        child: Column(
          children: [
            if (tab == BookingTab.cancelled)
              EndedFilter(
                selected: _ended,
                onChanged: (v) => setState(() => _ended = v),
              ),
            Expanded(
              child: _TabBody(
                key: ValueKey(
                  '$tab-${tab == BookingTab.cancelled ? _ended : ''}',
                ),
                tab: tab,
                ended: _ended,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class EndedFilter extends StatelessWidget {
  const new({required this.selected, required this.onChanged, super.key});

  final EndedKind selected;
  final ValueChanged<EndedKind> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final labels = {
      EndedKind.cancelled: l10n.bookingsEndedCancelled,
      EndedKind.rejected: l10n.bookingsEndedRejected,
      EndedKind.expired: l10n.bookingsEndedExpired,
    };
    return Semantics(
      label: l10n.bookingsEndedFilterLabel,
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.lg,
          AppSpacing.md,
          AppSpacing.lg,
          0,
        ),
        child: Wrap(
          spacing: AppSpacing.sm,
          children: [
            for (final kind in EndedKind.values)
              ChoiceChip(
                label: Text(labels[kind]!),
                selected: selected == kind,
                onSelected: (_) => onChanged(kind),
              ),
          ],
        ),
      ),
    );
  }
}

/// Phần tử của danh sách: tiêu đề nhóm hoặc một lịch.
class _Entry {
  const new heading() : booking = null, awaiting = false;
  const new booking(BookingSummary this.booking, {this.awaiting = false});

  final BookingSummary? booking;
  final bool awaiting;
}

class _TabBody extends ConsumerWidget {
  const new({required this.tab, required this.ended, super.key});

  final BookingTab tab;
  final EndedKind ended;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final status = tabStatus(tab, ended);
    final provider = myBookingsProvider(status);
    final state = ref.watch(provider);

    // Lịch đang giữ chỗ chờ thanh toán: hiện ở đầu tab "Chờ xác nhận".
    final awaiting = tab == BookingTab.pending
        ? (ref
                  .watch(myBookingsProvider(BookingStatus.awaitingPayment))
                  .value
                  ?.items ??
              const <BookingSummary>[])
        : const <BookingSummary>[];

    return state.when(
      loading: () => const _ListSkeleton(),
      error: (e, _) =>
          ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
      data: (data) {
        if (data.items.isEmpty && awaiting.isEmpty) {
          final (title, body) = switch (tab) {
            BookingTab.upcoming => (
              l10n.bookingsEmptyUpcomingTitle,
              l10n.bookingsEmptyUpcomingBody,
            ),
            BookingTab.pending => (
              l10n.bookingsEmptyPendingTitle,
              l10n.bookingsEmptyPendingBody,
            ),
            BookingTab.completed => (
              l10n.bookingsEmptyCompletedTitle,
              l10n.bookingsEmptyCompletedBody,
            ),
            BookingTab.cancelled => (
              l10n.bookingsEmptyCancelledTitle,
              l10n.bookingsEmptyCancelledBody,
            ),
          };
          final cta = tab == BookingTab.upcoming || tab == BookingTab.pending;
          return RefreshIndicator(
            onRefresh: () => ref.read(provider.notifier).refresh(),
            child: LayoutBuilder(
              builder: (context, c) => SingleChildScrollView(
                physics: const AlwaysScrollableScrollPhysics(),
                child: SizedBox(
                  height: c.maxHeight,
                  child: EmptyState(
                    icon: AppIcons.calendarBlank,
                    title: title,
                    message: body,
                    actionLabel: cta ? l10n.bookingsFindTutor : null,
                    onAction: cta ? () => context.go(AppRoutes.search) : null,
                  ),
                ),
              ),
            ),
          );
        }

        final entries = [
          if (awaiting.isNotEmpty) const _Entry.heading(),
          for (final b in awaiting) _Entry.booking(b, awaiting: true),
          for (final b in data.items) _Entry.booking(b),
        ];
        return TickingNow(
          builder: (context, now) => PagedListView<_Entry>(
            items: entries,
            hasMore: data.hasMore,
            onLoadMore: () => ref.read(provider.notifier).loadMore(),
            onRefresh: () async {
              ref.invalidate(myBookingsProvider(BookingStatus.awaitingPayment));
              await ref.read(provider.notifier).refresh();
            },
            footer: data.loadMoreError == null
                ? null
                : TextButton(
                    onPressed: () => ref.read(provider.notifier).loadMore(),
                    child: Text(l10n.commonRetry),
                  ),
            itemBuilder: (context, entry) {
              final b = entry.booking;
              if (b == null) {
                return Text(
                  l10n.bookingsAwaitingTitle,
                  style: Theme.of(context).textTheme.titleSmall,
                );
              }
              return BookingTile(
                booking: b,
                now: now,
                action: entry.awaiting
                    ? FilledButton(
                        onPressed: () =>
                            context.push('/bookings/${b.id}/thanh-toan'),
                        child: Text(l10n.bookingsPay),
                      )
                    : tab == BookingTab.completed
                    ? (b.hasReview
                          ? Text(
                              l10n.bookingsReviewed,
                              style: Theme.of(context).textTheme.bodySmall
                                  ?.copyWith(color: context.appColors.muted),
                            )
                          : OutlinedButton(
                              onPressed: () => showReviewSheet(
                                context,
                                bookingId: b.id,
                                tutorName: b.counterpartName,
                              ),
                              child: Text(l10n.bookingsReview),
                            ))
                    : null,
              );
            },
          ),
        );
      },
    );
  }
}

class _ListSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => const Padding(
    padding: EdgeInsets.all(AppSpacing.lg),
    child: Column(
      children: [
        Skeleton(height: 112),
        SizedBox(height: AppSpacing.md),
        Skeleton(height: 112),
        SizedBox(height: AppSpacing.md),
        Skeleton(height: 112),
      ],
    ),
  );
}
