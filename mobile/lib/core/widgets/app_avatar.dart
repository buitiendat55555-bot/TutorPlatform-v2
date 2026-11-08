import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';

/// Ảnh đại diện. Chưa có ảnh thật (backend chưa có `avatarUrl`) thì hiện nền
/// `primarySoft` với biểu tượng người; không dùng chữ cái trên nền gradient.
class AppAvatar extends StatelessWidget {
  const new({this.size = 48, this.semanticLabel, super.key});

  final double size;
  final String? semanticLabel;

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: semanticLabel,
      image: true,
      child: Container(
        width: size,
        height: size,
        decoration: BoxDecoration(
          color: context.appColors.primarySoft,
          borderRadius: BorderRadius.circular(
            size <= 40 ? size / 2 : AppRadius.avatar,
          ),
        ),
        child: Icon(
          AppIcons.user,
          size: size * 0.5,
          color: Theme.of(context).colorScheme.primary,
        ),
      ),
    );
  }
}
