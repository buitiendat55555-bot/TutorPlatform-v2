import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:tutorplatform/core/format/pretty_math.dart';
import 'package:tutorplatform/core/theme/app_icons.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_room_controller.dart';
import 'package:tutorplatform/features/classroom/domain/whiteboard_state.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/whiteboard_painter.dart';
import 'package:tutorplatform/l10n/l10n.dart';

IconData _toolIcon(StrokeTool t) => switch (t) {
  StrokeTool.pen => AppIcons.pencilSimple,
  StrokeTool.highlighter => AppIcons.highlighter,
  StrokeTool.eraser => AppIcons.eraser,
  StrokeTool.line => AppIcons.lineSegment,
  StrokeTool.rect => AppIcons.rectangle,
  StrokeTool.ellipse => AppIcons.circle,
  StrokeTool.text => AppIcons.textT,
};

String _toolLabel(AppStrings l10n, StrokeTool t) => switch (t) {
  StrokeTool.pen => l10n.classroomToolPen,
  StrokeTool.highlighter => l10n.classroomToolHighlighter,
  StrokeTool.eraser => l10n.classroomToolEraser,
  StrokeTool.line => l10n.classroomToolLine,
  StrokeTool.rect => l10n.classroomToolRect,
  StrokeTool.ellipse => l10n.classroomToolEllipse,
  StrokeTool.text => l10n.classroomToolText,
};

String _colorLabel(AppStrings l10n, String id) => switch (id) {
  'ink' => l10n.classroomColorInk,
  'moss' => l10n.classroomColorMoss,
  'clay' => l10n.classroomColorClay,
  'red' => l10n.classroomColorRed,
  'blue' => l10n.classroomColorBlue,
  _ => l10n.classroomColorYellow,
};

/// Tab "Bảng trắng": khung 16:10 + thanh công cụ + hành động. Toạ độ chuẩn
/// hoá 0..1 theo khung bảng; logic ở [WhiteboardState].
class WhiteboardView extends StatelessWidget {
  const new({required this.room, super.key});

  final ClassroomRoomController room;

  Future<void> _askText(BuildContext context, BoardPoint at) async {
    final value = await showDialog<String>(
      context: context,
      builder: (_) => const BoardTextDialog(),
    );
    if (value != null) room.board.placeText(at, value);
  }

  Future<void> _confirmClear(BuildContext context) async {
    final l10n = context.l10n;
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: Text(l10n.classroomClearConfirmTitle),
        content: Text(l10n.classroomClearConfirmBody),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: Text(l10n.commonCancel),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(ctx, true),
            child: Text(l10n.classroomClear),
          ),
        ],
      ),
    );
    if (ok ?? false) await room.clearBoard();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    return ListenableBuilder(
      listenable: room,
      builder: (context, _) {
        final enabled = room.joined;
        return Padding(
          padding: const EdgeInsets.all(AppSpacing.lg),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              AspectRatio(
                aspectRatio: boardAspect,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    color: boardPaper,
                    borderRadius: BorderRadius.circular(AppRadius.card),
                    border: Border.all(color: theme.colorScheme.outline),
                  ),
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(AppRadius.card),
                    child: _Canvas(
                      room: room,
                      enabled: enabled,
                      onText: (p) => _askText(context, p),
                    ),
                  ),
                ),
              ),
              const SizedBox(height: AppSpacing.md),
              _Toolbar(room: room, enabled: enabled),
              const SizedBox(height: AppSpacing.sm),
              ListenableBuilder(
                listenable: room.board,
                builder: (context, _) => Row(
                  children: [
                    _ActionButton(
                      icon: AppIcons.arrowCounterClockwise,
                      label: l10n.classroomUndo,
                      onPressed: enabled && room.board.canUndo
                          ? room.board.undo
                          : null,
                    ),
                    _ActionButton(
                      icon: AppIcons.trash,
                      label: l10n.classroomClear,
                      onPressed: enabled && room.board.strokeCount > 0
                          ? () => _confirmClear(context)
                          : null,
                    ),
                    _ActionButton(
                      icon: AppIcons.floppyDisk,
                      label: l10n.classroomSave,
                      onPressed: enabled && !room.saving
                          ? room.saveSnapshot
                          : null,
                    ),
                  ],
                ),
              ),
              const SizedBox(height: AppSpacing.sm),
              Text(
                l10n.classroomRotateHint,
                style: theme.textTheme.bodySmall?.copyWith(
                  color: context.appColors.muted,
                ),
              ),
            ],
          ),
        );
      },
    );
  }
}

class _Canvas extends StatelessWidget {
  const new({required this.room, required this.enabled, required this.onText});

