import 'package:flutter/material.dart';
import 'package:flutter_math_fork/flutter_math.dart';
import 'package:tutorplatform/core/format/pretty_math.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/domain/markdown_lite.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Hiển thị Markdown tối giản (xem [parseMarkdown]) bằng widget Flutter:
/// không HTML, không liên kết. `[n]` thành chip trích dẫn nếu [hasCitation].
class MarkdownText extends StatelessWidget {
  const new({
    required this.text,
    this.hasCitation,
    this.onCitation,
    this.caret = false,
    super.key,
  });

  final String text;

  /// Chỉ vẽ chip cho chỉ số có nguồn; còn lại giữ chữ `[n]`.
  final bool Function(int index)? hasCitation;
  final void Function(int index)? onCitation;

  /// Thêm con trỏ "đang viết" ở cuối.
  final bool caret;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final base = theme.textTheme.bodyLarge!;
    final blocks = parseMarkdown(text);
    final children = <Widget>[];
    for (var i = 0; i < blocks.length; i++) {
      final isLast = i == blocks.length - 1;
      final tail = caret && isLast;
      final widget = switch (blocks[i]) {
        MdParagraph(:final spans) => Text.rich(
          TextSpan(
            children: [..._spans(context, spans, base), ..._caret(tail)],
          ),
          style: base,
        ),
        MdList(:final ordered, :final items, :final start) => Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            for (var n = 0; n < items.length; n++)
              Padding(
                padding: const EdgeInsets.only(bottom: AppSpacing.xs),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    SizedBox(
                      width: 24,
                      child: Text(ordered ? '${start + n}.' : '•', style: base),
                    ),
                    Expanded(
                      child: Text.rich(
                        TextSpan(
                          children: [
                            ..._spans(context, items[n], base),
                            ..._caret(tail && n == items.length - 1),
                          ],
                        ),
                        style: base,
                      ),
                    ),
                  ],
                ),
              ),
          ],
        ),
        MdCodeBlock(:final code) => _CodeBlock(code: code, caret: tail),
        MdMathBlock(:final tex) => MathBlock(tex: tex, style: base),
      };
      children.add(
        Padding(
          padding: EdgeInsets.only(bottom: isLast ? 0 : AppSpacing.md),
          child: widget,
        ),
      );
    }
    if (blocks.isEmpty && caret) children.add(const _Caret());
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: children,
    );
  }

  List<InlineSpan> _caret(bool on) => on
      ? const [
          WidgetSpan(child: _Caret(), alignment: PlaceholderAlignment.middle),
        ]
      : const [];

  List<InlineSpan> _spans(
    BuildContext context,
    List<MdInline> inline,
    TextStyle base,
  ) {
    final theme = Theme.of(context);
    return [
      for (final s in inline)
        switch (s) {
          MdText(:final text) => TextSpan(text: prettyMath(text)),
          MdBold(:final text) => TextSpan(
            text: text,
            style: const TextStyle(fontWeight: FontWeight.w700),
          ),
          MdCode(:final text) => TextSpan(
            text: text,
            style: TextStyle(
              fontFamily: 'monospace',
              fontSize: (base.fontSize ?? 16) - 1,
              backgroundColor: theme.colorScheme.outline.withValues(alpha: .35),
            ),
          ),
          MdMath(:final tex, :final display) => WidgetSpan(
            alignment: PlaceholderAlignment.middle,
            child: InlineMath(tex: tex, style: base, display: display),
          ),
          MdCite(:final index) =>
            (hasCitation?.call(index) ?? false)
                ? WidgetSpan(
                    alignment: PlaceholderAlignment.middle,
                    child: CitationChip(
                      index: index,
                      onTap: () => onCitation?.call(index),
                    ),
                  )
                : TextSpan(text: '[$index]'),
        },
    ];
  }
}

/// Chip `[n]`: cao 20, chữ 12 `tabular-nums`, nền `primarySoft`, chữ `primary`.
class CitationChip extends StatelessWidget {
  const new({required this.index, required this.onTap, super.key});

