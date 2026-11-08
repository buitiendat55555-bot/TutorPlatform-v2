import 'dart:async';

import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/clock/now.dart';

/// Dựng lại [builder] mỗi [interval] với giờ hiện tại (UTC) từ `nowProvider`,
/// để các mốc như "Vào lớp" xuất hiện đúng giờ mà không cần tải lại.
class TickingNow extends ConsumerStatefulWidget {
  const new({
    required this.builder,
    this.interval = const Duration(seconds: 30),
    super.key,
  });

  final Widget Function(BuildContext context, DateTime now) builder;
  final Duration interval;

  @override
  ConsumerState<TickingNow> createState() => _TickingNowState();
}

class _TickingNowState extends ConsumerState<TickingNow> {
  Timer? _timer;

  @override
  void initState() {
    super.initState();
    _timer = Timer.periodic(widget.interval, (_) {
      if (mounted) setState(() {});
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) =>
      widget.builder(context, ref.read(nowProvider)().toUtc());
}
