// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'study_item.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_StudyItemSummary _$StudyItemSummaryFromJson(Map<String, dynamic> json) =>
    _StudyItemSummary(
      id: json['id'] as String,
      kind: $enumDecode(
        _$StudyItemKindEnumMap,
        json['kind'],
        unknownValue: StudyItemKind.unknown,
      ),
      title: json['title'] as String,
      bookingId: json['bookingId'] as String?,
      sharedWithBooking: json['sharedWithBooking'] as bool? ?? false,
      isMine: json['isMine'] as bool? ?? false,
      itemCount: (json['itemCount'] as num?)?.toInt() ?? 0,
      createdAt: json['createdAt'] == null
          ? null
          : DateTime.parse(json['createdAt'] as String),
    );

Map<String, dynamic> _$StudyItemSummaryToJson(_StudyItemSummary instance) =>
    <String, dynamic>{
      'id': instance.id,
      'kind': _$StudyItemKindEnumMap[instance.kind]!,
      'title': instance.title,
      'bookingId': instance.bookingId,
      'sharedWithBooking': instance.sharedWithBooking,
      'isMine': instance.isMine,
      'itemCount': instance.itemCount,
      'createdAt': instance.createdAt?.toIso8601String(),
    };

const _$StudyItemKindEnumMap = {
  StudyItemKind.quiz: 'Quiz',
  StudyItemKind.flashcards: 'Flashcards',
  StudyItemKind.summary: 'Summary',
  StudyItemKind.studyPlan: 'StudyPlan',
  StudyItemKind.unknown: 'Unknown',
};

_QuizQuestion _$QuizQuestionFromJson(Map<String, dynamic> json) =>
    _QuizQuestion(
      question: json['question'] as String,
      options: (json['options'] as List<dynamic>)
          .map((e) => e as String)
          .toList(),
      correctIndex: (json['correctIndex'] as num?)?.toInt(),
      explanation: json['explanation'] as String?,
      citation: (json['citation'] as num?)?.toInt(),
    );

Map<String, dynamic> _$QuizQuestionToJson(_QuizQuestion instance) =>
    <String, dynamic>{
      'question': instance.question,
      'options': instance.options,
      'correctIndex': instance.correctIndex,
      'explanation': instance.explanation,
      'citation': instance.citation,
    };

_Quiz _$QuizFromJson(Map<String, dynamic> json) => _Quiz(
  questions: (json['questions'] as List<dynamic>)
      .map((e) => QuizQuestion.fromJson(e as Map<String, dynamic>))
      .toList(),
);

Map<String, dynamic> _$QuizToJson(_Quiz instance) => <String, dynamic>{
  'questions': instance.questions,
};

_Flashcard _$FlashcardFromJson(Map<String, dynamic> json) => _Flashcard(
  front: json['front'] as String,
  back: json['back'] as String,
  citation: (json['citation'] as num?)?.toInt(),
);

Map<String, dynamic> _$FlashcardToJson(_Flashcard instance) =>
    <String, dynamic>{
      'front': instance.front,
      'back': instance.back,
      'citation': instance.citation,
    };

_FlashcardDeck _$FlashcardDeckFromJson(Map<String, dynamic> json) =>
    _FlashcardDeck(
      cards: (json['cards'] as List<dynamic>)
          .map((e) => Flashcard.fromJson(e as Map<String, dynamic>))
          .toList(),
    );

Map<String, dynamic> _$FlashcardDeckToJson(_FlashcardDeck instance) =>
    <String, dynamic>{'cards': instance.cards};

_SummaryTerm _$SummaryTermFromJson(Map<String, dynamic> json) => _SummaryTerm(
  term: json['term'] as String,
  meaning: json['meaning'] as String,
);

Map<String, dynamic> _$SummaryTermToJson(_SummaryTerm instance) =>
    <String, dynamic>{'term': instance.term, 'meaning': instance.meaning};

