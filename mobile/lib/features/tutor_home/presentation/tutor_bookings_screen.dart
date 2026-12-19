import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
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
import 'package:tutorplatform/features/bookings/presentation/my_bookings_screen.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/booking_tile.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_bell.dart';
import 'package:tutorplatform/features/tutor_home/domain/tutor_rules.dart';
import 'package:tutorplatform/features/tutor_home/presentation/widgets/confirm_reject_bar.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thứ tự tab của gia sư: việc cần làm (chờ xác nhận) lên đầu.
const List<BookingTab> _tabOrder = [
  BookingTab.pending,
  BookingTab.upcoming,
  BookingTab.completed,
  BookingTab.cancelled,
];

/// `/gia-su-cua-toi/lich-day`: lịch dạy (`as=tutor`); lịch chờ có sẵn nút
/// Xác nhận / Từ chối ngay trên thẻ.
class TutorBookingsScreen extends StatefulWidget {
  const new({super.key});

  @override
  State<TutorBookingsScreen> createState() => _TutorBookingsScreenState();
}

class _TutorBookingsScreenState extends State<TutorBookingsScreen>
    with SingleTickerProviderStateMixin {
  late final TabController _tabs = TabController(
    length: _tabOrder.length,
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
    final tab = _tabOrder[_tabs.index];
    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.navTutorSchedule),
        actions: const [NotificationBell()],
        bottom: ScrollHintTabBar(
          tabBar: TabBar(
            controller: _tabs,
            isScrollable: true,
            labelPadding: const EdgeInsets.symmetric(horizontal: AppSpacing.md),
            tabs: [
              Tab(text: l10n.teachingTabPending),
              Tab(text: l10n.teachingTabUpcoming),
              Tab(text: l10n.teachingTabCompleted),
              Tab(text: l10n.teachingTabCancelled),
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
              child: _TeachingBody(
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

class _Entry {
  const new heading(String this.title) : booking = null, toClose = false;
  const new booking(BookingSummary this.booking, {this.toClose = false})
    : title = null;

  final String? title;
  final BookingSummary? booking;
  final bool toClose;
}

class _TeachingBody extends ConsumerWidget {
  const new({required this.tab, required this.ended, super.key});

  final BookingTab tab;
  final EndedKind ended;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final provider = teachingBookingsProvider(tabStatus(tab, ended));
    final state = ref.watch(provider);

    return state.when(
      loading: () => const Padding(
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
      ),
      error: (e, _) =>
          ErrorState(error: e, onRetry: () => ref.invalidate(provider)),
      data: (data) {
        if (data.items.isEmpty) {
          final (title, body) = switch (tab) {
            BookingTab.pending => (
              l10n.teachingEmptyPendingTitle,
              l10n.teachingEmptyPendingBody,
            ),
            BookingTab.upcoming => (
              l10n.teachingEmptyUpcomingTitle,
              l10n.teachingEmptyUpcomingBody,
            ),
            BookingTab.completed => (
              l10n.teachingEmptyCompletedTitle,
              l10n.teachingEmptyCompletedBody,
            ),
            BookingTab.cancelled => (
              l10n.teachingEmptyCancelledTitle,
              l10n.teachingEmptyCancelledBody,
            ),
          };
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
                  ),
                ),
              ),
            ),
          );
        }
        return TickingNow(
          builder: (context, now) {
            final entries = <_Entry>[];
            if (tab == BookingTab.upcoming) {
              final split = splitConfirmed(data.items, now);
              if (split.toClose.isNotEmpty) {
                entries
                  ..add(_Entry.heading(l10n.tutorHomeToCloseTitle))
                  ..addAll(
                    split.toClose.map((b) => _Entry.booking(b, toClose: true)),
                  );
              }
              if (split.upcoming.isNotEmpty) {
                if (split.toClose.isNotEmpty) {
                  entries.add(_Entry.heading(l10n.tutorHomeUpcomingTitle));
                }
                entries.addAll(split.upcoming.map(_Entry.booking));
              }
              // Lịch xác nhận không còn buổi nào chờ: vẫn hiện, cuối danh sách.
              entries.addAll(
                data.items
                    .where((b) => b.nextSessionStartsAt == null)
                    .map(_Entry.booking),
              );
            } else {
              entries.addAll(data.items.map(_Entry.booking));
            }
            return PagedListView<_Entry>(
              items: entries,
              hasMore: data.hasMore,
              onLoadMore: () => ref.read(provider.notifier).loadMore(),
              onRefresh: () => ref.read(provider.notifier).refresh(),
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
                    entry.title!,
                    style: Theme.of(context).textTheme.titleSmall,
                  );
                }
                return BookingTile(
                  booking: b,
                  now: now,
                  forTutor: true,
                  action: b.status == BookingStatus.pending
                      ? DecisionButtons(
                          bookingId: b.id,
                          studentName: b.counterpartName,
                          amount: b.totalAmount,
                        )
                      : entry.toClose
                      ? OutlinedButton(
                          onPressed: () => context.push('/bookings/${b.id}'),
                          child: Text(l10n.closeSubmit),
                        )
                      : null,
                );
              },
            );
          },
        );
      },
    );
  }
}
