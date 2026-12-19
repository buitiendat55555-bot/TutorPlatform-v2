import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/money.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/features/booking/presentation/booking_wizard_controller.dart';
import 'package:tutorplatform/features/booking/presentation/widgets/booking_summary.dart';
import 'package:tutorplatform/features/booking/presentation/widgets/coupon_box.dart';
import 'package:tutorplatform/features/booking/presentation/widgets/week_slot_picker.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_detail.dart';
import 'package:tutorplatform/features/tutors/data/tutors_api.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/dat-lich/:tutorId`: 3 bước (môn + hình thức → giờ → xem lại), kết thúc
/// bằng việc tạo lịch và chuyển sang màn thanh toán.
class BookingWizardScreen extends ConsumerWidget {
  const new({required this.tutorId, super.key});

  final String tutorId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final tutor = ref.watch(tutorDetailProvider(tutorId));
    return tutor.when(
      loading: () => Scaffold(
        appBar: AppBar(),
        body: const Padding(
          padding: EdgeInsets.all(AppSpacing.lg),
          child: Column(
            children: [
              Skeleton(height: 72),
              SizedBox(height: AppSpacing.md),
              Skeleton(height: 72),
              SizedBox(height: AppSpacing.md),
              Skeleton(height: 72),
            ],
          ),
        ),
      ),
      error: (e, _) => Scaffold(
        appBar: AppBar(),
        body: AppException.from(e).status == 404
            ? EmptyState(
                icon: AppIcons.user,
                title: l10n.profileNotFoundTitle,
                message: l10n.profileNotFoundBody,
              )
            : ErrorState(
                error: e,
                onRetry: () => ref.invalidate(tutorDetailProvider(tutorId)),
              ),
      ),
      data: (t) => _Wizard(tutor: t),
    );
  }
}

class _Wizard extends ConsumerWidget {
  const new({required this.tutor});

  final TutorDetail tutor;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final provider = bookingWizardProvider(tutor.id);
    final state = ref.watch(provider);
    final controller = ref.read(provider.notifier);
    final bookable = tutor.subjects.isNotEmpty && tutor.availability.isNotEmpty;

    final titles = [
      l10n.bookStepSubject,
      l10n.bookStepTime,
      l10n.bookStepReview,
    ];

    Future<void> submit() async {
      final booking = await controller.submit();
      if (booking != null && context.mounted) {
        unawaited(HapticFeedback.lightImpact());
        context.pushReplacement('/bookings/${booking.id}/thanh-toan');
      }
    }

    final canContinue = switch (state.step) {
      1 => state.canContinueFromSubject,
      2 => state.canContinueFromTime,
      _ => !state.submitting,
    };

    return Scaffold(
      appBar: AppBar(
        // Đợt 12: tên gia sư dài thì xuống 2 dòng (chữ nhỏ hơn) thay vì bị cắt.
        toolbarHeight: kToolbarHeight + 16,
        title: Text(
          l10n.bookTitle(tutor.fullName),
          maxLines: 2,
          overflow: TextOverflow.ellipsis,
          style: Theme.of(context).textTheme.titleLarge,
        ),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: () =>
              state.step > 1 ? controller.goTo(state.step - 1) : context.pop(),
        ),
      ),
      body: SafeArea(
        child: !bookable
            ? EmptyState(
                icon: AppIcons.calendarBlank,
                title: l10n.bookNotBookable,
                actionLabel: l10n.commonBack,
                onAction: context.pop,
              )
            : ListView(
                padding: const EdgeInsets.all(AppSpacing.lg),
                children: [
                  _StepHeader(step: state.step, titles: titles),
                  const SizedBox(height: AppSpacing.lg),
                  if (state.error != null) ...[
                    _ErrorBanner(
                      message: state.slotConflict
                          ? '${errorMessage(state.error!)} '
                                '${l10n.bookSlotRefreshed}'
                          : errorMessage(state.error!),
                    ),
                    const SizedBox(height: AppSpacing.lg),
                  ],
                  switch (state.step) {
                    1 => _SubjectStep(tutor: tutor, state: state),
                    2 => _TimeStep(tutor: tutor, state: state),
                    _ => _ReviewStep(tutor: tutor, state: state),
                  },
                ],
              ),
      ),
      bottomNavigationBar: bookable
          ? Material(
              color: theme.colorScheme.surface,
              child: DecoratedBox(
                decoration: BoxDecoration(
                  border: Border(
                    top: BorderSide(color: theme.colorScheme.outline),
                  ),
                ),
                child: SafeArea(
                  top: false,
                  child: Padding(
                    padding: const EdgeInsets.all(AppSpacing.lg),
                    child: Row(
                      children: [
                        if (state.step >= 2)
                          Expanded(
                            child: Column(
                              mainAxisSize: MainAxisSize.min,
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(
                                  state.step == 3 && state.coupon != null
                                      ? l10n.bookPayable
                                      : l10n.bookTotal,
                                  style: theme.textTheme.bodySmall?.copyWith(
                                    color: context.appColors.muted,
                                  ),
                                ),
                                Money(
                                  bookingTotal(
                                        tutor.hourlyRate,
                                        state.durationMinutes,
                                        state.weeks,
                                      ) -
                                      (state.step == 3
                                          ? (state.coupon?.discountAmount ?? 0)
                                          : 0),
                                  style: theme.textTheme.titleMedium,
                                ),
                              ],
                            ),
                          )
                        else
                          const Spacer(),
                        FilledButton(
                          onPressed: !canContinue
                              ? null
                              : state.step == 3
                              ? () async {
                                  AppHaptics.important();
                                  await submit();
                                }
                              : controller.next,
                          child: Text(
                            state.step == 3
                                ? (state.submitting
                                      ? l10n.bookSubmitting
                                      : l10n.bookSubmit)
                                : l10n.bookContinue,
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ),
            )
          : null,
    );
  }
}

class _StepHeader extends StatelessWidget {
  const new({required this.step, required this.titles});

  final int step;
  final List<String> titles;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            for (var i = 1; i <= 3; i++) ...[
              Expanded(
                child: Container(
                  height: 4,
                  decoration: BoxDecoration(
                    color: i <= step ? scheme.primary : scheme.outline,
                    borderRadius: BorderRadius.circular(2),
                  ),
                ),
              ),
              if (i < 3) const SizedBox(width: AppSpacing.xs),
            ],
          ],
        ),
        const SizedBox(height: AppSpacing.sm),
        Text(
          '${context.l10n.bookStepLabel('$step')} · ${titles[step - 1]}',
          style: theme.textTheme.labelMedium?.copyWith(
            color: context.appColors.muted,
          ),
        ),
      ],
    );
  }
}

