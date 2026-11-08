import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/error/error_messages.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/bookings/presentation/bookings_controllers.dart';
import 'package:tutorplatform/features/bookings/presentation/widgets/sheet_frame.dart';
import 'package:tutorplatform/l10n/l10n.dart';

const int reviewCommentMax = 2000;

/// Mở hộp thoại đánh giá gia sư; trả `true` khi đã gửi.
Future<bool> showReviewSheet(
  BuildContext context, {
  required String bookingId,
  required String tutorName,
}) async {
  final done = await showModalBottomSheet<bool>(
    context: context,
    isScrollControlled: true,
    builder: (_) => ReviewSheet(bookingId: bookingId, tutorName: tutorName),
  );
  return done ?? false;
}

class ReviewSheet extends ConsumerStatefulWidget {
  const new({required this.bookingId, required this.tutorName, super.key});

  final String bookingId;
  final String tutorName;

  @override
  ConsumerState<ReviewSheet> createState() => _ReviewSheetState();
}

class _ReviewSheetState extends ConsumerState<ReviewSheet> {
  final _comment = TextEditingController();
  int _rating = 0;
  bool _busy = false;
  Object? _error;
  String? _ratingError;
  String? _commentError;

  @override
  void dispose() {
    _comment.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final l10n = context.l10n;
    final text = _comment.text.trim();
    setState(() {
      _ratingError = _rating == 0 ? l10n.reviewRatingRequired : null;
      _commentError = text.length > reviewCommentMax
          ? l10n.reviewCommentTooLong
          : null;
      _error = null;
    });
    if (_ratingError != null || _commentError != null) return;
    setState(() => _busy = true);
    try {
      await ref
          .read(bookingActionsProvider)
          .review(
            widget.bookingId,
            rating: _rating,
            comment: text.isEmpty ? null : text,
          );
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(l10n.reviewSuccess)));
      Navigator.of(context).pop(true);
    } on Object catch (e) {
      if (!mounted) return;
      setState(() {
        _busy = false;
        _error = e;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final colors = context.appColors;
    return SheetFrame(
      title: l10n.reviewTitle,
      description: l10n.reviewDescription(widget.tutorName),
      children: [
        if (_error != null) SheetError(errorMessage(_error!)),
        Text(l10n.reviewRatingLabel, style: theme.textTheme.labelLarge),
        const SizedBox(height: AppSpacing.xs),
        Row(
          children: [
            for (var n = 1; n <= 5; n++)
              Semantics(
                button: true,
                selected: _rating == n,
                label: l10n.reviewStars(n),
                excludeSemantics: true,
                child: InkResponse(
                  key: ValueKey('star-$n'),
                  onTap: _busy ? null : () => setState(() => _rating = n),
                  radius: 28,
                  child: SizedBox(
                    width: 48,
                    height: 48,
                    child: Icon(
                      n <= _rating ? AppIcons.starFill : AppIcons.star,
                      size: 32,
                      color: n <= _rating ? colors.accent : colors.muted,
                    ),
                  ),
                ),
              ),
          ],
        ),
        if (_ratingError != null)
          Text(
            _ratingError!,
            style: theme.textTheme.bodySmall?.copyWith(
              color: theme.colorScheme.error,
            ),
          ),
        const SizedBox(height: AppSpacing.md),
        TextField(
          controller: _comment,
          enabled: !_busy,
          minLines: 3,
          maxLines: 5,
          decoration: InputDecoration(
            labelText: l10n.reviewCommentLabel,
            hintText: l10n.reviewCommentHint,
            errorText: _commentError,
          ),
        ),
        const SizedBox(height: AppSpacing.xl),
        FilledButton(
          onPressed: _busy ? null : _submit,
          child: Text(_busy ? l10n.reviewSubmitting : l10n.reviewSubmit),
        ),
        const SizedBox(height: AppSpacing.sm),
        OutlinedButton(
          onPressed: _busy ? null : () => Navigator.of(context).pop(false),
          child: Text(l10n.commonCancel),
        ),
      ],
    );
  }
}
