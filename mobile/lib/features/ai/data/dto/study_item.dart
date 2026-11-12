// freezed 4 cần tên lớp trong factory; lint `new` không áp dụng được.
// ignore_for_file: unnecessary_type_name_in_constructor

import 'package:freezed_annotation/freezed_annotation.dart';

part 'study_item.freezed.dart';
part 'study_item.g.dart';

@JsonEnum(fieldRename: FieldRename.pascal)
enum StudyItemKind { quiz, flashcards, summary, studyPlan, unknown }

/// Một dòng trong danh sách ôn tập (`StudyItemSummaryDto`).
@freezed
abstract class StudyItemSummary with _$StudyItemSummary {
  const factory StudyItemSummary({
    required String id,
    @JsonKey(unknownEnumValue: StudyItemKind.unknown)
    required StudyItemKind kind,
    required String title,
    String? bookingId,
    @Default(false) bool sharedWithBooking,
    @Default(false) bool isMine,
    @Default(0) int itemCount,
    DateTime? createdAt,
  }) = _StudyItemSummary;

  factory StudyItemSummary.fromJson(Map<String, Object?> json) =>
      _$StudyItemSummaryFromJson(json);
}

/// Câu trắc nghiệm. [correctIndex] và [explanation] là null với quiz được
/// chia sẻ cho tới khi người xem nộp bài.
@freezed
abstract class QuizQuestion with _$QuizQuestion {
  const factory QuizQuestion({
    required String question,
    required List<String> options,
    int? correctIndex,
    String? explanation,
    int? citation,
  }) = _QuizQuestion;

  factory QuizQuestion.fromJson(Map<String, Object?> json) =>
      _$QuizQuestionFromJson(json);
}

@freezed
abstract class Quiz with _$Quiz {
  const factory Quiz({required List<QuizQuestion> questions}) = _Quiz;

  factory Quiz.fromJson(Map<String, Object?> json) => _$QuizFromJson(json);
}

@freezed
abstract class Flashcard with _$Flashcard {
  const factory Flashcard({
    required String front,
    required String back,
    int? citation,
  }) = _Flashcard;

  factory Flashcard.fromJson(Map<String, Object?> json) =>
      _$FlashcardFromJson(json);
}

@freezed
abstract class FlashcardDeck with _$FlashcardDeck {
  const factory FlashcardDeck({required List<Flashcard> cards}) =
      _FlashcardDeck;

  factory FlashcardDeck.fromJson(Map<String, Object?> json) =>
      _$FlashcardDeckFromJson(json);
}

@freezed
abstract class SummaryTerm with _$SummaryTerm {
  const factory SummaryTerm({required String term, required String meaning}) =
      _SummaryTerm;

  factory SummaryTerm.fromJson(Map<String, Object?> json) =>
      _$SummaryTermFromJson(json);
}

@freezed
abstract class StudySummary with _$StudySummary {
  const factory StudySummary({
    @Default(<String>[]) List<String> keyPoints,
    @Default(<SummaryTerm>[]) List<SummaryTerm> terms,
    @Default(<String>[]) List<String> homework,
    @Default(<int>[]) List<int> citations,
  }) = _StudySummary;

  factory StudySummary.fromJson(Map<String, Object?> json) =>
      _$StudySummaryFromJson(json);
}

@freezed
abstract class StudyPlanTask with _$StudyPlanTask {
  const factory StudyPlanTask({
    required String title,
    @Default(0) int minutes,
    @Default('study') String kind,
  }) = _StudyPlanTask;

  factory StudyPlanTask.fromJson(Map<String, Object?> json) =>
      _$StudyPlanTaskFromJson(json);
}

@freezed
abstract class StudyPlanWeek with _$StudyPlanWeek {
  const factory StudyPlanWeek({
    required int week,
    required String focus,
    @Default(<StudyPlanTask>[]) List<StudyPlanTask> tasks,
  }) = _StudyPlanWeek;

  factory StudyPlanWeek.fromJson(Map<String, Object?> json) =>
      _$StudyPlanWeekFromJson(json);
}

@freezed
abstract class StudyPlan with _$StudyPlan {
  const factory StudyPlan({
    @Default(<StudyPlanWeek>[]) List<StudyPlanWeek> weeks,
    @Default(<String>[]) List<String> tips,
  }) = _StudyPlan;

  factory StudyPlan.fromJson(Map<String, Object?> json) =>
      _$StudyPlanFromJson(json);
}

@freezed
abstract class QuizAnswerResult with _$QuizAnswerResult {
  const factory QuizAnswerResult({
    required int chosen,
    required int correctIndex,
    required bool correct,
    @Default('') String explanation,
  }) = _QuizAnswerResult;

  factory QuizAnswerResult.fromJson(Map<String, Object?> json) =>
      _$QuizAnswerResultFromJson(json);
}

/// Một lần làm quiz đã chấm ở server (`QuizAttemptDto`).
@freezed
abstract class QuizAttempt with _$QuizAttempt {
  const factory QuizAttempt({
    required int score,
    required int total,
    @Default(<int>[]) List<int> answers,
    @Default(<QuizAnswerResult>[]) List<QuizAnswerResult> results,
    String? id,
    DateTime? createdAt,
  }) = _QuizAttempt;

  factory QuizAttempt.fromJson(Map<String, Object?> json) =>
      _$QuizAttemptFromJson(json);
}

/// Chi tiết nội dung học tập: đúng một trong bốn trường nội dung có giá trị.
@freezed
abstract class StudyItem with _$StudyItem {
  const factory StudyItem({
    required String id,
    @JsonKey(unknownEnumValue: StudyItemKind.unknown)
    required StudyItemKind kind,
    required String title,
    String? bookingId,
    @Default(false) bool sharedWithBooking,
    @Default(false) bool isMine,
    @Default(<String>[]) List<String> sourceDocumentIds,
    Quiz? quiz,
    FlashcardDeck? flashcards,
    StudySummary? summary,
    StudyPlan? studyPlan,
    QuizAttempt? lastAttempt,
    DateTime? createdAt,
  }) = _StudyItem;

  factory StudyItem.fromJson(Map<String, Object?> json) =>
      _$StudyItemFromJson(json);
}
