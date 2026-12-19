import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/brand_logo.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';

/// Khung các màn đăng nhập/đăng ký (Đợt 11): dải đầu "trang vở ô li" có logo,
/// lời nhắn viết tay mực tím và minh hoạ; bên dưới là tờ giấy trắng bo góc
/// chứa tiêu đề + form. Cuộn được, giới hạn bề rộng.
class AuthLayout extends StatelessWidget {
  const new({
    required this.title,
    required this.children,
    this.description,
    this.showBack = false,
    this.handNote,
    this.illustration = IllustrationKind.notebook,
    super.key,
  });

  final String title;
  final String? description;
  final bool showBack;
  final List<Widget> children;

  /// Lời nhắn viết tay trên dải đầu (null ⇒ không có).
  final String? handNote;
  final IllustrationKind illustration;

  /// Khoá tờ giấy form (test kiểm tờ giấy chạm đáy màn hình).
  static const Key sheetKey = ValueKey('auth-sheet');

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    // Còn ít chỗ (máy thấp hoặc bàn phím đang mở) ⇒ bỏ minh hoạ.
    final roomy =
        MediaQuery.sizeOf(context).height -
            MediaQuery.viewInsetsOf(context).bottom >=
        640;
    // Nền Scaffold = màu tờ giấy để tờ giấy trắng kéo tới đáy màn hình; dải
    // đầu tự tô màu nền màn hình. Đợt 12: tờ giấy chỉ có viền trên (trước đây
    // viền đủ 4 cạnh vẽ một đường cắt ngang ở mép dưới form) và cao tối thiểu
    // bằng phần màn hình còn lại.
    return Scaffold(
      backgroundColor: scheme.surface,
      appBar: showBack
          ? AppBar(backgroundColor: theme.scaffoldBackgroundColor)
          : null,
      // Không có AppBar thì dải ô li tràn lên dưới thanh trạng thái.
      body: SafeArea(
        top: showBack,
        child: Align(
          alignment: Alignment.topCenter,
          child: SingleChildScrollView(
            keyboardDismissBehavior: ScrollViewKeyboardDismissBehavior.onDrag,
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 480),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  ColoredBox(
                    color: theme.scaffoldBackgroundColor,
                    child: NotebookBackground(
                      margin: AppSpacing.page - 6,
                      child: Padding(
                        padding: EdgeInsets.fromLTRB(
                          AppSpacing.page + 4,
                          showBack
                              ? AppSpacing.sm
                              : AppSpacing.xl +
                                    MediaQuery.paddingOf(context).top,
                          AppSpacing.page,
                          AppSpacing.lg,
                        ),
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.end,
                          children: [
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const BrandLockup(markSize: 36),
                                  if (handNote != null) ...[
                                    const SizedBox(height: AppSpacing.lg),
                                    HandNote(handNote!, size: 26),
                                  ],
                                ],
                              ),
                            ),
                            if (roomy) Illustration(illustration, size: 128),
                          ],
                        ),
                      ),
                    ),
                  ),
                  DecoratedBox(
                    key: AuthLayout.sheetKey,
                    decoration: BoxDecoration(
                      color: scheme.surface,
                      borderRadius: const BorderRadius.vertical(
                        top: Radius.circular(AppRadius.sheet),
                      ),
                      border: Border(top: BorderSide(color: scheme.outline)),
                    ),
                    child: Padding(
                      padding: const EdgeInsets.fromLTRB(
                        AppSpacing.page + 4,
                        AppSpacing.xl,
                        AppSpacing.page + 4,
                        AppSpacing.xl,
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.stretch,
                        children: [
                          Semantics(
                            header: true,
                            child: Text(
                              title,
                              style: theme.textTheme.headlineMedium,
                            ),
                          ),
                          if (description != null) ...[
                            const SizedBox(height: AppSpacing.sm),
                            Text(
                              description!,
                              style: theme.textTheme.bodyMedium?.copyWith(
                                color: context.appColors.muted,
                              ),
                            ),
                          ],
                          const SizedBox(height: AppSpacing.xl),
                          ...children,
                        ],
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Khung thông báo lỗi/thông tin ở đầu form: nền nhạt theo tông, vạch màu
/// bên trái như lời phê bên lề.
class FormAlert extends StatelessWidget {
  const new({required this.child, this.isError = true, super.key});

  final Widget child;
  final bool isError;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final color = isError ? scheme.error : context.appColors.success;
    return Semantics(
      liveRegion: true,
      child: ClipRRect(
        borderRadius: BorderRadius.circular(AppRadius.control),
        child: DecoratedBox(
          decoration: BoxDecoration(color: color.withValues(alpha: 0.08)),
          child: IntrinsicHeight(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                ColoredBox(color: color, child: const SizedBox(width: 4)),
                Expanded(
                  child: Padding(
                    padding: const EdgeInsets.all(AppSpacing.md),
                    child: DefaultTextStyle.merge(
                      style: TextStyle(color: color),
                      child: child,
                    ),
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