  final ClassroomRoomController room;
  final bool enabled;
  final void Function(BoardPoint at) onText;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    return LayoutBuilder(
      builder: (context, c) {
        final size = c.biggest;
        BoardPoint pt(Offset o) =>
            BoardPoint.fromLocal(o.dx, o.dy, size.width, size.height);
        return Semantics(
          label: l10n.classroomBoardLabel,
          image: true,
          child: Listener(
            behavior: HitTestBehavior.opaque,
            onPointerDown: (e) {
              if (!enabled) return;
              if (room.board.tool == StrokeTool.text) {
                onText(pt(e.localPosition));
              } else {
                room.board.pointerDown(pt(e.localPosition));
              }
            },
            onPointerMove: (e) {
              if (enabled) room.board.pointerMove(pt(e.localPosition));
            },
            onPointerUp: (_) => room.board.pointerUp(),
            onPointerCancel: (_) => room.board.cancelDrawing(),
            child: RepaintBoundary(
              child: CustomPaint(
                painter: WhiteboardPainter(board: room.board),
                size: size,
                child: enabled
                    ? null
                    : Center(
                        child: Text(
                          l10n.classroomBoardJoining,
                          style: Theme.of(context).textTheme.bodyMedium
                              ?.copyWith(color: context.appColors.muted),
                        ),
                      ),
              ),
            ),
          ),
        );
      },
    );
  }
}

class _Toolbar extends StatelessWidget {
  const new({required this.room, required this.enabled});

  final ClassroomRoomController room;
  final bool enabled;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final scheme = Theme.of(context).colorScheme;
    final colors = context.appColors;
    return ListenableBuilder(
      listenable: room.board,
      builder: (context, _) {
        final board = room.board;
        return Semantics(
          container: true,
          label: l10n.classroomToolbarLabel,
          child: DecoratedBox(
            decoration: BoxDecoration(
              color: scheme.surface,
              borderRadius: BorderRadius.circular(AppRadius.card),
              border: Border.all(color: scheme.outline),
            ),
            child: Padding(
              padding: const EdgeInsets.all(AppSpacing.xs),
              child: Column(
                children: [
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      for (final tool in StrokeTool.values)
                        _ToolButton(
                          icon: _toolIcon(tool),
                          label: _toolLabel(l10n, tool),
                          selected: board.tool == tool,
                          onPressed: enabled
                              ? () => board.selectTool(tool)
                              : null,
                        ),
                    ],
                  ),
                  Divider(height: 1, color: scheme.outline),
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      for (final c in boardPalette)
                        Semantics(
                          button: true,
                          selected: board.color == c.hex,
                          label: _colorLabel(l10n, c.id),
                          child: InkResponse(
                            onTap: enabled
                                ? () => board.selectColor(c.hex)
                                : null,
                            radius: 24,
                            child: SizedBox(
                              width: 48,
                              height: 48,
                              child: Center(
                                child: Container(
                                  width: 28,
                                  height: 28,
                                  decoration: BoxDecoration(
                                    color: parseHexColor(c.hex),
                                    shape: BoxShape.circle,
                                    border: Border.all(
                                      color: board.color == c.hex
                                          ? scheme.primary
                                          : colors.muted.withValues(alpha: 0.4),
                                      width: board.color == c.hex ? 3 : 1,
                                    ),
                                  ),
                                ),
                              ),
                            ),
                          ),
                        ),
                    ],
                  ),
                ],
              ),
            ),
          ),
        );
      },
    );
  }
}

class _ToolButton extends StatelessWidget {
  const new({
    required this.icon,
    required this.label,
    required this.selected,
    required this.onPressed,
  });

  final IconData icon;
  final String label;
  final bool selected;
  final VoidCallback? onPressed;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;
    return Semantics(
      button: true,
      selected: selected,
      label: label,
      child: Tooltip(
        message: label,
        child: InkWell(
          borderRadius: BorderRadius.circular(AppRadius.control),
          onTap: onPressed,
          child: Container(
            width: 44,
            height: 44,
            decoration: BoxDecoration(
              color: selected ? context.appColors.primarySoft : null,
              borderRadius: BorderRadius.circular(AppRadius.control),
              border: Border.all(
                color: selected ? scheme.primary : Colors.transparent,
              ),
            ),
            child: Icon(
              icon,
              size: 22,
              color: onPressed == null
                  ? context.appColors.muted.withValues(alpha: 0.5)
                  : (selected ? scheme.primary : scheme.onSurface),
            ),
          ),
        ),
      ),
    );
  }
}

class _ActionButton extends StatelessWidget {
  const new({required this.icon, required this.label, required this.onPressed});

