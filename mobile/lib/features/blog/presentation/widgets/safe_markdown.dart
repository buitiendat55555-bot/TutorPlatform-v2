import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_markdown_plus/flutter_markdown_plus.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:markdown/markdown.dart' as md;
import 'package:tutorplatform/core/platform/url_opener.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_typography.dart';
import 'package:tutorplatform/features/blog/domain/blog_url.dart';
import 'package:tutorplatform/features/blog/domain/strip_html.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hiển thị Markdown của blog một cách AN TOÀN (nội dung do quản trị nhập):
/// - HTML thô bị bỏ trước khi phân tích ([stripRawHtml]); không WebView;
/// - liên kết chỉ `http`/`https`/`mailto` (qua [safeBlogLink]), mở ngoài app;
/// - ảnh chỉ `https`, có khung chờ và khung lỗi; ảnh sai giao thức ⇒ ghi chú.
class SafeMarkdown extends ConsumerWidget {
  const new(this.data, {super.key});

  final String data;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final text = theme.textTheme.bodyLarge!.copyWith(
      color: theme.colorScheme.onSurface,
      height: 1.7,
    );
    TextStyle heading(TextStyle? base) =>
        (base ?? text).copyWith(color: theme.colorScheme.onSurface);
    final sheet = MarkdownStyleSheet.fromTheme(theme).copyWith(
      p: text,
      pPadding: const EdgeInsets.only(bottom: AppSpacing.xs),
      a: text.copyWith(
        color: theme.colorScheme.primary,
        decoration: TextDecoration.underline,
        fontWeight: FontWeight.w600,
      ),
      strong: text.copyWith(fontWeight: FontWeight.w700),
      em: text.copyWith(fontStyle: FontStyle.italic),
      h1: heading(theme.textTheme.titleLarge),
      h2: heading(theme.textTheme.titleLarge),
      h3: heading(theme.textTheme.titleMedium),
      h4: heading(theme.textTheme.titleSmall),
      h5: heading(theme.textTheme.titleSmall),
      h6: heading(theme.textTheme.titleSmall),
      h1Padding: const EdgeInsets.only(top: AppSpacing.xl),
      h2Padding: const EdgeInsets.only(top: AppSpacing.xl),
      h3Padding: const EdgeInsets.only(top: AppSpacing.lg),
      blockSpacing: AppSpacing.lg,
      listBullet: text.copyWith(color: colors.muted),
      blockquote: text.copyWith(
        color: colors.muted,
        fontStyle: FontStyle.italic,
      ),
      blockquotePadding: const EdgeInsets.only(left: AppSpacing.lg),
      blockquoteDecoration: BoxDecoration(
        border: Border(
          left: BorderSide(color: theme.colorScheme.primary, width: 2),
        ),
      ),
      code: theme.textTheme.bodyMedium!.copyWith(
        fontFamily: 'monospace',
        backgroundColor: colors.primarySoft,
        color: theme.colorScheme.onSurface,
      ),
      codeblockPadding: const EdgeInsets.all(AppSpacing.lg),
      codeblockDecoration: BoxDecoration(
        color: colors.primarySoft,
        borderRadius: BorderRadius.circular(AppRadius.control),
        border: Border.all(color: theme.dividerColor),
      ),
      horizontalRuleDecoration: BoxDecoration(
        border: Border(top: BorderSide(color: theme.dividerColor)),
      ),
    );

    return MarkdownBody(
      data: stripRawHtml(data),
      styleSheet: sheet,
      extensionSet: md.ExtensionSet.gitHubFlavored,
      onTapLink: (label, href, title) {
        final uri = safeBlogLink(href);
        if (uri != null) unawaited(ref.read(urlOpenerProvider)(uri));
      },
      imageBuilder: (uri, title, alt) =>
          _BlogImage(url: uri.toString(), alt: alt),
    );
  }
}

/// Ảnh trong bài: chỉ https; lỗi tải hay giao thức khác ⇒ khung ghi chú.
class _BlogImage extends StatelessWidget {
  const new({required this.url, this.alt});

  final String url;
  final String? alt;

  @override
  Widget build(BuildContext context) {
    final uri = safeBlogImage(url);
    if (uri == null) return _Note(alt: alt, blocked: true);
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.md),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: Image.network(
          uri.toString(),
          semanticLabel: alt,
          fit: BoxFit.cover,
          width: double.infinity,
          loadingBuilder: (context, child, progress) => progress == null
              ? child
              : AspectRatio(
                  aspectRatio: 16 / 9,
                  child: ColoredBox(color: context.appColors.primarySoft),
                ),
          errorBuilder: (context, _, _) => _Note(alt: alt, blocked: false),
        ),
      ),
    );
  }
}

class _Note extends StatelessWidget {
  const new({required this.alt, required this.blocked});

  final String? alt;
  final bool blocked;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final note = blocked ? l10n.blogImageBlocked : l10n.blogImageFailed;
    final label = (alt == null || alt!.isEmpty) ? note : '$alt — $note';
    return Container(
      width: double.infinity,
      margin: const EdgeInsets.symmetric(vertical: AppSpacing.md),
      padding: const EdgeInsets.all(AppSpacing.md),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(AppRadius.control),
        border: Border.all(color: theme.dividerColor),
      ),
      child: Text(
        label,
        style: theme.textTheme.bodyMedium?.copyWith(
          color: context.appColors.muted,
          fontFamily: AppTypography.bodyFamily,
          fontFamilyFallback: AppTypography.fallback,
        ),
      ),
    );
  }
}
