import 'package:flutter/material.dart';

/// Khung màn hình thường dùng: AppBar tuỳ chọn, thân bọc `SafeArea`.
class AppScaffold extends StatelessWidget {
  const new({
    required this.body,
    this.title,
    this.actions,
    this.showBack = false,
    this.onBack,
    super.key,
  });

  final Widget body;
  final String? title;
  final List<Widget>? actions;
  final bool showBack;
  final VoidCallback? onBack;

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: title == null && !showBack
          ? null
          : AppBar(
              title: title == null ? null : Text(title!),
              actions: actions,
              automaticallyImplyLeading: showBack,
            ),
      body: SafeArea(child: body),
    );
  }
}
