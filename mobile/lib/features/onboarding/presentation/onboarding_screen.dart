import 'package:flutter/material.dart';
import 'package:tutorplatform/core/haptics.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/ds/illustration.dart';
import 'package:tutorplatform/core/widgets/ds/notebook.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hướng dẫn nhanh 3 trang trên giấy vở (Đợt 17): tìm gia sư → học trực tuyến
/// → trợ giảng AI cục bộ. Vuốt hoặc bấm "Tiếp"; "Bỏ qua" ở mọi trang.
class OnboardingScreen extends StatefulWidget {
  const new({required this.onDone, super.key});

  final VoidCallback onDone;

  @override
  State<OnboardingScreen> createState() => _OnboardingScreenState();
}

class _OnboardingScreenState extends State<OnboardingScreen> {
  final PageController _controller = PageController();
  int _page = 0;

  static const List<IllustrationKind> _kinds = [
    IllustrationKind.search,
    IllustrationKind.chat,
    IllustrationKind.book,
  ];

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  Future<void> _next() async {
    if (_page == _kinds.length - 1) {
      AppHaptics.important();
      widget.onDone();
      return;
    }
    final reduce = MediaQuery.disableAnimationsOf(context);
    if (reduce) {
      _controller.jumpToPage(_page + 1);
    } else {
      await _controller.nextPage(
        duration: AppMotion.page,
        curve: AppMotion.emphasized,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final pages = [
      (l10n.onboarding1Title, l10n.onboarding1Note, l10n.onboarding1Body),
      (l10n.onboarding2Title, l10n.onboarding2Note, l10n.onboarding2Body),
      (l10n.onboarding3Title, l10n.onboarding3Note, l10n.onboarding3Body),
    ];
    final last = _page == pages.length - 1;
    return Material(
      child: NotebookBackground(
        margin: 28,
        fadeBottom: false,
        child: SafeArea(
          child: Column(
            children: [
              Align(
                alignment: Alignment.centerRight,
                child: Padding(
                  padding: const EdgeInsets.all(AppSpacing.sm),
                  child: TextButton(
                    onPressed: widget.onDone,
                    child: Text(l10n.onboardingSkip),
                  ),
                ),
              ),
              Expanded(
                child: PageView.builder(
                  controller: _controller,
                  itemCount: pages.length,
                  onPageChanged: (i) {
                    AppHaptics.light();
                    setState(() => _page = i);
                  },
                  itemBuilder: (context, i) {
                    final (title, note, body) = pages[i];
                    return LayoutBuilder(
                      builder: (context, box) => SingleChildScrollView(
                        padding: const EdgeInsets.fromLTRB(
                          AppSpacing.xxl + 12,
                          AppSpacing.md,
                          AppSpacing.xl,
                          AppSpacing.md,
                        ),
                        child: ConstrainedBox(
                          constraints: BoxConstraints(
                            minHeight: box.maxHeight - 2 * AppSpacing.md,
                          ),
                          child: Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Center(
                                child: Illustration(
                                  _kinds[i],
                                  size: box.maxHeight < 520 ? 150 : 220,
                                ),
                              ),
                              const SizedBox(height: AppSpacing.xl),
                              Text(
                                l10n.onboardingStep(i + 1, pages.length),
                                style: theme.textTheme.labelLarge?.copyWith(
                                  color: colors.muted,
                                ),
                              ),
                              const SizedBox(height: AppSpacing.xs),
                              Text(title, style: theme.textTheme.headlineSmall),
                              const SizedBox(height: AppSpacing.sm),
                              HandNote(note, size: 24),
                              const SizedBox(height: AppSpacing.md),
                              Text(
                                body,
                                style: theme.textTheme.bodyLarge?.copyWith(
                                  color: colors.muted,
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                    );
                  },
                ),
              ),
              Padding(
                padding: const EdgeInsets.fromLTRB(
                  AppSpacing.xxl + 12,
                  AppSpacing.sm,
                  AppSpacing.xl,
                  AppSpacing.xl,
                ),
                child: Row(
                  children: [
                    for (var i = 0; i < pages.length; i++)
                      AnimatedContainer(
                        duration: AppMotion.short,
                        margin: const EdgeInsets.only(right: AppSpacing.xs),
                        width: i == _page ? 24 : 8,
                        height: 8,
                        decoration: BoxDecoration(
                          color: i == _page
                              ? theme.colorScheme.primary
                              : theme.colorScheme.outlineVariant,
                          borderRadius: BorderRadius.circular(4),
                        ),
                      ),
                    const SizedBox(width: AppSpacing.md),
                    // Chữ phóng to trên máy hẹp: nút co lại, chữ xuống dòng.
                    Expanded(
                      child: Align(
                        alignment: Alignment.centerRight,
                        child: FilledButton(
                          onPressed: _next,
                          child: Text(
                            last ? l10n.onboardingDone : l10n.onboardingNext,
                            textAlign: TextAlign.center,
                          ),
                        ),
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