  final int index;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Semantics(
      button: true,
      label: context.l10n.aiCitationChip('$index'),
      excludeSemantics: true,
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 2),
        child: Material(
          color: context.appColors.primarySoft,
          borderRadius: BorderRadius.circular(AppRadius.control),
          child: InkWell(
            borderRadius: BorderRadius.circular(AppRadius.control),
            onTap: onTap,
            child: ConstrainedBox(
              constraints: const BoxConstraints(minWidth: 28, minHeight: 20),
              child: Center(
                widthFactor: 1,
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 6),
                  child: Text(
                    '[$index]',
                    style: theme.textTheme.labelSmall?.copyWith(
                      color: theme.colorScheme.primary,
                      fontSize: 12,
                      height: 1.2,
                      fontFeatures: const [FontFeature.tabularFigures()],
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class _CodeBlock extends StatelessWidget {
  const new({required this.code, required this.caret});

  final String code;
  final bool caret;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return DecoratedBox(
      decoration: BoxDecoration(
        color: theme.colorScheme.outline.withValues(alpha: .3),
        borderRadius: BorderRadius.circular(AppRadius.control),
      ),
      child: SingleChildScrollView(
        scrollDirection: Axis.horizontal,
        padding: const EdgeInsets.all(AppSpacing.md),
        child: Text(
          caret ? '$code▍' : code,
          style: theme.textTheme.bodyMedium?.copyWith(fontFamily: 'monospace'),
        ),
      ),
    );
  }
}

/// `▍` nhấp nháy chỉ bằng opacity; tắt khi người dùng giảm chuyển động.
class _Caret extends StatefulWidget {
  const new();

  @override
  State<_Caret> createState() => _CaretState();
}

class _CaretState extends State<_Caret> with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 900),
  );

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.disableAnimationsOf(context)) {
      _c.stop();
    } else if (!_c.isAnimating) {
      _c.repeat(reverse: true);
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) => ExcludeSemantics(
    child: FadeTransition(
      opacity: Tween<double>(begin: .15, end: 1).animate(_c),
      child: Text(
        '▍',
        style: TextStyle(color: Theme.of(context).colorScheme.primary),
      ),
    ),
  );
}

/// Công thức LaTeX trong dòng; lỗi cú pháp (hoặc model viết dở) ⇒ hiện nguyên
/// văn bản để không mất nội dung.
class InlineMath extends StatelessWidget {
  const new({
    required this.tex,
    required this.style,
    this.display = false,
    super.key,
  });

  final String tex;
  final TextStyle style;

  /// Viết bằng `$$…$$` hoặc `\[…\]` giữa câu ⇒ cỡ "display" (phân số to, rõ).
  final bool display;

  @override
  Widget build(BuildContext context) => Semantics(
    label: tex,
    excludeSemantics: true,
    // Công thức dài hơn bề ngang dòng ⇒ cuộn ngang thay vì tràn.
    child: SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      child: Math.tex(
        tex,
        mathStyle: display ? MathStyle.display : MathStyle.text,
        textStyle: style,
        onErrorFallback: (_) => Text(prettyMath(tex), style: style),
      ),
    ),
  );
}

/// Công thức LaTeX dạng khối: căn trái, cuộn ngang khi dài hơn màn hình.
class MathBlock extends StatelessWidget {
  const new({required this.tex, required this.style, super.key});

  final String tex;
  final TextStyle style;

  @override
  Widget build(BuildContext context) => Semantics(
    label: tex,
    excludeSemantics: true,
    child: SingleChildScrollView(
      scrollDirection: Axis.horizontal,
      padding: const EdgeInsets.symmetric(vertical: AppSpacing.xs),
      child: Math.tex(
        tex,
        textStyle: style.copyWith(fontSize: (style.fontSize ?? 16) + 2),
        onErrorFallback: (_) => Text(prettyMath(tex), style: style),
      ),
    ),
  );
}

/// Một đoạn chữ ngắn của AI (thẻ ôn, câu hỏi/đáp án quiz, ý tóm tắt, dòng
/// xem trước…) có công thức ở bất kỳ vị trí nào: `$…$`, `$$…$$`, `\(…\)`,
/// `\[…\]` vẽ bằng KaTeX, phần chữ được làm đẹp `x^2` → `x²` ([prettyMath]).
/// Không tách khối/danh sách như [MarkdownText] — thay thế trực tiếp cho
/// `Text(prettyMath(s))`, giữ [maxLines]/[overflow]/[textAlign].
class MathText extends StatelessWidget {
  const new(
    this.text, {
    this.style,
    this.strutStyle,
    this.textAlign,
    this.maxLines,
    this.overflow,
    super.key,
  });

  final String text;

  /// Ép chiều cao dòng (vd. chữ nằm đúng dòng kẻ của thẻ ghi nhớ, Đợt 12).
  final StrutStyle? strutStyle;
  final TextStyle? style;
  final TextAlign? textAlign;
  final int? maxLines;
  final TextOverflow? overflow;

  @override
  Widget build(BuildContext context) {
    final base = DefaultTextStyle.of(context).style.merge(style);
    final spans = parseInline(text);
    if (spans.every((s) => s is MdText)) {
      return Text(
        prettyMath(text),
        style: style,
        strutStyle: strutStyle,
        textAlign: textAlign,
        maxLines: maxLines,
        overflow: overflow,
      );
    }
    return Text.rich(
      TextSpan(
        children: [
          for (final s in spans)
            switch (s) {
              MdMath(:final tex, :final display) => WidgetSpan(
                alignment: PlaceholderAlignment.middle,
                child: InlineMath(tex: tex, style: base, display: display),
              ),
              MdBold(:final text) => TextSpan(
                text: prettyMath(text),
                style: const TextStyle(fontWeight: FontWeight.w700),
              ),
              MdText(:final text) => TextSpan(text: prettyMath(text)),
              MdCode(:final text) => TextSpan(text: text),
              MdCite(:final index) => TextSpan(text: '[$index]'),
            },
        ],
      ),
      style: style,
      strutStyle: strutStyle,
      textAlign: textAlign,
      maxLines: maxLines,
      overflow: overflow,
    );
  }
}
