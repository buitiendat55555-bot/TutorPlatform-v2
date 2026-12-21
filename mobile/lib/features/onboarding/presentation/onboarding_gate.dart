import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/features/onboarding/data/onboarding_store.dart';
import 'package:tutorplatform/features/onboarding/presentation/onboarding_screen.dart';

/// Lần đầu mở app (Đợt 17): phủ [OnboardingScreen] lên trên app (app vẫn khởi
/// động phía dưới, nên khôi phục phiên không bị chậm). Xem xong/bỏ qua ⇒ nhớ,
/// không hiện lại.
class OnboardingGate extends ConsumerStatefulWidget {
  const new({required this.child, super.key});

  final Widget child;

  @override
  ConsumerState<OnboardingGate> createState() => _OnboardingGateState();
}

class _OnboardingGateState extends ConsumerState<OnboardingGate> {
  bool _show = false;

  @override
  void initState() {
    super.initState();
    unawaited(_load());
  }

  Future<void> _load() async {
    final seen = await ref.read(onboardingStoreProvider).seen();
    if (!seen && mounted) setState(() => _show = true);
  }

  Future<void> _finish() async {
    setState(() => _show = false);
    await ref.read(onboardingStoreProvider).markSeen();
  }

  @override
  Widget build(BuildContext context) => Stack(
    children: [
      widget.child,
      if (_show) Positioned.fill(child: OnboardingScreen(onDone: _finish)),
    ],
  );
}
