import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/audio/recorder.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/segment_label.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/data/voice_ask_api.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/domain/voice_ask.dart';
import 'package:tutorplatform/features/ai/domain/voice_speech.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/local_badge.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/markdown_text.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// `/tro-giang/hoi-bang-giong`: giữ nút micro nói tiếng Việt → Whisper trên
/// máy chủ của lớp chép lời → trợ giảng trả lời bằng chữ (stream) và đọc to
/// từng câu bằng giọng đọc của điện thoại.
class VoiceAskScreen extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<VoiceAskScreen> createState() => _VoiceAskScreenState();
}

class _VoiceAskScreenState extends ConsumerState<VoiceAskScreen> {
  VoiceAskController? _created;
  VoiceAskController get _controller => _created!;
  final _scroll = ScrollController();
  int _lastLength = 0;

  @override
  void initState() {
    super.initState();
    // Hai provider autoDispose: giữ sống suốt màn (đọc rồi bỏ sẽ huỷ micro).
    ref
      ..listenManual(voiceRecorderProvider, (_, _) {})
      ..listenManual(voiceSpeakerProvider, (_, _) {});
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    // Tạo một lần, khi đã đọc được chuỗi (bảng phát âm, tiêu đề hội thoại).
    if (_created != null) return;
    final l10n = context.l10n;
    _created = VoiceAskController(
      recorder: ref.read(voiceRecorderProvider),
      permissions: ref.read(permissionGatewayProvider),
      backend: ref.read(voiceAskBackendProvider),
      speaker: ref.read(voiceSpeakerProvider),
      lexicon: SpeechLexicon.parse(l10n.speechLexicon),
      conversationTitle: l10n.voiceConversationTitle,
      haptic: ref.read(voiceHapticProvider),
      now: ref.read(voiceClockProvider),
    )..addListener(_follow);
  }

  /// Cuộn theo câu trả lời đang chạy.
  void _follow() {
    final turns = _controller.state.turns;
    final length = turns.isEmpty ? 0 : turns.last.answer.length + turns.length;
    if (length == _lastLength) return;
    _lastLength = length;
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (!_scroll.hasClients) return;
      _scroll.animateTo(
        _scroll.position.maxScrollExtent,
        duration: _motion,
        curve: _curve,
      );
    });
  }

  @override
  void dispose() {
    _controller
      ..removeListener(_follow)
      ..dispose();
    _scroll.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return ListenableBuilder(
      listenable: _controller,
      builder: (context, _) {
        final s = _controller.state;
        return Scaffold(
          appBar: AppBar(
            title: Text(l10n.voiceTitle),
            actions: [
              IconButton(
                tooltip: s.muted ? l10n.voiceUnmute : l10n.voiceMute,
                isSelected: !s.muted,
                onPressed: _controller.toggleMute,
                icon: Icon(
                  s.muted ? AppIcons.speakerSlash : AppIcons.speakerHigh,
                ),
              ),
            ],
          ),
          body: SafeArea(
            child: Column(
              children: [
                Expanded(
                  child: s.turns.isEmpty
                      ? _Intro(
                          mode: s.mode,
                          onMode: _controller.setMode,
                          voiceMissing: s.voiceMissing,
                        )
                      : _Turns(
                          state: s,
                          scroll: _scroll,
                          onReplay: _controller.replay,
                          onStopSpeaking: _controller.stopSpeaking,
                        ),
                ),
                _Dock(controller: _controller, state: s),
              ],
            ),
          ),
        );
      },
    );
  }
}

const _motion = Duration(milliseconds: 220);
const _curve = Cubic(0.2, 0.8, 0.2, 1);

String _seconds(int ms) => (ms / 1000).toStringAsFixed(1).replaceAll('.', ',');

class _Intro extends StatelessWidget {
  const new({
    required this.mode,
    required this.onMode,
    required this.voiceMissing,
  });

