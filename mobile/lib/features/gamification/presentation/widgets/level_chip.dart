import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/celebration.dart';
import 'package:tutorplatform/core/widgets/ds/entry_row.dart';
import 'package:tutorplatform/features/gamification/data/gamification_api.dart';
import 'package:tutorplatform/features/gamification/presentation/widgets/level_card.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hàng "Thành tích" ở tab Tài khoản: chip "Cấp N · X XP" (chỉ hiện khi đã
/// tải được) và đi tới màn thành tích. Đang tải/lỗi: vẫn bấm được, không chip.
/// Đợt 16: khi số liệu tải lại cho cấp cao hơn (vd. sau phiên tập trung) ⇒
/// pháo giấy quanh chip + thông báo "Lên cấp N!".
class LevelChip extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<LevelChip> createState() => _LevelChipState();
}

class _LevelChipState extends ConsumerState<LevelChip> {
  /// Tăng mỗi lần lên cấp ⇒ key mới cho ConfettiBurst (bắn lại).
  int _celebrations = 0;

  @override
  Widget build(BuildContext context) {
    ref.listen(gamificationMeProvider, (prev, next) {
      final before = prev?.value?.level;
      final after = next.value?.level;
      if (before != null && after != null && after > before) {
        setState(() => _celebrations++);
        ScaffoldMessenger.maybeOf(context)?.showSnackBar(
          SnackBar(content: Text(context.l10n.gamificationLevelUp('$after'))),
        );
      }
    });
    final row = _row(context);
    return _celebrations == 0
        ? row
        : ConfettiBurst(key: ValueKey(_celebrations), child: row);
  }

  Widget _row(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final me = ref.watch(gamificationMeProvider).value;
    final chipText = me == null
        ? null
        : l10n.gamificationChipText('${me.level}', formatXp(me.totalXp));

    return Semantics(
      button: true,
      label: me == null
          ? l10n.gamificationTitle
          : l10n.gamificationChipLabel('${me.level}', formatXp(me.totalXp)),
      child: ExcludeSemantics(
        child: EntryRow(
          icon: AppIcons.trophy,
          title: l10n.gamificationTitle,
          color: colors.success,
          trailing: chipText == null
              ? null
              : DecoratedBox(
                  decoration: BoxDecoration(
                    color: colors.primarySoft,
                    borderRadius: BorderRadius.circular(AppRadius.pill),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.symmetric(
                      horizontal: AppSpacing.md,
                      vertical: AppSpacing.xs,
                    ),
                    child: Text(
                      chipText,
                      style: theme.textTheme.labelMedium?.copyWith(
                        color: theme.colorScheme.primary,
                      ),
                    ),
                  ),
                ),
          onTap: () => context.push(AppRoutes.achievements),
        ),
      ),
    );
  }
}