_StudySummary _$StudySummaryFromJson(
  Map<String, dynamic> json,
) => _StudySummary(
  keyPoints:
      (json['keyPoints'] as List<dynamic>?)?.map((e) => e as String).toList() ??
      const <String>[],
  terms:
      (json['terms'] as List<dynamic>?)
          ?.map((e) => SummaryTerm.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <SummaryTerm>[],
  homework:
      (json['homework'] as List<dynamic>?)?.map((e) => e as String).toList() ??
      const <String>[],
  citations:
      (json['citations'] as List<dynamic>?)
          ?.map((e) => (e as num).toInt())
          .toList() ??
      const <int>[],
);

Map<String, dynamic> _$StudySummaryToJson(_StudySummary instance) =>
    <String, dynamic>{
      'keyPoints': instance.keyPoints,
      'terms': instance.terms,
      'homework': instance.homework,
      'citations': instance.citations,
    };

_StudyPlanTask _$StudyPlanTaskFromJson(Map<String, dynamic> json) =>
    _StudyPlanTask(
      title: json['title'] as String,
      minutes: (json['minutes'] as num?)?.toInt() ?? 0,
      kind: json['kind'] as String? ?? 'study',
    );

Map<String, dynamic> _$StudyPlanTaskToJson(_StudyPlanTask instance) =>
    <String, dynamic>{
      'title': instance.title,
      'minutes': instance.minutes,
      'kind': instance.kind,
    };

_StudyPlanWeek _$StudyPlanWeekFromJson(Map<String, dynamic> json) =>
    _StudyPlanWeek(
      week: (json['week'] as num).toInt(),
      focus: json['focus'] as String,
      tasks:
          (json['tasks'] as List<dynamic>?)
              ?.map((e) => StudyPlanTask.fromJson(e as Map<String, dynamic>))
              .toList() ??
          const <StudyPlanTask>[],
    );

Map<String, dynamic> _$StudyPlanWeekToJson(_StudyPlanWeek instance) =>
    <String, dynamic>{
      'week': instance.week,
      'focus': instance.focus,
      'tasks': instance.tasks,
    };

_StudyPlan _$StudyPlanFromJson(Map<String, dynamic> json) => _StudyPlan(
  weeks:
      (json['weeks'] as List<dynamic>?)
          ?.map((e) => StudyPlanWeek.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <StudyPlanWeek>[],
  tips:
      (json['tips'] as List<dynamic>?)?.map((e) => e as String).toList() ??
      const <String>[],
);

Map<String, dynamic> _$StudyPlanToJson(_StudyPlan instance) =>
    <String, dynamic>{'weeks': instance.weeks, 'tips': instance.tips};

_QuizAnswerResult _$QuizAnswerResultFromJson(Map<String, dynamic> json) =>
    _QuizAnswerResult(
      chosen: (json['chosen'] as num).toInt(),
      correctIndex: (json['correctIndex'] as num).toInt(),
      correct: json['correct'] as bool,
      explanation: json['explanation'] as String? ?? '',
    );

Map<String, dynamic> _$QuizAnswerResultToJson(_QuizAnswerResult instance) =>
    <String, dynamic>{
      'chosen': instance.chosen,
      'correctIndex': instance.correctIndex,
      'correct': instance.correct,
      'explanation': instance.explanation,
    };

_QuizAttempt _$QuizAttemptFromJson(Map<String, dynamic> json) => _QuizAttempt(
  score: (json['score'] as num).toInt(),
  total: (json['total'] as num).toInt(),
  answers:
      (json['answers'] as List<dynamic>?)
          ?.map((e) => (e as num).toInt())
          .toList() ??
      const <int>[],
  results:
      (json['results'] as List<dynamic>?)
          ?.map((e) => QuizAnswerResult.fromJson(e as Map<String, dynamic>))
          .toList() ??
      const <QuizAnswerResult>[],
  id: json['id'] as String?,
  createdAt: json['createdAt'] == null
      ? null
      : DateTime.parse(json['createdAt'] as String),
);

Map<String, dynamic> _$QuizAttemptToJson(_QuizAttempt instance) =>
    <String, dynamic>{
      'score': instance.score,
      'total': instance.total,
      'answers': instance.answers,
      'results': instance.results,
      'id': instance.id,
      'createdAt': instance.createdAt?.toIso8601String(),
    };

_StudyItem _$StudyItemFromJson(Map<String, dynamic> json) => _StudyItem(
  id: json['id'] as String,
  kind: $enumDecode(
    _$StudyItemKindEnumMap,
    json['kind'],
    unknownValue: StudyItemKind.unknown,
  ),
  title: json['title'] as String,
  bookingId: json['bookingId'] as String?,
  sharedWithBooking: json['sharedWithBooking'] as bool? ?? false,
  isMine: json['isMine'] as bool? ?? false,
  sourceDocumentIds:
      (json['sourceDocumentIds'] as List<dynamic>?)
          ?.map((e) => e as String)
          .toList() ??
      const <String>[],
  quiz: json['quiz'] == null
      ? null
      : Quiz.fromJson(json['quiz'] as Map<String, dynamic>),
  flashcards: json['flashcards'] == null
      ? null
      : FlashcardDeck.fromJson(json['flashcards'] as Map<String, dynamic>),
  summary: json['summary'] == null
      ? null
      : StudySummary.fromJson(json['summary'] as Map<String, dynamic>),
  studyPlan: json['studyPlan'] == null
      ? null
      : StudyPlan.fromJson(json['studyPlan'] as Map<String, dynamic>),
  lastAttempt: json['lastAttempt'] == null
      ? null
      : QuizAttempt.fromJson(json['lastAttempt'] as Map<String, dynamic>),
  createdAt: json['createdAt'] == null
      ? null
      : DateTime.parse(json['createdAt'] as String),
);

Map<String, dynamic> _$StudyItemToJson(_StudyItem instance) =>
    <String, dynamic>{
      'id': instance.id,
      'kind': _$StudyItemKindEnumMap[instance.kind]!,
      'title': instance.title,
      'bookingId': instance.bookingId,
      'sharedWithBooking': instance.sharedWithBooking,
      'isMine': instance.isMine,
      'sourceDocumentIds': instance.sourceDocumentIds,
      'quiz': instance.quiz,
      'flashcards': instance.flashcards,
      'summary': instance.summary,
      'studyPlan': instance.studyPlan,
      'lastAttempt': instance.lastAttempt,
      'createdAt': instance.createdAt?.toIso8601String(),
    };