  final AiMode mode;
  final ValueChanged<AiMode> onMode;
  final bool voiceMissing;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final muted = context.appColors.muted;
    return ListView(
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.xl,
        AppSpacing.lg,
        AppSpacing.lg,
      ),
      children: [
        const LocalBadge(),
        const SizedBox(height: AppSpacing.lg),
        Text(l10n.voiceHeadline, style: theme.textTheme.headlineSmall),
        const SizedBox(height: AppSpacing.sm),
        Text(
          l10n.voiceIntro,
          style: theme.textTheme.bodyLarge?.copyWith(color: muted),
        ),
        const SizedBox(height: AppSpacing.xl),
        Text(l10n.voiceModeLabel, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.sm),
        SegmentedButton<AiMode>(
          showSelectedIcon: false,
          segments: [
            ButtonSegment(
              value: AiMode.explain,
              label: SegmentLabel(l10n.voiceModeExplain),
            ),
            ButtonSegment(
              value: AiMode.hint,
              label: SegmentLabel(l10n.voiceModeHint),
            ),
          ],
          selected: {mode},
          onSelectionChanged: (v) => onMode(v.first),
        ),
        const SizedBox(height: AppSpacing.xl),
        Text(l10n.voiceTryLabel, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.sm),
        for (final example in [l10n.voiceExample1, l10n.voiceExample2])
          Padding(
            padding: const EdgeInsets.only(bottom: AppSpacing.sm),
            child: DecoratedBox(
              decoration: BoxDecoration(
                border: Border(
                  left: BorderSide(color: theme.colorScheme.primary, width: 2),
                ),
              ),
              child: Padding(
                padding: const EdgeInsets.only(left: AppSpacing.md),
                child: Text(
                  '“$example”',
                  style: theme.textTheme.bodyLarge?.copyWith(
                    fontStyle: FontStyle.italic,
                  ),
                ),
              ),
            ),
          ),
        if (voiceMissing) ...[
          const SizedBox(height: AppSpacing.md),
          _Notice(text: l10n.voiceMissing),
        ],
      ],
    );
  }
}

class _Turns extends StatelessWidget {
  const new({
    required this.state,
    required this.scroll,
    required this.onReplay,
    required this.onStopSpeaking,
  });

  final VoiceAskState state;
  final ScrollController scroll;
  final ValueChanged<int> onReplay;
  final VoidCallback onStopSpeaking;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return ListView(
      controller: scroll,
      padding: const EdgeInsets.fromLTRB(
        AppSpacing.lg,
        AppSpacing.md,
        AppSpacing.lg,
        AppSpacing.lg,
      ),
      children: [
        if (state.voiceMissing) ...[
          _Notice(text: l10n.voiceMissing),
          const SizedBox(height: AppSpacing.md),
        ],
        for (final (i, t) in state.turns.indexed) ...[
          if (i > 0) const Divider(height: AppSpacing.xxl),
          _TurnView(
            turn: t,
            speaking: state.speakingIndex == i,
            canReplay: !state.voiceMissing,
            onReplay: () => onReplay(i),
            onStopSpeaking: onStopSpeaking,
          ),
        ],
      ],
    );
  }
}

class _TurnView extends StatelessWidget {
  const new({
    required this.turn,
    required this.speaking,
    required this.canReplay,
    required this.onReplay,
    required this.onStopSpeaking,
  });

  final VoiceTurn turn;
  final bool speaking;
  final bool canReplay;
  final VoidCallback onReplay;
  final VoidCallback onStopSpeaking;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final waiting =
        turn.status == VoiceTurnStatus.streaming && turn.answer.isEmpty;
    final settled = turn.status != VoiceTurnStatus.streaming;
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Icon(AppIcons.microphone, size: 16, color: colors.muted),
            const SizedBox(width: AppSpacing.xs),
            Text(
              l10n.voiceYouAsked,
              style: theme.textTheme.labelMedium?.copyWith(color: colors.muted),
            ),
          ],
        ),
        const SizedBox(height: AppSpacing.xs),
        Text(
          turn.question,
          style: theme.textTheme.titleMedium?.copyWith(height: 1.4),
        ),
        const SizedBox(height: AppSpacing.md),
        if (waiting)
          Semantics(
            label: l10n.voiceThinking,
            child: const Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Skeleton(height: 14),
                SizedBox(height: AppSpacing.sm),
                Skeleton(height: 14),
                SizedBox(height: AppSpacing.sm),
                Skeleton(width: 180, height: 14),
              ],
            ),
          )
        else
          MarkdownText(text: turn.answer),
        if (turn.status == VoiceTurnStatus.failed) ...[
          const SizedBox(height: AppSpacing.sm),
          _Notice(
            text: errorMessage(turn.error ?? const AppException(status: 503)),
            danger: true,
          ),
        ],
        if (turn.status == VoiceTurnStatus.stopped) ...[
          const SizedBox(height: AppSpacing.xs),
          Text(
            l10n.voiceStopped,
            style: theme.textTheme.bodySmall?.copyWith(color: colors.muted),
          ),
        ],
        const SizedBox(height: AppSpacing.sm),
        Row(
          children: [
            Expanded(
              child: Text(
                [
                  l10n.voiceHeard(_seconds(turn.listenMs)),
                  l10n.voiceTranscribed(_seconds(turn.transcribeMs)),
                  if (turn.firstTokenMs case final ms?)
                    l10n.voiceFirstWord(_seconds(ms)),
                ].join(' · '),
                style: theme.textTheme.bodySmall?.copyWith(
                  color: colors.muted,
                  fontFeatures: const [FontFeature.tabularFigures()],
                ),
              ),
            ),
            if (speaking)
              TextButton.icon(
                onPressed: onStopSpeaking,
                icon: const _SoundBars(),
                label: Text(l10n.voiceStopReading),
              )
            else if (settled && canReplay && turn.answer.isNotEmpty)
              TextButton.icon(
                onPressed: onReplay,
                icon: const Icon(AppIcons.speakerHigh, size: 18),
                label: Text(l10n.voiceReadAgain),
              ),
          ],
        ),
      ],
    );
  }
}

