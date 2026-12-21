import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Đếm ngược giữ chỗ tới [expiresAt]; gọi [onExpire] đúng một lần khi hết giờ.
/// Thời gian đọc qua [nowProvider] để test điều khiển được.
class HoldCountdown extends ConsumerStatefulWidget {
  const new({required this.expiresAt, required this.onExpire, super.key});

  final DateTime expiresAt;
  final VoidCallback onExpire;

  @override
  ConsumerState<HoldCountdown> createState() => _HoldCountdownState();
}

class _HoldCountdownState extends ConsumerState<HoldCountdown> {
  Timer? _timer;
  late Duration _left = _remaining();
  bool _fired = false;

  Duration _remaining() {
    final left = widget.expiresAt.difference(ref.read(nowProvider)().toUtc());
    return left.isNegative ? Duration.zero : left;
  }

  @override
  void initState() {
    super.initState();
    _timer = Timer.periodic(const Duration(seconds: 1), (_) => _tick());
    WidgetsBinding.instance.addPostFrameCallback((_) => _checkExpired());
  }

  void _tick() {
    if (!mounted) return;
    setState(() => _left = _remaining());
    _checkExpired();
  }

  void _checkExpired() {
    if (!_fired && mounted && _left == Duration.zero) {
      _fired = true;
      widget.onExpire();
    }
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final minutes = _left.inMinutes.toString().padLeft(2, '0');
    final seconds = (_left.inSeconds % 60).toString().padLeft(2, '0');
    final urgent = _left < const Duration(minutes: 3);
    final color = urgent ? theme.colorScheme.error : context.appColors.warning;
    // Viên "đồng hồ cát": nền nhạt theo tông, gấp (< 3 phút) chuyển đỏ.
    return Align(
      alignment: Alignment.centerLeft,
      child: AnimatedContainer(
        duration: AppMotion.medium,
        padding: const EdgeInsets.symmetric(
          horizontal: AppSpacing.md,
          vertical: AppSpacing.xs + 2,
        ),
        decoration: BoxDecoration(
          color: color.withValues(alpha: 0.12),
          borderRadius: BorderRadius.circular(AppRadius.pill),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(AppIcons.hourglass, size: 18, color: color),
            const SizedBox(width: AppSpacing.xs),
            Flexible(
              child: Text(
                context.l10n.checkoutHold('$minutes:$seconds'),
                style: theme.textTheme.labelMedium?.copyWith(
                  color: color,
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
