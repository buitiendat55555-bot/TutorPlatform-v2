import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';
import 'package:tutorplatform/features/blog/domain/blog_url.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/blog_tags.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Thẻ bài trong danh sách: ảnh bìa (nếu có, chỉ https), ngày + tác giả,
/// tiêu đề serif, tóm tắt, chủ đề. Cả thẻ là một vùng chạm mở bài.
class BlogPostCard extends StatelessWidget {
  const new({required this.post, super.key});

  final BlogPostSummary post;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final cover = safeBlogImage(post.coverImageUrl);
    return Semantics(
      button: true,
      child: Material(
        color: theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        clipBehavior: Clip.antiAlias,
        child: InkWell(
          onTap: () => context.push('/blog/${Uri.encodeComponent(post.slug)}'),
          child: Ink(
            decoration: BoxDecoration(
              borderRadius: BorderRadius.circular(AppRadius.card),
              border: Border.all(color: theme.dividerColor),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (cover != null)
                  AspectRatio(
                    aspectRatio: 16 / 9,
                    child: Image.network(
                      cover.toString(),
                      fit: BoxFit.cover,
                      excludeFromSemantics: true,
                      loadingBuilder: (context, child, progress) =>
                          progress == null ? child : const _CoverPlaceholder(),
                      errorBuilder: (context, _, _) =>
                          const _CoverPlaceholder(),
                    ),
                  ),
                Padding(
                  padding: const EdgeInsets.all(AppSpacing.lg),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        l10n.blogByline(
                          post.authorName,
                          formatDate(post.publishedAt),
                        ),
                        style: theme.textTheme.bodySmall?.copyWith(
                          color: context.appColors.muted,
                        ),
                      ),
                      const SizedBox(height: AppSpacing.sm),
                      Text(post.title, style: theme.textTheme.titleLarge),
                      const SizedBox(height: AppSpacing.sm),
                      Text(
                        post.summary,
                        maxLines: 4,
                        overflow: TextOverflow.ellipsis,
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: context.appColors.muted,
                        ),
                      ),
                      if (post.tags.isNotEmpty) ...[
                        const SizedBox(height: AppSpacing.md),
                        BlogTagChips(
                          tags: post.tags,
                          label: l10n.blogTagsOfPost,
                        ),
                      ],
                    ],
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

class _CoverPlaceholder extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) =>
      ColoredBox(color: context.appColors.primarySoft);
}