/// Ba vạch nhấp nhô khi đang đọc to (đứng yên nếu giảm chuyển động).
class _SoundBars extends StatefulWidget {
  const new();

  @override
  State<_SoundBars> createState() => _SoundBarsState();
}

class _SoundBarsState extends State<_SoundBars>
    with SingleTickerProviderStateMixin {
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
      _c.repeat();
    }
  }

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final color = Theme.of(context).colorScheme.primary;
    return SizedBox(
      width: 18,
      height: 18,
      child: AnimatedBuilder(
        animation: _c,
        builder: (context, _) => Row(
          mainAxisAlignment: MainAxisAlignment.spaceEvenly,
          crossAxisAlignment: CrossAxisAlignment.end,
          children: [
            for (var i = 0; i < 3; i++)
              Container(
                width: 3,
                height:
                    6 +
                    10 *
                        (0.5 +
                            0.5 * math.sin((_c.value + i / 3) * 2 * math.pi)),
                decoration: BoxDecoration(
                  color: color,
                  borderRadius: BorderRadius.circular(2),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _Notice extends StatelessWidget {
  const new({required this.text, this.danger = false});

  final String text;
  final bool danger;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final colors = context.appColors;
    final tone = danger ? theme.colorScheme.error : colors.warning;
    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Padding(
          padding: const EdgeInsets.only(top: 2),
          child: Icon(AppIcons.warningCircle, size: 18, color: tone),
        ),
        const SizedBox(width: AppSpacing.sm),
        Expanded(child: Text(text, style: theme.textTheme.bodyMedium)),
      ],
    );
  }
}

/// Khu nút micro ở đáy: giữ để nói, thả để gửi, kéo ra ngoài để huỷ.
class _Dock extends StatefulWidget {
  const new({required this.controller, required this.state});

  final VoiceAskController controller;
  final VoiceAskState state;

  @override
  State<_Dock> createState() => _DockState();
}

class _DockState extends State<_Dock> {
  static const double _size = 88;
  Offset? _down;
  bool _leaving = false;

  VoiceAskController get _c => widget.controller;

  void _onDown(PointerDownEvent e) {
    _down = e.localPosition;
    setState(() => _leaving = false);
    unawaited(_c.pressStart());
  }

  void _onMove(PointerMoveEvent e) {
    final start = _down;
    if (start == null) return;
    final leaving = (e.localPosition - start).distance > _size;
    if (leaving != _leaving) setState(() => _leaving = leaving);
  }

  void _onUp(PointerUpEvent e) {
    _down = null;
    final cancel = _leaving;
    setState(() => _leaving = false);
    unawaited(cancel ? _c.pressCancel() : _c.pressEnd());
  }

  void _onCancel(PointerCancelEvent e) {
    _down = null;
    setState(() => _leaving = false);
    unawaited(_c.pressCancel());
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final s = widget.state;
    final listening = s.phase == VoicePhase.listening;
    final caption = switch (s.phase) {
      VoicePhase.listening when _leaving => l10n.voiceReleaseToCancel,
      VoicePhase.listening => l10n.voiceListening(
        '${s.elapsed.inSeconds ~/ 60}:'
        '${(s.elapsed.inSeconds % 60).toString().padLeft(2, '0')}',
      ),
      VoicePhase.transcribing => l10n.voiceTranscribing,
      VoicePhase.thinking => l10n.voiceThinking,
      VoicePhase.answering => l10n.voiceAnswering,
      _ => switch (s.notice) {
        VoiceNotice.tooShort => l10n.voiceTooShort,
        VoiceNotice.notHeard => l10n.voiceNotHeard,
        VoiceNotice.none when s.error != null => errorMessage(s.error!),
        VoiceNotice.none => l10n.voiceHold,
      },
    };
    final warn =
        s.phase == VoicePhase.idle &&
        (s.notice != VoiceNotice.none || s.error != null);
    final disabled = s.phase == VoicePhase.transcribing;
    final reduce = MediaQuery.disableAnimationsOf(context);

    return DecoratedBox(
      decoration: BoxDecoration(
        color: theme.colorScheme.surface,
        border: Border(top: BorderSide(color: theme.colorScheme.outline)),
      ),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.lg,
          AppSpacing.md,
          AppSpacing.lg,
          AppSpacing.lg,
        ),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            if (s.phase == VoicePhase.rationale ||
                s.phase == VoicePhase.blocked)
              _Permission(
                controller: _c,
                blocked: s.phase == VoicePhase.blocked,
              )
            else ...[
              Semantics(
                liveRegion: true,
                child: Text(
                  caption,
                  textAlign: TextAlign.center,
                  style: theme.textTheme.bodyMedium?.copyWith(
                    color: warn
                        ? colors.warning
                        : (_leaving ? theme.colorScheme.error : colors.muted),
                    fontFeatures: const [FontFeature.tabularFigures()],
                  ),
                ),
              ),
              const SizedBox(height: AppSpacing.md),
              Row(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  const SizedBox(width: 96),
                  Semantics(
                    button: true,
                    label: l10n.voiceHoldButton,
                    child: Listener(
                      onPointerDown: disabled ? null : _onDown,
                      onPointerMove: disabled ? null : _onMove,
                      onPointerUp: disabled ? null : _onUp,
                      onPointerCancel: disabled ? null : _onCancel,
                      child: _MicButton(
                        size: _size,
                        listening: listening,
                        leaving: _leaving,
                        level: reduce ? 0 : s.level,
                        busy: disabled,
                      ),
                    ),
                  ),
                  SizedBox(
                    width: 96,
                    child:
                        s.phase == VoicePhase.thinking ||
                            s.phase == VoicePhase.answering
                        ? TextButton.icon(
                            onPressed: () => unawaited(_c.stop()),
                            icon: const Icon(AppIcons.stop, size: 18),
                            label: Text(l10n.voiceStop),
                          )
                        : null,
                  ),
                ],
              ),
            ],
          ],
        ),
      ),
    );
  }
}

