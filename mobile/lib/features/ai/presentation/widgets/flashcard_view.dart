import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Bộ thẻ: vuốt ngang, chạm để lật, nút Chưa nhớ/Đã nhớ dính đáy. Giảm chuyển
/// động ⇒ đổi mặt bằng cross-fade thay vì xoay.
class FlashcardView extends StatefulWidget {
  const new({required this.deck, super.key});

  final FlashcardDeck deck;

  @override
  State<FlashcardView> createState() => _FlashcardViewState();
}

class _FlashcardViewState extends State<FlashcardView> {
  final _page = PageController();
  final Set<int> _known = {};
  int _index = 0;
  bool _finished = false;

  List<Flashcard> get _cards => widget.deck.cards;

  @override
  void dispose() {
    _page.dispose();
    super.dispose();
  }

  void _mark({required bool known}) {
    setState(() {
      if (known) {
        _known.add(_index);
      } else {
        _known.remove(_index);
      }
    });
    if (_index >= _cards.length - 1) {
      setState(() => _finished = true);
    } else {
      _page.nextPage(
        duration: const Duration(milliseconds: 200),
        curve: Curves.easeOut,
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    if (_finished) {
      return Center(
        child: Padding(
          padding: const EdgeInsets.all(AppSpacing.xl),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(
                l10n.aiCardDone('${_known.length}', '${_cards.length}'),
                style: theme.textTheme.titleLarge,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: AppSpacing.xl),
              FilledButton(
                onPressed: () => setState(() {
                  _finished = false;
                  _known.clear();
                  _index = 0;
                  if (_page.hasClients) _page.jumpToPage(0);
                }),
                child: Text(l10n.aiCardAgain),
              ),
            ],
          ),
        ),
      );
    }
    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Text(
            l10n.aiCardProgress('${_index + 1}', '${_cards.length}'),
            style: theme.textTheme.bodySmall?.copyWith(
              color: context.appColors.muted,
            ),
          ),
        ),
        Expanded(
          child: PageView.builder(
            controller: _page,
            itemCount: _cards.length,
            onPageChanged: (i) => setState(() => _index = i),
            itemBuilder: (_, i) => Padding(
              padding: const EdgeInsets.symmetric(horizontal: AppSpacing.lg),
              child: _FlipCard(card: _cards[i]),
            ),
          ),
        ),
        SafeArea(
          top: false,
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Row(
              spacing: AppSpacing.md,
              children: [
                Expanded(
                  child: OutlinedButton(
                    onPressed: () => _mark(known: false),
                    child: Text(l10n.aiCardUnknown),
                  ),
                ),
                Expanded(
                  child: FilledButton(
                    onPressed: () => _mark(known: true),
                    child: Text(l10n.aiCardKnown),
                  ),
                ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

class _FlipCard extends StatefulWidget {
  const new({required this.card});

  final Flashcard card;

  @override
  State<_FlipCard> createState() => _FlipCardState();
}

class _FlipCardState extends State<_FlipCard> {
  bool _back = false;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final reduce = MediaQuery.disableAnimationsOf(context);
    Widget face(String text, {required bool back}) => Container(
      key: ValueKey(back),
      width: double.infinity,
      padding: const EdgeInsets.all(AppSpacing.xl),
      decoration: BoxDecoration(
        color: back ? context.appColors.primarySoft : theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border.all(color: theme.colorScheme.outline),
      ),
      child: Center(
        child: SingleChildScrollView(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text(
                text,
                textAlign: TextAlign.center,
                style: back
                    ? theme.textTheme.titleMedium
                    : theme.textTheme.headlineSmall,
              ),
              const SizedBox(height: AppSpacing.xl),
              Text(
                context.l10n.aiCardFlip,
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ],
          ),
        ),
      ),
    );

    return Padding(
      padding: const EdgeInsets.only(bottom: AppSpacing.sm),
      child: Semantics(
        button: true,
        child: GestureDetector(
          onTap: () => setState(() => _back = !_back),
          child: AnimatedSwitcher(
            duration: reduce
                ? const Duration(milliseconds: 120)
                : const Duration(milliseconds: 200),
            transitionBuilder: (child, animation) {
              if (reduce) {
                return FadeTransition(opacity: animation, child: child);
              }
              final isBack = child.key == const ValueKey(true);
              return AnimatedBuilder(
                animation: animation,
                child: child,
                builder: (_, c) {
                  final angle =
                      (isBack ? -1 : 1) * (1 - animation.value) * math.pi / 2;
                  return Transform(
                    alignment: Alignment.center,
                    transform: Matrix4.identity()
                      ..setEntry(3, 2, .001)
                      ..rotateY(angle),
                    child: c,
                  );
                },
              );
            },
            child: _back
                ? face(widget.card.back, back: true)
                : face(widget.card.front, back: false),
          ),
        ),
      ),
    );
  }
}
