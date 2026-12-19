import 'dart:async';

import 'package:flutter/material.dart';
import 'package:tutorplatform/core/theme/app_theme.dart';
import 'package:tutorplatform/core/widgets/skeleton.dart';
import 'package:tutorplatform/features/ai/application/ai_thread_controller.dart';
import 'package:tutorplatform/features/ai/domain/ai_chat_repository.dart';
import 'package:tutorplatform/features/ai/presentation/widgets/answer_block.dart';

/// Danh sách câu hỏi/câu trả lời của một cuộc trò chuyện (đảo chiều: mới nhất
/// ở đáy). Dùng chung cho màn hội thoại và ngăn trợ giảng trong phòng học.
class ThreadEntries extends StatelessWidget {
  const new({
    required this.state,
    required this.controller,
    required this.onRetry,
    required this.onCitation,
    required this.empty,
    super.key,
  });

  final ThreadState state;
  final ScrollController controller;
  final Future<void> Function() onRetry;
  final void Function(AiCitation citation) onCitation;

  /// Hiện khi chưa có tin nào.
  final Widget empty;

  /// Số mục (câu hỏi + trả lời) tối đa để danh sách co theo nội dung.
  static const int shortThreadEntries = 8;

  @override
  Widget build(BuildContext context) {
    final entries = state.entries;
    if (entries.isEmpty) return empty;
    final reversed = entries.reversed.toList();
    // Đợt 12: hội thoại ngắn nằm sát trên (không còn khoảng trống lớn phía
    // trên câu hỏi). Chỉ co theo nội dung khi đã tải hết và ít mục: co theo
    // nội dung phải tính lại kích thước mỗi lần cuộn, hội thoại dài thì đầy
    // màn sẵn nên giữ danh sách thường, mới nhất ở dưới như cũ.
    final short = !state.hasMore && entries.length <= shortThreadEntries;
    return Align(
      alignment: Alignment.topCenter,
      child: ListView.builder(
        controller: controller,
        reverse: true,
        shrinkWrap: short,
        padding: const EdgeInsets.all(AppSpacing.lg),
        itemCount: reversed.length + (state.hasMore ? 1 : 0),
        itemBuilder: (context, i) {
          if (i >= reversed.length) {
            // Đang tải hỏi-đáp cũ hơn: khung xương một câu hỏi + đoạn trả lời.
            return const Padding(
              padding: EdgeInsets.symmetric(vertical: AppSpacing.lg),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Skeleton(width: 200, height: 18),
                  SizedBox(height: AppSpacing.md),
                  Skeleton(height: 14),
                  SizedBox(height: AppSpacing.sm),
                  Skeleton(height: 14),
                  SizedBox(height: AppSpacing.sm),
                  Skeleton(width: 160, height: 14),
                ],
              ),
            );
          }
          final e = reversed[i];
          return Padding(
            padding: EdgeInsets.only(
              top: e.kind == EntryKind.question ? AppSpacing.lg : AppSpacing.md,
            ),
            child: e.kind == EntryKind.question
                ? QuestionLine(text: e.text)
                : AnswerBlock(
                    entry: e,
                    isLast: i == 0,
                    onRetry: () => unawaited(onRetry()),
                    onCitation: onCitation,
                  ),
          );
        },
      ),
    );
  }
}