class _MicButton extends StatelessWidget {
  const new({
    required this.size,
    required this.listening,
    required this.leaving,
    required this.level,
    required this.busy,
  });

  final double size;
  final bool listening;
  final bool leaving;
  final double level;
  final bool busy;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    final fill = leaving
        ? scheme.error
        : (busy ? colors.primarySoft : scheme.primary);
    final ring = listening ? 1 + 0.35 * level.clamp(0, 1) : 1.0;
    return SizedBox(
      width: size * 1.4,
      height: size * 1.4,
      child: Stack(
        alignment: Alignment.center,
        children: [
          AnimatedScale(
            scale: listening ? ring * 1.25 : 0.9,
            duration: const Duration(milliseconds: 120),
            child: AnimatedOpacity(
              opacity: listening ? 1 : 0,
              duration: _motion,
              child: Container(
                width: size,
                height: size,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  color: (leaving ? scheme.error : scheme.primary).withValues(
                    alpha: 0.16,
                  ),
                ),
              ),
            ),
          ),
          AnimatedScale(
            scale: listening ? 1.08 : 1,
            duration: _motion,
            curve: _curve,
            child: Container(
              width: size,
              height: size,
              decoration: BoxDecoration(shape: BoxShape.circle, color: fill),
              child: busy
                  ? Padding(
                      padding: EdgeInsets.all(size * 0.32),
                      child: CircularProgressIndicator(
                        strokeWidth: 2.5,
                        color: scheme.primary,
                      ),
                    )
                  : Icon(
                      listening ? AppIcons.waveform : AppIcons.microphone,
                      size: 34,
                      color: scheme.onPrimary,
                    ),
            ),
          ),
        ],
      ),
    );
  }
}

class _Permission extends StatelessWidget {
  const new({required this.controller, required this.blocked});

  final VoiceAskController controller;
  final bool blocked;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        Text(
          blocked ? l10n.voiceMicBlocked : l10n.voiceMicWhy,
          style: theme.textTheme.bodyMedium,
        ),
        const SizedBox(height: AppSpacing.md),
        FilledButton(
          onPressed: () => unawaited(
            blocked ? controller.openSettings() : controller.allowMicrophone(),
          ),
          child: Text(blocked ? l10n.voiceOpenSettings : l10n.voiceAllowMic),
        ),
        TextButton(
          onPressed: controller.dismissPermission,
          child: Text(l10n.voiceLater),
        ),
      ],
    );
  }
}
