import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:tutorplatform/app/route_guard.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/quiz_battle/data/dto/quiz_battle_dtos.dart';
import 'package:tutorplatform/features/quiz_battle/data/quiz_battle_api.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/history_tab.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/leaderboard_tab.dart';
import 'package:tutorplatform/features/quiz_battle/presentation/lobby_controllers.dart';
import 'package:tutorplatform/features/tutors/presentation/widgets/filter_chips.dart';
import 'package:tutorplatform/l10n/l10n.dart';

/// Ký tự hợp lệ của mã phòng (không có I, O, 0, 1).
final RegExp _codeChars = RegExp('[A-HJ-NP-Za-hj-np-z2-9]');

/// `/dau-tri`: sảnh Quiz Battle với ba tab Chơi / Lịch sử / Xếp hạng.
class QuizBattleLobbyScreen extends StatelessWidget {
  const new({super.key});

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return DefaultTabController(
      length: 3,
      child: Scaffold(
        appBar: AppBar(
          title: Text(l10n.battleTitle),
          leading: IconButton(
            tooltip: l10n.commonBack,
            icon: const Icon(AppIcons.arrowLeft),
            onPressed: () => context.canPop() ? context.pop() : context.go('/'),
          ),
          bottom: TabBar(
            tabAlignment: TabAlignment.fill,
            tabs: [
              Tab(text: l10n.battleTabPlay),
              Tab(text: l10n.battleTabHistory),
              Tab(text: l10n.battleTabLeaderboard),
            ],
          ),
        ),
        body: const SafeArea(
          child: TabBarView(
            children: [_PlayTab(), BattleHistoryTab(), BattleLeaderboardTab()],
          ),
        ),
      ),
    );
  }
}

class _PlayTab extends ConsumerStatefulWidget {
  const new();

  @override
  ConsumerState<_PlayTab> createState() => _PlayTabState();
}

class _PlayTabState extends ConsumerState<_PlayTab> {
  final _code = TextEditingController();
  bool _busy = false;
  String? _error;
  String? _codeError;

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  Future<void> _run(Future<MatchTicket> Function() call) async {
    if (_busy) return;
    setState(() {
      _busy = true;
      _error = null;
      _codeError = null;
    });
    try {
      final ticket = await call();
      if (!mounted) return;
      ref.invalidate(myMatchesProvider);
      unawaited(context.push(AppRoutes.quizBattleMatch(ticket.matchId)));
    } on Object catch (e) {
      if (mounted) setState(() => _error = errorMessage(e));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  void _join() {
    final l10n = context.l10n;
    final code = _code.text.trim().toUpperCase();
    if (code.length != 6) {
      setState(() => _codeError = l10n.battleCodeInvalid);
      return;
    }
    unawaited(_run(() => ref.read(quizBattleRepositoryProvider).join(code)));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    final subjects = ref.watch(quizBattleSubjectsProvider);
    final selected = ref.watch(selectedBattleSubjectProvider);
    final repo = ref.read(quizBattleRepositoryProvider);

    return ListView(
      padding: const EdgeInsets.all(AppSpacing.xl),
      children: [
        Text(l10n.battleIntro, style: theme.textTheme.bodyLarge),
        const SizedBox(height: AppSpacing.xl),
        Text(l10n.battleSubjectLabel, style: theme.textTheme.titleSmall),
        const SizedBox(height: AppSpacing.xs),
        subjects.when(
          loading: () => const Padding(
            padding: EdgeInsets.symmetric(vertical: AppSpacing.sm),
            child: Row(
              children: [
                Skeleton(width: 80, height: 40),
                SizedBox(width: AppSpacing.sm),
                Skeleton(width: 96, height: 40),
                SizedBox(width: AppSpacing.sm),
                Skeleton(width: 72, height: 40),
              ],
            ),
          ),
          error: (e, _) => Text(
            l10n.battleSubjectsError,
            style: theme.textTheme.bodyMedium?.copyWith(color: colors.muted),
          ),
          data: (list) => Wrap(
            spacing: AppSpacing.sm,
            children: [
              SelectChip(
                label: l10n.battleAnySubject,
                selected: selected == null,
                onTap: () =>
                    ref.read(selectedBattleSubjectProvider.notifier).set(null),
              ),
              for (final s in list)
                SelectChip(
                  label: s.name,
                  selected: selected == s.key,
                  onTap: () => ref
                      .read(selectedBattleSubjectProvider.notifier)
                      .set(s.key),
                ),
            ],
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        FilledButton.icon(
          style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(56)),
          onPressed: _busy
              ? null
              : () => _run(() => repo.quick(subjectKey: selected)),
          icon: const Icon(AppIcons.lightning, size: 20),
          label: Text(l10n.battleQuick),
        ),
        const SizedBox(height: AppSpacing.md),
        OutlinedButton.icon(
          style: OutlinedButton.styleFrom(
            minimumSize: const Size.fromHeight(56),
          ),
          onPressed: _busy
              ? null
              : () => _run(() => repo.create(subjectKey: selected)),
          icon: const Icon(AppIcons.plus, size: 20),
          label: Text(l10n.battleCreate),
        ),
        if (_error != null) ...[
          const SizedBox(height: AppSpacing.md),
          Semantics(
            liveRegion: true,
            child: Text(
              _error!,
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.error,
              ),
            ),
          ),
        ],
        const SizedBox(height: AppSpacing.xxl),
        Text(l10n.battleJoinTitle, style: theme.textTheme.titleSmall),
        const SizedBox(height: AppSpacing.sm),
        Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Expanded(
              child: TextField(
                controller: _code,
                textCapitalization: TextCapitalization.characters,
                textInputAction: TextInputAction.go,
                autocorrect: false,
                maxLength: 6,
                onSubmitted: (_) => _join(),
                inputFormatters: [
                  FilteringTextInputFormatter.allow(_codeChars),
                  TextInputFormatter.withFunction(
                    (old, value) =>
                        value.copyWith(text: value.text.toUpperCase()),
                  ),
                ],
                style: theme.textTheme.titleMedium?.copyWith(letterSpacing: 4),
                decoration: InputDecoration(
                  labelText: l10n.battleCodeLabel,
                  hintText: l10n.battleCodeHint,
                  errorText: _codeError,
                  counterText: '',
                ),
              ),
            ),
            const SizedBox(width: AppSpacing.md),
            Padding(
              padding: const EdgeInsets.only(top: 4),
              child: FilledButton(
                style: FilledButton.styleFrom(minimumSize: const Size(96, 56)),
                onPressed: _busy ? null : _join,
                child: Text(l10n.battleJoin),
              ),
            ),
          ],
        ),
      ],
    );
  }
}