class _ErrorBanner extends StatelessWidget {
  const new({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return Semantics(
      liveRegion: true,
      child: Container(
        padding: const EdgeInsets.all(AppSpacing.md),
        decoration: BoxDecoration(
          color: scheme.surface,
          borderRadius: BorderRadius.circular(AppRadius.card),
          border: Border.all(color: scheme.error),
        ),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Icon(AppIcons.warningCircle, color: scheme.error, size: 20),
            const SizedBox(width: AppSpacing.sm),
            Expanded(child: Text(message)),
          ],
        ),
      ),
    );
  }
}

/// Thẻ chọn một mục (radio): viền 1px, chọn thì nền `primarySoft` + viền
/// `primary` + dấu tick (không chỉ dựa vào màu).
class _ChoiceCard extends StatelessWidget {
  const new({
    required this.title,
    required this.selected,
    required this.onTap,
    this.subtitle,
  });

  final String title;
  final String? subtitle;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    return Semantics(
      inMutuallyExclusiveGroup: true,
      checked: selected,
      button: true,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: Container(
          constraints: const BoxConstraints(minHeight: 64),
          padding: const EdgeInsets.all(AppSpacing.lg),
          decoration: BoxDecoration(
            color: selected ? context.appColors.primarySoft : scheme.surface,
            borderRadius: BorderRadius.circular(AppRadius.card),
            border: Border.all(
              color: selected ? scheme.primary : scheme.outline,
              width: selected ? 1.5 : 1,
            ),
          ),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(title, style: theme.textTheme.titleSmall),
                    if (subtitle != null)
                      Text(
                        subtitle!,
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: context.appColors.muted,
                        ),
                      ),
                  ],
                ),
              ),
              if (selected)
                Icon(AppIcons.checkCircle, color: scheme.primary, size: 22),
            ],
          ),
        ),
      ),
    );
  }
}

class _SubjectStep extends ConsumerWidget {
  const new({required this.tutor, required this.state});

  final TutorDetail tutor;
  final WizardState state;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final controller = ref.read(bookingWizardProvider(tutor.id).notifier);
    final modes = allowedModes(tutor);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.bookSubjectLegend, style: theme.textTheme.titleLarge),
        const SizedBox(height: AppSpacing.md),
        for (final s in tutor.subjects) ...[
          _ChoiceCard(
            title: s.subjectName,
            subtitle: s.gradeLevelName,
            selected: state.subjectKey == '${s.subjectId}:${s.gradeLevelId}',
            onTap: () =>
                controller.selectSubject('${s.subjectId}:${s.gradeLevelId}'),
          ),
          const SizedBox(height: AppSpacing.sm),
        ],
        const SizedBox(height: AppSpacing.lg),
        Text(l10n.bookModeLegend, style: theme.textTheme.titleLarge),
        const SizedBox(height: AppSpacing.md),
        for (final m in modes) ...[
          _ChoiceCard(
            title: m == BookingMode.online
                ? l10n.bookModeOnlineTitle
                : l10n.bookModeOfflineTitle,
            subtitle: m == BookingMode.online
                ? l10n.bookModeOnlineHint
                : (tutor.area == null || tutor.area!.isEmpty
                      ? l10n.bookModeOfflineHintNoArea
                      : l10n.bookModeOfflineHint(tutor.area!)),
            selected: state.mode == m,
            onTap: () => controller.selectMode(m),
          ),
          const SizedBox(height: AppSpacing.sm),
        ],
      ],
    );
  }
}