  final IconData icon;
  final String label;
  final VoidCallback? onPressed;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final color = onPressed == null
        ? context.appColors.muted.withValues(alpha: 0.5)
        : theme.colorScheme.primary;
    return Expanded(
      child: Semantics(
        button: true,
        enabled: onPressed != null,
        label: label,
        excludeSemantics: true,
        child: InkWell(
          borderRadius: BorderRadius.circular(AppRadius.control),
          onTap: onPressed,
          child: Padding(
            padding: const EdgeInsets.symmetric(vertical: AppSpacing.sm),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Icon(icon, size: 22, color: color),
                const SizedBox(height: AppSpacing.xs),
                Text(
                  label,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: theme.textTheme.labelMedium?.copyWith(color: color),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

/// Hộp thoại nhập chữ lên bảng. Controller thuộc State của hộp thoại và chỉ
/// được huỷ khi hộp thoại rời cây widget — sau cả hiệu ứng đóng. (Đợt 13: bản
/// cũ huỷ controller ngay khi `showDialog` trả về, lúc TextField vẫn còn dựng
/// trong hiệu ứng đóng ⇒ "TextEditingController was used after being disposed",
/// màn đỏ khi gia sư bấm "Thêm".)
class BoardTextDialog extends StatefulWidget {
  const new({super.key});

  @override
  State<BoardTextDialog> createState() => _BoardTextDialogState();
}

/// Ký hiệu toán chèn nhanh vào chữ trên bảng (Đợt 17): Unicode thường nên
/// app, web và khách đều vẽ được, không đổi giao thức bảng trắng.
const boardMathSymbols = [
  '²', '³', '√', 'π', 'Δ', //
  '±', '×', '÷', '≤', '≥', //
  '≠', '≈', '∞', '°', '→', //
  'α', 'β', 'x₁', 'x₂', '½', //
];

/// `x^2` → `x²`, `x1` → `x₁` (như nội dung AI), giữ dấu cách thường để
/// chữ trên bảng giống hệt chữ đã gõ.
String boardMath(String text) => prettyMath(text).replaceAll('\u00A0', ' ');

class _BoardTextDialogState extends State<BoardTextDialog> {
  final _controller = TextEditingController();

  @override
  void initState() {
    super.initState();
    _controller.addListener(() => setState(() {}));
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  /// Chèn tại con trỏ (thay vùng đang chọn), giữ giới hạn độ dài.
  void _insert(String symbol) {
    final v = _controller.value;
    final sel = v.selection;
    final start = sel.isValid ? sel.start : v.text.length;
    final end = sel.isValid ? sel.end : v.text.length;
    final text = v.text.replaceRange(start, end, symbol);
    if (text.length > maxTextLength) return;
    _controller.value = TextEditingValue(
      text: text,
      selection: TextSelection.collapsed(offset: start + symbol.length),
    );
    unawaited(HapticFeedback.selectionClick());
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final shown = boardMath(_controller.text);
    return AlertDialog(
      title: Text(l10n.classroomTextPrompt),
      scrollable: true,
      content: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          TextField(
            controller: _controller,
            autofocus: true,
            maxLength: maxTextLength,
            minLines: 1,
            maxLines: 4,
            textInputAction: TextInputAction.done,
            decoration: InputDecoration(
              helperText: l10n.classroomMathHint,
              helperMaxLines: 2,
            ),
          ),
          if (shown != _controller.text) ...[
            const SizedBox(height: AppSpacing.xs),
            Text(
              l10n.classroomMathPreview(shown),
              style: theme.textTheme.bodyMedium,
            ),
          ],
          const SizedBox(height: AppSpacing.md),
          Text(l10n.classroomMathSymbols, style: theme.textTheme.labelLarge),
          const SizedBox(height: AppSpacing.xs),
          Wrap(
            spacing: AppSpacing.xs,
            runSpacing: AppSpacing.xs,
            children: [
              for (final symbol in boardMathSymbols)
                Semantics(
                  button: true,
                  label: l10n.classroomMathInsert(symbol),
                  excludeSemantics: true,
                  child: SizedBox(
                    width: 48,
                    height: 44,
                    child: OutlinedButton(
                      style: OutlinedButton.styleFrom(
                        padding: EdgeInsets.zero,
                        minimumSize: const Size(48, 44),
                      ),
                      onPressed: () => _insert(symbol),
                      child: Text(symbol, style: theme.textTheme.titleMedium),
                    ),
                  ),
                ),
            ],
          ),
        ],
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(l10n.commonCancel),
        ),
        FilledButton(
          onPressed: () => Navigator.pop(context, boardMath(_controller.text)),
          child: Text(l10n.classroomTextAdd),
        ),
      ],
    );
  }
}
