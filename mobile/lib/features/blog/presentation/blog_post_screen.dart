import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/format/vn_time.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/empty_state.dart';
import 'package:tutorplatform/core/widgets/error_state.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/blog/data/dto/blog_post.dart';
import 'package:tutorplatform/features/blog/domain/blog_url.dart';
import 'package:tutorplatform/features/blog/presentation/blog_controllers.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/blog_tags.dart';
import 'package:tutorplatform/features/blog/presentation/widgets/safe_markdown.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/blog/:slug` (công khai): bài viết trong cột đọc rộng tối đa 640dp. Nội
/// dung Markdown hiển thị qua [SafeMarkdown]. 404 ⇒ trạng thái thân thiện.
class BlogPostScreen extends ConsumerWidget {
  const new({required this.slug, super.key});

  final String slug;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final post = ref.watch(blogPostProvider(slug));

    void back() =>
        context.canPop() ? context.pop() : context.go(AppRoutes.blog);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.blogPostTitle),
        leading: IconButton(
          tooltip: l10n.commonBack,
          icon: const Icon(AppIcons.arrowLeft),
          onPressed: back,
        ),
      ),
      body: SafeArea(
        child: post.when(
          loading: () => Semantics(
            label: l10n.blogPostLoading,
            child: const _PostSkeleton(),
          ),
          error: (e, _) {
            if (AppException.from(e).status == 404) {
              return EmptyState(
                icon: AppIcons.bookOpenText,
                title: l10n.blogPostNotFoundTitle,
                message: l10n.blogPostNotFoundBody,
                actionLabel: l10n.blogBackToList,
                onAction: () => context.go(AppRoutes.blog),
              );
            }
            return ErrorState(
              error: e,
              onRetry: () => ref.invalidate(blogPostProvider(slug)),
            );
          },
          data: (p) => _Article(post: p, onBack: back),
        ),
      ),
    );
  }
}

class _Article extends StatelessWidget {
  const new({required this.post, required this.onBack});

  final BlogPost post;
  final VoidCallback onBack;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final cover = safeBlogImage(post.coverImageUrl);
    return SingleChildScrollView(
      padding: const EdgeInsets.all(AppSpacing.lg),
      child: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 640),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                l10n.blogByline(post.authorName, formatDate(post.publishedAt)),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
              const SizedBox(height: AppSpacing.md),
              Semantics(
                header: true,
                child: Text(post.title, style: theme.textTheme.headlineMedium),
              ),
              const SizedBox(height: AppSpacing.md),
              Text(
                post.summary,
                style: theme.textTheme.bodyLarge?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
              if (post.tags.isNotEmpty) ...[
                const SizedBox(height: AppSpacing.lg),
                BlogTagChips(tags: post.tags, label: l10n.blogTagsOfPost),
              ],
              if (cover != null) ...[
                const SizedBox(height: AppSpacing.xl),
                ClipRRect(
                  borderRadius: BorderRadius.circular(AppRadius.card),
                  child: AspectRatio(
                    aspectRatio: 16 / 9,
                    child: Image.network(
                      cover.toString(),
                      fit: BoxFit.cover,
                      excludeFromSemantics: true,
                      errorBuilder: (context, _, _) =>
                          ColoredBox(color: context.appColors.primarySoft),
                    ),
                  ),
                ),
              ],
              const SizedBox(height: AppSpacing.xl),
              Container(width: 48, height: 2, color: context.appColors.accent),
              const SizedBox(height: AppSpacing.xl),
              SafeMarkdown(post.bodyMarkdown),
              const SizedBox(height: AppSpacing.xl),
              const Divider(height: 1),
              const SizedBox(height: AppSpacing.sm),
              TextButton.icon(
                style: TextButton.styleFrom(minimumSize: const Size(48, 48)),
                onPressed: onBack,
                icon: const Icon(AppIcons.arrowLeft, size: 20),
                label: Text(l10n.blogBackToList),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _PostSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => ListView(
    padding: const EdgeInsets.all(AppSpacing.lg),
    physics: const NeverScrollableScrollPhysics(),
    children: const [
      Skeleton(width: 160),
      SizedBox(height: AppSpacing.md),
      Skeleton(height: 40),
      SizedBox(height: AppSpacing.lg),
      Skeleton(),
      SizedBox(height: AppSpacing.sm),
      Skeleton(),
      SizedBox(height: AppSpacing.sm),
      Skeleton(width: 240),
    ],
  );
}
