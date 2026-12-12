import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:intl/intl.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/theme/app_transitions.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/data/dto/study_item.dart';
import 'package:tutorplatform/features/ai/data/flashcard_memory_store.dart';
import 'package:tutorplatform/features/ai/domain/spaced_repetition.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

enum _Mode { loading, reviewing, finished, nothingDue }

/// Bộ thẻ ôn kiểu lặp lại ngắt quãng (Đợt 4 B5): vuốt phải = Đã nhớ, vuốt
/// trái = Chưa nhớ, chạm để lật; hai nút dưới đáy làm cùng việc (cho trình đọc
/// màn hình). Chỉ đưa ra thẻ đến hạn; tiến độ lưu trên máy theo [deckId].
/// Giảm chuyển động ⇒ lật bằng cross-fade, thẻ không bay.
class FlashcardView extends ConsumerStatefulWidget {
  const new({required this.deck, required this.deckId, super.key});

  final FlashcardDeck deck;
  final String deckId;

  @override
  ConsumerState<FlashcardView> createState() => _FlashcardViewState();
}

class _FlashcardViewState extends ConsumerState<FlashcardView>
    with SingleTickerProviderStateMixin {
  /// Kéo quá tỉ lệ bề rộng này (hoặc vẩy nhanh) thì chốt thẻ.
  static const _commitFraction = 0.28;
  static const _flingVelocity = 700.0;

  late final FlashcardMemoryStore _store = ref.read(
    flashcardMemoryStoreProvider,
  );
  late final DateTime Function() _now = ref.read(flashcardClockProvider);
  late final Future<void> Function(SwipeHaptic) _haptic = ref.read(
    flashcardHapticProvider,
  );
  late final AnimationController _fly = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 180),
  );

  _Mode _mode = _Mode.loading;
  Map<String, CardMemory> _memory = {};
  List<int> _queue = [];
  var _pos = 0;
  final Set<int> _known = {};
  final List<int> _missed = [];
  var _back = false;
  var _dx = 0.0;
  var _pastThreshold = false;
  var _busy = false;

  List<Flashcard> get _cards => widget.deck.cards;

  List<String> get _keys => [for (final c in _cards) cardKey(c.front)];

  @override
  void initState() {
    super.initState();
    unawaited(_load());
  }

  @override
  void dispose() {
    _fly.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    final memory = await _store.read(widget.deckId);
    if (!mounted) return;
    final queue = Leitner.dueQueue(_keys, memory, _now());
    setState(() {
      _memory = memory;
      _start(queue);
    });
  }

  void _start(List<int> queue) {
    _queue = queue;
    _pos = 0;
    _known.clear();
    _missed.clear();
    _back = false;
    _dx = 0;
    _mode = queue.isEmpty ? _Mode.nothingDue : _Mode.reviewing;
  }

  Future<void> _mark({required bool known}) async {
    if (_busy || _mode != _Mode.reviewing) return;
    _busy = true;
    final index = _queue[_pos];
    final key = _keys[index];
    unawaited(_haptic(SwipeHaptic.commit));
    if (!MediaQuery.disableAnimationsOf(context)) {
      final width = context.size?.width ?? 400;
      final from = _dx;
      final to = (known ? 1 : -1) * width * 1.3;
      void listener() => setState(() => _dx = from + (to - from) * _fly.value);
      _fly.addListener(listener);
      await _fly.forward(from: 0);
      _fly.removeListener(listener);
      if (!mounted) return;
    }
    _memory = {
      ..._memory,
      key: Leitner.review(_memory[key], known: known, now: _now()),
    };
    unawaited(_store.write(widget.deckId, _memory));
    setState(() {
      if (known) {
        _known.add(index);
      } else {
        _missed.add(index);
      }
      _dx = 0;
      _back = false;
      _pastThreshold = false;
      if (_pos >= _queue.length - 1) {
        _mode = _Mode.finished;
      } else {
        _pos++;
      }
    });
    _busy = false;
  }

  void _onDrag(DragUpdateDetails d) {
    if (_busy) return;
    final width = context.size?.width ?? 400;
    setState(() => _dx += d.delta.dx);
    final past = _dx.abs() > width * _commitFraction;
    if (past != _pastThreshold) {
      _pastThreshold = past;
      if (past) unawaited(_haptic(SwipeHaptic.threshold));
    }
  }

  void _onDragEnd(DragEndDetails d) {
    if (_busy) return;
    final width = context.size?.width ?? 400;
    final v = d.primaryVelocity ?? 0;
    if (_dx.abs() > width * _commitFraction || v.abs() > _flingVelocity) {
      final right = _dx.abs() > width * _commitFraction ? _dx > 0 : v > 0;
      unawaited(_mark(known: right));
    } else {
      setState(() {
        _dx = 0;
        _pastThreshold = false;
      });
    }
  }

  String _nextDueText(BuildContext context) {
    final l10n = context.l10n;
    final next = Leitner.nextDue(_keys, _memory);
    if (next == null) return l10n.aiCardNextToday;
    final now = _now();
    final today = DateTime(now.year, now.month, now.day);
    final days = DateTime(
      next.year,
      next.month,
      next.day,
    ).difference(today).inDays;
    if (days <= 0) return l10n.aiCardNextToday;
    if (days == 1) return l10n.aiCardNextTomorrow;
    return l10n.aiCardNextIn(days, DateFormat('dd/MM', 'vi').format(next));
  }

  @override
  Widget build(BuildContext context) => switch (_mode) {
    _Mode.loading => const _CardSkeleton(),
    _Mode.nothingDue => _Rest(
      title: context.l10n.aiCardNothingDue,
      body: _nextDueText(context),
      primaryLabel: context.l10n.aiCardReviewAll(_cards.length),
      onPrimary: () =>
          setState(() => _start([for (var i = 0; i < _cards.length; i++) i])),
    ),
    _Mode.finished => _Rest(
      title: context.l10n.aiCardDone('${_known.length}', '${_queue.length}'),
      known: _known.length,
      total: _queue.length,
      body: _nextDueText(context),
      primaryLabel: _missed.isEmpty
          ? null
          : context.l10n.aiCardRetryMissed(_missed.length),
      onPrimary: () => setState(() => _start([..._missed])),
      secondaryLabel: context.l10n.aiCardAgain,
      onSecondary: () =>
          setState(() => _start([for (var i = 0; i < _cards.length; i++) i])),
    ),
    _Mode.reviewing => _reviewing(context),
  };

  Widget _reviewing(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final index = _queue[_pos];
    final nextIndex = _pos + 1 < _queue.length ? _queue[_pos + 1] : null;
    final width = MediaQuery.sizeOf(context).width;
    final pull = (_dx / (width * _commitFraction)).clamp(-1.0, 1.0);
    return Column(
      children: [
        Padding(
          padding: const EdgeInsets.fromLTRB(
            AppSpacing.lg,
            AppSpacing.lg,
            AppSpacing.lg,
            AppSpacing.md,
          ),
          child: Row(
            children: [
              Text(
                l10n.aiCardProgress('${_pos + 1}', '${_queue.length}'),
                style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
              ),
              const SizedBox(width: AppSpacing.md),
              Expanded(
                child: Text(
                  l10n.aiCardSwipeHint,
                  textAlign: TextAlign.end,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ),
            ],
          ),
        ),
        // Đợt 12: thẻ cao ~50–60% màn hình (trước đây kéo hết chiều cao), hai nút
        // ngay dưới thẻ; cả cụm căn giữa phần còn lại.
        Expanded(
          child: SafeArea(
            top: false,
            child: LayoutBuilder(
              builder: (context, c) {
                const buttonsHeight = 48 + AppSpacing.lg * 2;
                final target = MediaQuery.sizeOf(context).height * 0.5;
                final cardHeight = math.max<double>(
                  160,
                  math.min(c.maxHeight - buttonsHeight, target),
                );
                return SingleChildScrollView(
                  physics: const NeverScrollableScrollPhysics(),
                  child: ConstrainedBox(
                    constraints: BoxConstraints(minHeight: c.maxHeight),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        SizedBox(
                          height: cardHeight,
                          child: Padding(
                            padding: const EdgeInsets.symmetric(
                              horizontal: AppSpacing.lg,
                            ),
                            child: Stack(
                              fit: StackFit.expand,
                              children: [
                                if (nextIndex != null)
                                  Transform.scale(
                                    scale: 0.94 + 0.06 * pull.abs(),
                                    child: _Face(
                                      card: _cards[nextIndex],
                                      box: _memory[_keys[nextIndex]]?.box,
                                      back: false,
                                    ),
                                  ),
                                GestureDetector(
                                  onHorizontalDragUpdate: _onDrag,
                                  onHorizontalDragEnd: _onDragEnd,
                                  child: Transform.translate(
                                    offset: Offset(_dx, 0),
                                    child: Transform.rotate(
                                      angle: pull * 0.12,
                                      child: Stack(
                                        fit: StackFit.expand,
                                        children: [
                                          _FlipCard(
                                            key: ValueKey('card-$_pos-$index'),
                                            card: _cards[index],
                                            box: _memory[_keys[index]]?.box,
                                            back: _back,
                                            onFlip: () =>
                                                setState(() => _back = !_back),
                                          ),
                                          if (_dx != 0)
                                            _Stamp(
                                              known: _dx > 0,
                                              strength: pull.abs(),
                                            ),
                                        ],
                                      ),
                                    ),
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                        Padding(
                          padding: const EdgeInsets.all(AppSpacing.lg),
                          child: Row(
                            spacing: AppSpacing.md,
                            children: [
                              Expanded(
                                child: OutlinedButton.icon(
                                  onPressed: () =>
                                      unawaited(_mark(known: false)),
                                  icon: const Icon(
                                    AppIcons.arrowLeft,
                                    size: 18,
                                  ),
                                  label: Text(l10n.aiCardUnknown),
                                ),
                              ),
                              Expanded(
                                child: FilledButton.icon(
                                  onPressed: () =>
                                      unawaited(_mark(known: true)),
                                  icon: const Icon(AppIcons.check, size: 18),
                                  label: Text(l10n.aiCardKnown),
                                ),
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                  ),
                );
              },
            ),
          ),
        ),
      ],
    );
  }
}

/// Dấu "Nhớ rồi / Ôn lại" hiện dần khi kéo thẻ.
class _Stamp extends StatelessWidget {
  const new({required this.known, required this.strength});

  final bool known;
  final double strength;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final color = known ? colors.success : colors.warning;
    return IgnorePointer(
      child: Align(
        alignment: known ? Alignment.topLeft : Alignment.topRight,
        child: Opacity(
          opacity: strength,
          child: Padding(
            padding: const EdgeInsets.all(AppSpacing.lg),
            child: Transform.rotate(
              angle: known ? -0.18 : 0.18,
              child: DecoratedBox(
                decoration: BoxDecoration(
                  border: Border.all(color: color, width: 2),
                  borderRadius: BorderRadius.circular(AppRadius.control),
                ),
                child: Padding(
                  padding: const EdgeInsets.symmetric(
                    horizontal: AppSpacing.md,
                    vertical: AppSpacing.xs,
                  ),
                  child: Text(
                    known
                        ? context.l10n.aiCardStampKnown
                        : context.l10n.aiCardStampAgain,
                    style: theme.textTheme.titleMedium?.copyWith(color: color),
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

/// Mức nhớ (hộp Leitner) ở góc thẻ: nhãn chữ + 5 vạch. Đợt 12: có nhãn để
/// người xem hiểu dải vạch ("Thẻ mới" / "Mức nhớ 2/5").
class _BoxMeter extends StatelessWidget {
  const new({required this.box});

  final int? box;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final scheme = theme.colorScheme;
    final level = box ?? 0;
    final l10n = context.l10n;
    final label = box == null
        ? l10n.aiCardLevelNew
        : l10n.aiCardLevel(level, Leitner.maxBox);
    return Semantics(
      label: label,
      excludeSemantics: true,
      child: Row(
        mainAxisSize: MainAxisSize.min,
        spacing: AppSpacing.sm,
        children: [
          Text(
            label,
            style: theme.textTheme.labelSmall?.copyWith(
              color: context.appColors.muted,
            ),
          ),
          Row(
            mainAxisSize: MainAxisSize.min,
            spacing: 3,
            children: [
              for (var i = 1; i <= Leitner.maxBox; i++)
                Container(
                  width: 12,
                  height: 4,
                  decoration: BoxDecoration(
                    color: i <= level ? scheme.primary : scheme.outline,
                    borderRadius: BorderRadius.circular(2),
                  ),
                ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Hình học dòng kẻ thẻ ghi nhớ: vạch đỏ ở [top], các dòng cách nhau [gap].
/// Chữ mặt hỏi dùng chiều cao dòng = [gap] và bắt đầu ngay dưới vạch đỏ để
/// chân chữ nằm trên dòng kẻ như viết trong vở (Đợt 12).
abstract final class IndexCardRules {
  static const double top = 56;
  static const double gap = 36;

  /// Dịch khối chữ xuống để chân chữ chạm dòng kẻ (chữ cỡ 22, dòng 36 px:
  /// chân chữ cách đỉnh dòng ~27 px ⇒ đẩy xuống ~6 px).
  static const double baselineNudge = 6;
}

class _Face extends StatelessWidget {
  const new({
    required this.card,
    required this.box,
    required this.back,
    super.key,
  });

  final Flashcard card;
  final int? box;
  final bool back;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final outline = theme.colorScheme.outline;
    final side = BorderSide(color: outline);
    // Đợt 11: "thẻ ghi nhớ" giấy thật — mặt hỏi kẻ dòng ngang với một vạch
    // đỏ phía trên, mặt đáp nền xanh nhạt; mép dưới dày như thẻ dày.
    // Đợt 12: chữ mặt hỏi viết trên dòng kẻ (dòng chữ = khoảng kẻ).
    final style = back
        ? theme.textTheme.titleMedium
        : theme.textTheme.headlineSmall;
    final strut = back
        ? null
        : StrutStyle(
            fontFamily: style?.fontFamily,
            fontSize: style?.fontSize,
            height: IndexCardRules.gap / (style?.fontSize ?? 22),
            forceStrutHeight: true,
          );
    return DecoratedBox(
      decoration: BoxDecoration(
        color: back ? colors.primarySoft : theme.colorScheme.surface,
        borderRadius: BorderRadius.circular(AppRadius.card),
        border: Border(
          top: side,
          left: side,
          right: side,
          bottom: BorderSide(color: outline, width: AppRadius.edge),
        ),
      ),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(AppRadius.card),
        child: CustomPaint(
          painter: back
              ? null
              : _IndexCardPainter(
                  line: colors.gridLine,
                  margin: colors.marginLine,
                ),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(
              AppSpacing.xl,
              AppSpacing.lg,
              AppSpacing.xl,
              AppSpacing.md,
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Align(
                  alignment: Alignment.topRight,
                  child: _BoxMeter(box: box),
                ),
                Expanded(
                  child: back
                      ? Center(
                          child: SingleChildScrollView(
                            child: MathText(
                              card.back,
                              textAlign: TextAlign.center,
                              style: style,
                            ),
                          ),
                        )
                      : Padding(
                          // Từ đáy hàng nhãn mức nhớ tới vạch đỏ đầu thẻ.
                          padding: const EdgeInsets.only(
                            top:
                                IndexCardRules.top -
                                AppSpacing.lg -
                                _meterHeight +
                                IndexCardRules.baselineNudge,
                          ),
                          child: SingleChildScrollView(
                            child: MathText(
                              card.front,
                              textAlign: TextAlign.center,
                              style: style,
                              strutStyle: strut,
                            ),
                          ),
                        ),
                ),
                Text(
                  context.l10n.aiCardFlip,
                  textAlign: TextAlign.center,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: colors.muted,
                  ),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }

  /// Chiều cao hàng nhãn mức nhớ (labelSmall 12 × 1.25).
  static const double _meterHeight = 15;
}

/// Dòng kẻ ngang của thẻ ghi nhớ + vạch đỏ đầu thẻ.
class _IndexCardPainter extends CustomPainter {
  new({required this.line, required this.margin});

  final Color line;
  final Color margin;

  @override
  void paint(Canvas canvas, Size size) {
    const top = IndexCardRules.top;
    const gap = IndexCardRules.gap;
    final ruled = Paint()
      ..color = line
      ..strokeWidth = 1;
    for (var y = top + gap; y < size.height - 8; y += gap) {
      canvas.drawLine(Offset(0, y), Offset(size.width, y), ruled);
    }
    canvas.drawLine(
      const Offset(0, top),
      Offset(size.width, top),
      Paint()
        ..color = margin
        ..strokeWidth = 1.6,
    );
  }

  @override
  bool shouldRepaint(_IndexCardPainter old) =>
      old.line != line || old.margin != margin;
}

/// Lật thẻ 3D thật (Đợt 12): xoay quanh trục dọc 180° có phối cảnh, nửa đầu
/// thấy mặt hỏi, nửa sau mặt đáp (đã xoay bù để chữ không bị ngược).
/// Giảm chuyển động ⇒ cross-fade, không xoay.
class _FlipCard extends StatefulWidget {
  const new({
    required this.card,
    required this.box,
    required this.back,
    required this.onFlip,
    super.key,
  });

  final Flashcard card;
  final int? box;
  final bool back;
  final VoidCallback onFlip;

  static const Duration duration = Duration(milliseconds: 420);

  @override
  State<_FlipCard> createState() => _FlipCardState();
}

class _FlipCardState extends State<_FlipCard>
    with SingleTickerProviderStateMixin {
  late final AnimationController _c = AnimationController(
    vsync: this,
    duration: _FlipCard.duration,
    value: widget.back ? 1 : 0,
  );

  @override
  void didUpdateWidget(_FlipCard old) {
    super.didUpdateWidget(old);
    if (old.back == widget.back) return;
    if (MediaQuery.disableAnimationsOf(context)) {
      _c.value = widget.back ? 1 : 0;
    } else if (widget.back) {
      _c.forward();
    } else {
      _c.reverse();
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final reduce = MediaQuery.disableAnimationsOf(context);
    Widget face({required bool back}) => _Face(
      key: ValueKey(back),
      card: widget.card,
      box: widget.box,
      back: back,
    );
    return Semantics(
      button: true,
      child: GestureDetector(
        onTap: widget.onFlip,
        child: reduce
            ? AnimatedSwitcher(
                duration: const Duration(milliseconds: 120),
                child: face(back: widget.back),
              )
            : AnimatedBuilder(
                animation: _c,
                builder: (context, _) {
                  final t = Curves.easeInOutCubic.transform(_c.value);
                  final angle = t * math.pi;
                  final showBack = angle > math.pi / 2;
                  return Transform(
                    alignment: Alignment.center,
                    transform: Matrix4.identity()
                      ..setEntry(3, 2, 0.0015)
                      ..rotateY(angle),
                    child: showBack
                        ? Transform(
                            alignment: Alignment.center,
                            transform: Matrix4.rotationY(math.pi),
                            child: face(back: true),
                          )
                        : face(back: false),
                  );
                },
              ),
      ),
    );
  }
}

/// Màn nghỉ: hết thẻ đến hạn hoặc vừa ôn xong.
class _Rest extends StatelessWidget {
  const new({
    required this.title,
    required this.body,
    this.primaryLabel,
    this.onPrimary,
    this.secondaryLabel,
    this.onSecondary,
    this.known,
    this.total,
  });

  final String title;

  /// Có cả hai ⇒ vòng "đã nhớ x/y" thay cho biểu tượng (màn tổng kết).
  final int? known;
  final int? total;
  final String body;
  final String? primaryLabel;
  final VoidCallback? onPrimary;
  final String? secondaryLabel;
  final VoidCallback? onSecondary;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(AppSpacing.xl),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            if (known != null && total != null && total! > 0)
              Center(
                child: _KnownRing(known: known!, total: total!),
              )
            else
              Icon(AppIcons.cards, size: 40, color: theme.colorScheme.primary),
            const SizedBox(height: AppSpacing.md),
            Text(
              title,
              style: theme.textTheme.titleLarge,
              textAlign: TextAlign.center,
            ),
            const SizedBox(height: AppSpacing.sm),
            Text(
              body,
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyMedium?.copyWith(
                color: context.appColors.muted,
              ),
            ),
            const SizedBox(height: AppSpacing.xl),
            if (primaryLabel != null)
              FilledButton(onPressed: onPrimary, child: Text(primaryLabel!)),
            if (secondaryLabel != null) ...[
              const SizedBox(height: AppSpacing.sm),
              OutlinedButton(
                onPressed: onSecondary,
                child: Text(secondaryLabel!),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// Khung đúng hình thẻ ôn (thanh tiến độ, thẻ, hai nút) trong lúc đọc lịch ôn
/// đã lưu trên máy.
class _CardSkeleton extends StatelessWidget {
  const new();

  @override
  Widget build(BuildContext context) => Semantics(
    label: context.l10n.commonLoading,
    liveRegion: true,
    child: const Padding(
      padding: EdgeInsets.all(AppSpacing.lg),
      child: Column(
        children: [
          Skeleton(height: 6, radius: 3),
          SizedBox(height: AppSpacing.lg),
          Expanded(
            child: Skeleton(height: double.infinity, radius: AppRadius.card),
          ),
          SizedBox(height: AppSpacing.lg),
          Row(
            children: [
              Expanded(child: Skeleton(height: 48, radius: AppRadius.control)),
              SizedBox(width: AppSpacing.md),
              Expanded(child: Skeleton(height: 48, radius: AppRadius.control)),
            ],
          ),
        ],
      ),
    ),
  );
}

/// Vòng "đã nhớ x/y" ở màn tổng kết: cung `primary` chạy từ 0 tới tỉ lệ nhớ
/// trong 250ms với easing thương hiệu (đứng yên nếu "giảm chuyển động"), số ở
/// giữa dùng chữ số đều. Ẩn khỏi trình đọc màn hình: tiêu đề ngay dưới đã đọc
/// "nhớ x/y".
class _KnownRing extends StatelessWidget {
  const new({required this.known, required this.total});

  final int known;
  final int total;

  static const duration = Duration(milliseconds: 250);

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final ratio = (known / total).clamp(0.0, 1.0);
    final reduce = MediaQuery.disableAnimationsOf(context);
    return ExcludeSemantics(
      child: SizedBox.square(
        dimension: 112,
        child: TweenAnimationBuilder<double>(
          tween: Tween(begin: reduce ? ratio : 0, end: ratio),
          duration: duration,
          curve: SoftPageTransitionsBuilder.easing,
          builder: (context, value, _) => Stack(
            fit: StackFit.expand,
            children: [
              CircularProgressIndicator(
                value: value,
                strokeWidth: 8,
                strokeCap: StrokeCap.round,
                color: theme.colorScheme.primary,
                backgroundColor: theme.colorScheme.outlineVariant,
              ),
              Center(
                child: Text(
                  '$known/$total',
                  style: theme.textTheme.headlineSmall?.copyWith(
                    fontFeatures: const [FontFeature.tabularFigures()],
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
