import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/widgets/app_scaffold.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Màn giữ chỗ cho tab chưa làm (các task sau của giai đoạn 6).
class PlaceholderScreen extends StatelessWidget {
  const new({required this.title, super.key});

  final String title;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return AppScaffold(
      title: title,
      body: EmptyState(
        icon: AppIcons.bookOpenText,
        title: l10n.commonComingSoon,
        message: l10n.placeholderBody,
      ),
    );
  }
}