class _TimeStep extends ConsumerWidget {
  const new({required this.tutor, required this.state});

  final TutorDetail tutor;
  final WizardState state;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    final controller = ref.read(bookingWizardProvider(tutor.id).notifier);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.bookDuration, style: theme.textTheme.titleSmall),
        const SizedBox(height: AppSpacing.xs),
        Wrap(
          spacing: AppSpacing.sm,
          children: [
            for (final d in durations)
              SelectChip(
                label: l10n.bookDurationOption(formatHours(d)),
                selected: state.durationMinutes == d,
                onTap: () => controller.setDuration(d),
              ),
          ],
        ),
        const SizedBox(height: AppSpacing.md),
        SwitchListTile(
          contentPadding: EdgeInsets.zero,
          title: Text(l10n.bookRepeat),
          subtitle: Text(
            l10n.bookRepeatHint,
            style: theme.textTheme.bodySmall?.copyWith(color: muted),
          ),
          value: state.isRecurring,
          onChanged: (on) => controller.setRecurring(on: on),
        ),
        if (state.isRecurring)
          Row(
            children: [
              Text(l10n.bookRepeatWeeks, style: theme.textTheme.bodyMedium),
              const Spacer(),
              IconButton(
                tooltip: l10n.bookWeeksDecrease,
                onPressed: state.weeks > 2
                    ? () => controller.setWeeks(state.weeks - 1)
                    : null,
                icon: const Icon(AppIcons.minus),
              ),
              SizedBox(
                width: 72,
                child: Text(
                  l10n.bookWeeksOption('${state.weeks}'),
                  textAlign: TextAlign.center,
                  style: theme.textTheme.titleSmall,
                ),
              ),
              IconButton(
                tooltip: l10n.bookWeeksIncrease,
                onPressed: state.weeks < maxWeeks
                    ? () => controller.setWeeks(state.weeks + 1)
                    : null,
                icon: const Icon(AppIcons.plus),
              ),
            ],
          ),
        const SizedBox(height: AppSpacing.lg),
        Text(l10n.bookPickSlot, style: theme.textTheme.titleLarge),
        const SizedBox(height: AppSpacing.sm),
        WeekSlotPicker(
          tutorId: tutor.id,
          availability: tutor.availability,
          durationMinutes: state.durationMinutes,
          selected: state.startsAt,
          onPick: controller.pickSlot,
        ),
        if (state.startsAt != null) ...[
          const SizedBox(height: AppSpacing.lg),
          Semantics(
            liveRegion: true,
            child: Text(
              l10n.bookSlotSelected(
                formatSlot(l10n, state.startsAt!, state.durationMinutes),
              ),
              style: theme.textTheme.titleSmall,
            ),
          ),
        ],
      ],
    );
  }
}

class _ReviewStep extends ConsumerWidget {
  const new({required this.tutor, required this.state});

  final TutorDetail tutor;
  final WizardState state;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final controller = ref.read(bookingWizardProvider(tutor.id).notifier);
    final subject = tutor.subjects.where(
      (s) => '${s.subjectId}:${s.gradeLevelId}' == state.subjectKey,
    );
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(l10n.bookReviewTitle, style: theme.textTheme.titleLarge),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.bookReviewNote(
            ref.watch(policyProvider).paymentTimeoutMinutes.toString(),
          ),
          style: theme.textTheme.bodyMedium?.copyWith(
            color: context.appColors.muted,
          ),
        ),
        const SizedBox(height: AppSpacing.lg),
        BookingSummary(
          tutorName: tutor.fullName,
          subjectLine: subject.isEmpty
              ? null
              : '${subject.first.subjectName} · '
                    '${subject.first.gradeLevelName}',
          mode: state.mode,
          starts: state.startsAt == null
              ? const []
              : sessionStarts(state.startsAt!, state.weeks),
          durationMinutes: state.durationMinutes,
          hourlyRate: tutor.hourlyRate,
          discount: state.coupon?.discountAmount ?? 0,
          couponCode: state.coupon?.code,
        ),
        const SizedBox(height: AppSpacing.lg),
        CouponBox(
          state: state,
          onChanged: controller.setCouponInput,
          onApply: () => controller.applyCoupon(
            bookingTotal(tutor.hourlyRate, state.durationMinutes, state.weeks),
          ),
          onRemove: controller.removeCoupon,
        ),
        const SizedBox(height: AppSpacing.md),
        Wrap(
          spacing: AppSpacing.sm,
          children: [
            TextButton(
              onPressed: () => controller.goTo(1),
              child: Text('${l10n.bookEdit} · ${l10n.bookStepSubject}'),
            ),
            TextButton(
              onPressed: () => controller.goTo(2),
              child: Text('${l10n.bookEdit} · ${l10n.bookStepTime}'),
            ),
          ],
        ),
      ],
    );
  }
}
