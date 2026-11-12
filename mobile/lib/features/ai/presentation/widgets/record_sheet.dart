import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/ai/application/record_controller.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Mở sheet ghi âm; trả văn bản đã chuyển (hoặc `null` nếu huỷ/lỗi). Văn bản
/// được điền vào ô nhập, không tự gửi.
Future<String?> showRecordSheet(BuildContext context) =>
    showModalBottomSheet<String>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      isDismissible: false,
      enableDrag: false,
      builder: (_) => const RecordSheet(),
    );

class RecordSheet extends ConsumerStatefulWidget {
  const new({super.key});

  @override
  ConsumerState<RecordSheet> createState() => _RecordSheetState();
}

class _RecordSheetState extends ConsumerState<RecordSheet> {
  @override
  void initState() {
    super.initState();
    unawaited(Future<void>.microtask(_begin));
  }

  Future<void> _begin() => ref.read(recordControllerProvider.notifier).begin();

  Future<void> _done() async {
    final nav = Navigator.of(context);
    final text = await ref.read(recordControllerProvider.notifier).finish();
    if (!mounted) return;
    if (text != null) nav.pop(text);
  }

  Future<void> _cancel() async {
    final nav = Navigator.of(context);
    await ref.read(recordControllerProvider.notifier).cancel();
    if (mounted) nav.pop();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final s = ref.watch(recordControllerProvider);
    final notifier = ref.read(recordControllerProvider.notifier);

    Widget body;
    switch (s.phase) {
      case RecordPhase.rationale:
        body = _Message(
          title: l10n.aiVoiceRationaleTitle,
          body: l10n.aiVoiceRationaleBody,
          actions: [
            TextButton(onPressed: _cancel, child: Text(l10n.commonCancel)),
            FilledButton(
              onPressed: notifier.allow,
              child: Text(l10n.aiVoiceAllow),
            ),
          ],
        );
      case RecordPhase.denied:
        body = _Message(
          title: l10n.aiVoiceRationaleTitle,
          body: l10n.aiVoiceDenied,
          actions: [
            TextButton(onPressed: _cancel, child: Text(l10n.commonClose)),
            FilledButton(
              onPressed: notifier.allow,
              child: Text(l10n.aiVoiceAllow),
            ),
          ],
        );
      case RecordPhase.permanentlyDenied:
        body = _Message(
          title: l10n.aiVoiceRationaleTitle,
          body: l10n.aiVoiceDeniedForever,
          actions: [
            TextButton(onPressed: _cancel, child: Text(l10n.commonClose)),
            FilledButton(
              onPressed: notifier.openSettings,
              child: Text(l10n.aiVoiceOpenSettings),
            ),
          ],
        );
      case RecordPhase.recording:
        body = Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Row(
              mainAxisAlignment: MainAxisAlignment.center,
              children: [
                // Chấm `accent` đang ghi: chỗ dùng cam duy nhất trên màn AI.
                Container(
                  width: 10,
                  height: 10,
                  decoration: BoxDecoration(
                    color: context.appColors.accent,
                    shape: BoxShape.circle,
                  ),
                ),
                const SizedBox(width: AppSpacing.sm),
                Text(l10n.aiVoiceRecording, style: theme.textTheme.titleSmall),
              ],
            ),
            const SizedBox(height: AppSpacing.lg),
            Text(
              l10n.aiVoiceTimer(_clock(s.elapsed), _clock(maxRecording)),
              style: theme.textTheme.headlineMedium?.copyWith(
                fontFeatures: const [FontFeature.tabularFigures()],
              ),
            ),
            const SizedBox(height: AppSpacing.lg),
            _Bars(level: s.level),
            const SizedBox(height: AppSpacing.xl),
            Row(
              mainAxisAlignment: MainAxisAlignment.spaceBetween,
              children: [
                TextButton(onPressed: _cancel, child: Text(l10n.commonCancel)),
                FilledButton(onPressed: _done, child: Text(l10n.aiVoiceDone)),
              ],
            ),
          ],
        );
      case RecordPhase.transcribing:
        body = Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            const SizedBox(
              width: 28,
              height: 28,
              child: CircularProgressIndicator(strokeWidth: 2),
            ),
            const SizedBox(height: AppSpacing.lg),
            Text(l10n.aiVoiceTranscribing),
          ],
        );
      case RecordPhase.failed:
        final err = s.error;
        body = _Message(
          title: l10n.aiVoiceTooltip,
          body: err is AppException
              ? errorMessage(err)
              : (err is EmptyTranscription
                    ? l10n.aiVoiceEmpty
                    : l10n.aiVoiceFailed),
          actions: [
            TextButton(onPressed: _cancel, child: Text(l10n.commonClose)),
            FilledButton(
              onPressed: () {
                unawaited(_begin());
              },
              child: Text(l10n.commonRetry),
            ),
          ],
        );
    }
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(
          AppSpacing.xl,
          0,
          AppSpacing.xl,
          AppSpacing.xl,
        ),
        child: Column(mainAxisSize: MainAxisSize.min, children: [body]),
      ),
    );
  }

  static String _clock(Duration d) {
    final m = d.inMinutes.toString().padLeft(2, '0');
    final sec = (d.inSeconds % 60).toString().padLeft(2, '0');
    return '$m:$sec';
  }
}

class _Message extends StatelessWidget {
  const new({required this.title, required this.body, required this.actions});

  final String title;
  final String body;
  final List<Widget> actions;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Column(
      mainAxisSize: MainAxisSize.min,
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            Icon(AppIcons.microphone, color: theme.colorScheme.primary),
            const SizedBox(width: AppSpacing.sm),
            Expanded(child: Text(title, style: theme.textTheme.titleMedium)),
          ],
        ),
        const SizedBox(height: AppSpacing.md),
        Text(body, style: theme.textTheme.bodyMedium),
        const SizedBox(height: AppSpacing.xl),
        Row(
          mainAxisAlignment: MainAxisAlignment.end,
          spacing: AppSpacing.sm,
          children: actions,
        ),
      ],
    );
  }
}

/// Sóng âm 5 thanh màu `primary` theo mức âm lượng.
class _Bars extends StatelessWidget {
  const new({required this.level});

  final double level;

  @override
  Widget build(BuildContext context) {
    const shape = [.5, .8, 1.0, .8, .5];
    return ExcludeSemantics(
      child: SizedBox(
        height: 48,
        child: Row(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            for (final k in shape)
              Container(
                width: 8,
                height: 8 + 40 * (level * k).clamp(0.0, 1.0),
                margin: const EdgeInsets.symmetric(horizontal: 3),
                decoration: BoxDecoration(
                  color: Theme.of(context).colorScheme.primary,
                  borderRadius: BorderRadius.circular(4),
                ),
              ),
          ],
        ),
      ),
    );
  }
}
