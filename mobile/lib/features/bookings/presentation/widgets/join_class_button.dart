import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/bookings/domain/booking_rules.dart';
import 'package:tutorplatform/features/config/data/config_providers.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Đường dẫn phòng học của một buổi.
String classroomPath(String sessionId) => '/phong-hoc/$sessionId';

/// "Vào lớp" của một buổi: chỉ được dựng khi buổi đang trong cửa sổ vào lớp.
class JoinClassButton extends StatelessWidget {
  const new({required this.sessionId, super.key});

  final String sessionId;

  @override
  Widget build(BuildContext context) => FilledButton.icon(
    onPressed: () async {
      AppHaptics.important();
      await context.push(classroomPath(sessionId));
    },
    icon: const Icon(AppIcons.videoCamera, size: 18),
    label: Text(context.l10n.bookingsJoin),
  );
}

/// "Vào lớp" từ danh sách: tải chi tiết để lấy đúng buổi trong cửa sổ rồi mở
/// phòng học; không tìm được buổi hợp lệ thì mở chi tiết lịch.
class ListJoinButton extends ConsumerStatefulWidget {
  const new({required this.bookingId, super.key});

  final String bookingId;

  @override
  ConsumerState<ListJoinButton> createState() => _ListJoinButtonState();
}

class _ListJoinButtonState extends ConsumerState<ListJoinButton> {
  bool _busy = false;

  Future<void> _join() async {
    AppHaptics.important();
    setState(() => _busy = true);
    var target = '/bookings/${widget.bookingId}';
    try {
      final booking = await ref
          .read(bookingRepositoryProvider)
          .get(widget.bookingId);
      final now = ref.read(nowProvider)().toUtc();
      final policy = ref.read(policyProvider);
      final session = booking.sessions
          .where((s) => canJoin(booking, s, now, policy))
          .firstOrNull;
      if (session != null) target = classroomPath(session.id);
    } on Object {
      // Lỗi mạng: vẫn dẫn tới chi tiết, nơi có Thử lại.
    }
    if (!mounted) return;
    setState(() => _busy = false);
    unawaited(context.push(target));
  }

  @override
  Widget build(BuildContext context) => FilledButton.icon(
    onPressed: _busy ? null : _join,
    icon: const Icon(AppIcons.videoCamera, size: 18),
    label: Text(context.l10n.bookingsJoin),
  );
}
