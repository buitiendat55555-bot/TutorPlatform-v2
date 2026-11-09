// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'study_item.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$StudyItemSummary {

 String get id;@JsonKey(unknownEnumValue: StudyItemKind.unknown) StudyItemKind get kind; String get title; String? get bookingId; bool get sharedWithBooking; bool get isMine; int get itemCount; DateTime? get createdAt;
/// Create a copy of StudyItemSummary
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$StudyItemSummaryCopyWith<StudyItemSummary> get copyWith => _$StudyItemSummaryCopyWithImpl<StudyItemSummary>(this as StudyItemSummary, _$identity);

  /// Serializes this StudyItemSummary to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as StudyItemSummary;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is StudyItemSummary&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.kind, _this.kind) || other.kind == _this.kind)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.sharedWithBooking, _this.sharedWithBooking) || other.sharedWithBooking == _this.sharedWithBooking)&&(identical(other.isMine, _this.isMine) || other.isMine == _this.isMine)&&(identical(other.itemCount, _this.itemCount) || other.itemCount == _this.itemCount)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as StudyItemSummary;
  return Object.hash(runtimeType,_this.id,_this.kind,_this.title,_this.bookingId,_this.sharedWithBooking,_this.isMine,_this.itemCount,_this.createdAt);
}

@override
String toString() {
  final _this = this as StudyItemSummary;
  return 'StudyItemSummary(id: ${_this.id}, kind: ${_this.kind}, title: ${_this.title}, bookingId: ${_this.bookingId}, sharedWithBooking: ${_this.sharedWithBooking}, isMine: ${_this.isMine}, itemCount: ${_this.itemCount}, createdAt: ${_this.createdAt})';
}


}

/// @nodoc
abstract mixin class $StudyItemSummaryCopyWith<$Res>  {
  factory $StudyItemSummaryCopyWith(StudyItemSummary value, $Res Function(StudyItemSummary) _then) = _$StudyItemSummaryCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: StudyItemKind.unknown) StudyItemKind kind, String title, String? bookingId, bool sharedWithBooking, bool isMine, int itemCount, DateTime? createdAt
});




}
/// @nodoc
class _$StudyItemSummaryCopyWithImpl<$Res>
    implements $StudyItemSummaryCopyWith<$Res> {
  _$StudyItemSummaryCopyWithImpl(this._self, this._then);

  final StudyItemSummary _self;
  final $Res Function(StudyItemSummary) _then;

/// Create a copy of StudyItemSummary
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? kind = null,Object? title = null,Object? bookingId = freezed,Object? sharedWithBooking = null,Object? isMine = null,Object? itemCount = null,Object? createdAt = freezed,}) {
  return _then(StudyItemSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as StudyItemKind,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,sharedWithBooking: null == sharedWithBooking ? _self.sharedWithBooking : sharedWithBooking // ignore: cast_nullable_to_non_nullable
as bool,isMine: null == isMine ? _self.isMine : isMine // ignore: cast_nullable_to_non_nullable
as bool,itemCount: null == itemCount ? _self.itemCount : itemCount // ignore: cast_nullable_to_non_nullable
as int,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [StudyItemSummary].
extension StudyItemSummaryPatterns on StudyItemSummary {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _StudyItemSummary value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _StudyItemSummary() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _StudyItemSummary value)  $default,){
final _that = this;
switch (_that) {
case _StudyItemSummary():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _StudyItemSummary value)?  $default,){
final _that = this;
switch (_that) {
case _StudyItemSummary() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: StudyItemKind.unknown)  StudyItemKind kind,  String title,  String? bookingId,  bool sharedWithBooking,  bool isMine,  int itemCount,  DateTime? createdAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _StudyItemSummary() when $default != null:
return $default(_that.id,_that.kind,_that.title,_that.bookingId,_that.sharedWithBooking,_that.isMine,_that.itemCount,_that.createdAt);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: StudyItemKind.unknown)  StudyItemKind kind,  String title,  String? bookingId,  bool sharedWithBooking,  bool isMine,  int itemCount,  DateTime? createdAt)  $default,) {final _that = this;
switch (_that) {
case _StudyItemSummary():
return $default(_that.id,_that.kind,_that.title,_that.bookingId,_that.sharedWithBooking,_that.isMine,_that.itemCount,_that.createdAt);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: StudyItemKind.unknown)  StudyItemKind kind,  String title,  String? bookingId,  bool sharedWithBooking,  bool isMine,  int itemCount,  DateTime? createdAt)?  $default,) {final _that = this;
switch (_that) {
case _StudyItemSummary() when $default != null:
return $default(_that.id,_that.kind,_that.title,_that.bookingId,_that.sharedWithBooking,_that.isMine,_that.itemCount,_that.createdAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _StudyItemSummary implements StudyItemSummary {
  const _StudyItemSummary({required this.id, @JsonKey(unknownEnumValue: StudyItemKind.unknown) required this.kind, required this.title, this.bookingId, this.sharedWithBooking = false, this.isMine = false, this.itemCount = 0, this.createdAt});
  factory _StudyItemSummary.fromJson(Map<String, dynamic> json) => _$StudyItemSummaryFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: StudyItemKind.unknown) final  StudyItemKind kind;
@override final  String title;
@override final  String? bookingId;
@override@JsonKey() final  bool sharedWithBooking;
@override@JsonKey() final  bool isMine;
@override@JsonKey() final  int itemCount;
@override final  DateTime? createdAt;

/// Create a copy of StudyItemSummary
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$StudyItemSummaryCopyWith<_StudyItemSummary> get copyWith => __$StudyItemSummaryCopyWithImpl<_StudyItemSummary>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$StudyItemSummaryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _StudyItemSummary&&(identical(other.id, id) || other.id == id)&&(identical(other.kind, kind) || other.kind == kind)&&(identical(other.title, title) || other.title == title)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.sharedWithBooking, sharedWithBooking) || other.sharedWithBooking == sharedWithBooking)&&(identical(other.isMine, isMine) || other.isMine == isMine)&&(identical(other.itemCount, itemCount) || other.itemCount == itemCount)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,kind,title,bookingId,sharedWithBooking,isMine,itemCount,createdAt);
}

@override
String toString() {
    return 'StudyItemSummary(id: $id, kind: $kind, title: $title, bookingId: $bookingId, sharedWithBooking: $sharedWithBooking, isMine: $isMine, itemCount: $itemCount, createdAt: $createdAt)';
}


}

/// @nodoc
abstract mixin class _$StudyItemSummaryCopyWith<$Res> implements $StudyItemSummaryCopyWith<$Res> {
  factory _$StudyItemSummaryCopyWith(_StudyItemSummary value, $Res Function(_StudyItemSummary) _then) = __$StudyItemSummaryCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: StudyItemKind.unknown) StudyItemKind kind, String title, String? bookingId, bool sharedWithBooking, bool isMine, int itemCount, DateTime? createdAt
});




}
/// @nodoc
class __$StudyItemSummaryCopyWithImpl<$Res>
    implements _$StudyItemSummaryCopyWith<$Res> {
  __$StudyItemSummaryCopyWithImpl(this._self, this._then);

  final _StudyItemSummary _self;
  final $Res Function(_StudyItemSummary) _then;

/// Create a copy of StudyItemSummary
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? kind = null,Object? title = null,Object? bookingId = freezed,Object? sharedWithBooking = null,Object? isMine = null,Object? itemCount = null,Object? createdAt = freezed,}) {
  return _then(_StudyItemSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as StudyItemKind,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,sharedWithBooking: null == sharedWithBooking ? _self.sharedWithBooking : sharedWithBooking // ignore: cast_nullable_to_non_nullable
as bool,isMine: null == isMine ? _self.isMine : isMine // ignore: cast_nullable_to_non_nullable
as bool,itemCount: null == itemCount ? _self.itemCount : itemCount // ignore: cast_nullable_to_non_nullable
as int,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$QuizQuestion {

 String get question; List<String> get options; int? get correctIndex; String? get explanation; int? get citation;
/// Create a copy of QuizQuestion
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$QuizQuestionCopyWith<QuizQuestion> get copyWith => _$QuizQuestionCopyWithImpl<QuizQuestion>(this as QuizQuestion, _$identity);

  /// Serializes this QuizQuestion to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as QuizQuestion;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is QuizQuestion&&(identical(other.question, _this.question) || other.question == _this.question)&&const DeepCollectionEquality().equals(other.options, _this.options)&&(identical(other.correctIndex, _this.correctIndex) || other.correctIndex == _this.correctIndex)&&(identical(other.explanation, _this.explanation) || other.explanation == _this.explanation)&&(identical(other.citation, _this.citation) || other.citation == _this.citation));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as QuizQuestion;
  return Object.hash(runtimeType,_this.question,const DeepCollectionEquality().hash(_this.options),_this.correctIndex,_this.explanation,_this.citation);
}

@override
String toString() {
  final _this = this as QuizQuestion;
  return 'QuizQuestion(question: ${_this.question}, options: ${_this.options}, correctIndex: ${_this.correctIndex}, explanation: ${_this.explanation}, citation: ${_this.citation})';
}


}

/// @nodoc
abstract mixin class $QuizQuestionCopyWith<$Res>  {
  factory $QuizQuestionCopyWith(QuizQuestion value, $Res Function(QuizQuestion) _then) = _$QuizQuestionCopyWithImpl;
@useResult
$Res call({
 String question, List<String> options, int? correctIndex, String? explanation, int? citation
});




}
/// @nodoc
class _$QuizQuestionCopyWithImpl<$Res>
    implements $QuizQuestionCopyWith<$Res> {
  _$QuizQuestionCopyWithImpl(this._self, this._then);

  final QuizQuestion _self;
  final $Res Function(QuizQuestion) _then;

/// Create a copy of QuizQuestion
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? question = null,Object? options = null,Object? correctIndex = freezed,Object? explanation = freezed,Object? citation = freezed,}) {
  return _then(QuizQuestion(
question: null == question ? _self.question : question // ignore: cast_nullable_to_non_nullable
as String,options: null == options ? _self.options : options // ignore: cast_nullable_to_non_nullable
as List<String>,correctIndex: freezed == correctIndex ? _self.correctIndex : correctIndex // ignore: cast_nullable_to_non_nullable
as int?,explanation: freezed == explanation ? _self.explanation : explanation // ignore: cast_nullable_to_non_nullable
as String?,citation: freezed == citation ? _self.citation : citation // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}

}


/// Adds pattern-matching-related methods to [QuizQuestion].
extension QuizQuestionPatterns on QuizQuestion {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _QuizQuestion value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _QuizQuestion() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _QuizQuestion value)  $default,){
final _that = this;
switch (_that) {
case _QuizQuestion():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _QuizQuestion value)?  $default,){
final _that = this;
switch (_that) {
case _QuizQuestion() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String question,  List<String> options,  int? correctIndex,  String? explanation,  int? citation)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _QuizQuestion() when $default != null:
return $default(_that.question,_that.options,_that.correctIndex,_that.explanation,_that.citation);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String question,  List<String> options,  int? correctIndex,  String? explanation,  int? citation)  $default,) {final _that = this;
switch (_that) {
case _QuizQuestion():
return $default(_that.question,_that.options,_that.correctIndex,_that.explanation,_that.citation);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String question,  List<String> options,  int? correctIndex,  String? explanation,  int? citation)?  $default,) {final _that = this;
switch (_that) {
case _QuizQuestion() when $default != null:
return $default(_that.question,_that.options,_that.correctIndex,_that.explanation,_that.citation);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _QuizQuestion implements QuizQuestion {
  const _QuizQuestion({required this.question, required  List<String> options, this.correctIndex, this.explanation, this.citation}): _options = options;
  factory _QuizQuestion.fromJson(Map<String, dynamic> json) => _$QuizQuestionFromJson(json);

@override final  String question;
 final  List<String> _options;
@override List<String> get options {
  if (_options is EqualUnmodifiableListView) return _options;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_options);
}

@override final  int? correctIndex;
@override final  String? explanation;
@override final  int? citation;

/// Create a copy of QuizQuestion
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$QuizQuestionCopyWith<_QuizQuestion> get copyWith => __$QuizQuestionCopyWithImpl<_QuizQuestion>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$QuizQuestionToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _QuizQuestion&&(identical(other.question, question) || other.question == question)&&const DeepCollectionEquality().equals(other.options, _options)&&(identical(other.correctIndex, correctIndex) || other.correctIndex == correctIndex)&&(identical(other.explanation, explanation) || other.explanation == explanation)&&(identical(other.citation, citation) || other.citation == citation));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,question,const DeepCollectionEquality().hash(_options),correctIndex,explanation,citation);
}

@override
String toString() {
    return 'QuizQuestion(question: $question, options: $options, correctIndex: $correctIndex, explanation: $explanation, citation: $citation)';
}


}

/// @nodoc
abstract mixin class _$QuizQuestionCopyWith<$Res> implements $QuizQuestionCopyWith<$Res> {
  factory _$QuizQuestionCopyWith(_QuizQuestion value, $Res Function(_QuizQuestion) _then) = __$QuizQuestionCopyWithImpl;
@override @useResult
$Res call({
 String question, List<String> options, int? correctIndex, String? explanation, int? citation
});




}
/// @nodoc
class __$QuizQuestionCopyWithImpl<$Res>
    implements _$QuizQuestionCopyWith<$Res> {
  __$QuizQuestionCopyWithImpl(this._self, this._then);

  final _QuizQuestion _self;
  final $Res Function(_QuizQuestion) _then;

/// Create a copy of QuizQuestion
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? question = null,Object? options = null,Object? correctIndex = freezed,Object? explanation = freezed,Object? citation = freezed,}) {
  return _then(_QuizQuestion(
question: null == question ? _self.question : question // ignore: cast_nullable_to_non_nullable
as String,options: null == options ? _self._options : options // ignore: cast_nullable_to_non_nullable
as List<String>,correctIndex: freezed == correctIndex ? _self.correctIndex : correctIndex // ignore: cast_nullable_to_non_nullable
as int?,explanation: freezed == explanation ? _self.explanation : explanation // ignore: cast_nullable_to_non_nullable
as String?,citation: freezed == citation ? _self.citation : citation // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}


}


/// @nodoc
mixin _$Quiz {

 List<QuizQuestion> get questions;
/// Create a copy of Quiz
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$QuizCopyWith<Quiz> get copyWith => _$QuizCopyWithImpl<Quiz>(this as Quiz, _$identity);

  /// Serializes this Quiz to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as Quiz;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is Quiz&&const DeepCollectionEquality().equals(other.questions, _this.questions));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as Quiz;
  return Object.hash(runtimeType,const DeepCollectionEquality().hash(_this.questions));
}

@override
String toString() {
  final _this = this as Quiz;
  return 'Quiz(questions: ${_this.questions})';
}


}

/// @nodoc
abstract mixin class $QuizCopyWith<$Res>  {
  factory $QuizCopyWith(Quiz value, $Res Function(Quiz) _then) = _$QuizCopyWithImpl;
@useResult
$Res call({
 List<QuizQuestion> questions
});




}
/// @nodoc
class _$QuizCopyWithImpl<$Res>
    implements $QuizCopyWith<$Res> {
  _$QuizCopyWithImpl(this._self, this._then);

  final Quiz _self;
  final $Res Function(Quiz) _then;

/// Create a copy of Quiz
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? questions = null,}) {
  return _then(Quiz(
questions: null == questions ? _self.questions : questions // ignore: cast_nullable_to_non_nullable
as List<QuizQuestion>,
  ));
}

}


/// Adds pattern-matching-related methods to [Quiz].
extension QuizPatterns on Quiz {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _Quiz value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _Quiz() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _Quiz value)  $default,){
final _that = this;
switch (_that) {
case _Quiz():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _Quiz value)?  $default,){
final _that = this;
switch (_that) {
case _Quiz() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( List<QuizQuestion> questions)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _Quiz() when $default != null:
return $default(_that.questions);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( List<QuizQuestion> questions)  $default,) {final _that = this;
switch (_that) {
case _Quiz():
return $default(_that.questions);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( List<QuizQuestion> questions)?  $default,) {final _that = this;
switch (_that) {
case _Quiz() when $default != null:
return $default(_that.questions);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _Quiz implements Quiz {
  const _Quiz({required  List<QuizQuestion> questions}): _questions = questions;
  factory _Quiz.fromJson(Map<String, dynamic> json) => _$QuizFromJson(json);

 final  List<QuizQuestion> _questions;
@override List<QuizQuestion> get questions {
  if (_questions is EqualUnmodifiableListView) return _questions;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_questions);
}


/// Create a copy of Quiz
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$QuizCopyWith<_Quiz> get copyWith => __$QuizCopyWithImpl<_Quiz>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$QuizToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _Quiz&&const DeepCollectionEquality().equals(other.questions, _questions));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,const DeepCollectionEquality().hash(_questions));
}

@override
String toString() {
    return 'Quiz(questions: $questions)';
}


}

/// @nodoc
abstract mixin class _$QuizCopyWith<$Res> implements $QuizCopyWith<$Res> {
  factory _$QuizCopyWith(_Quiz value, $Res Function(_Quiz) _then) = __$QuizCopyWithImpl;
@override @useResult
$Res call({
 List<QuizQuestion> questions
});




}
/// @nodoc
class __$QuizCopyWithImpl<$Res>
    implements _$QuizCopyWith<$Res> {
  __$QuizCopyWithImpl(this._self, this._then);

  final _Quiz _self;
  final $Res Function(_Quiz) _then;

/// Create a copy of Quiz
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? questions = null,}) {
  return _then(_Quiz(
questions: null == questions ? _self._questions : questions // ignore: cast_nullable_to_non_nullable
as List<QuizQuestion>,
  ));
}


}


/// @nodoc
mixin _$Flashcard {

 String get front; String get back; int? get citation;
/// Create a copy of Flashcard
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$FlashcardCopyWith<Flashcard> get copyWith => _$FlashcardCopyWithImpl<Flashcard>(this as Flashcard, _$identity);

  /// Serializes this Flashcard to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as Flashcard;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is Flashcard&&(identical(other.front, _this.front) || other.front == _this.front)&&(identical(other.back, _this.back) || other.back == _this.back)&&(identical(other.citation, _this.citation) || other.citation == _this.citation));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as Flashcard;
  return Object.hash(runtimeType,_this.front,_this.back,_this.citation);
}

@override
String toString() {
  final _this = this as Flashcard;
  return 'Flashcard(front: ${_this.front}, back: ${_this.back}, citation: ${_this.citation})';
}


}

/// @nodoc
abstract mixin class $FlashcardCopyWith<$Res>  {
  factory $FlashcardCopyWith(Flashcard value, $Res Function(Flashcard) _then) = _$FlashcardCopyWithImpl;
@useResult
$Res call({
 String front, String back, int? citation
});




}
/// @nodoc
class _$FlashcardCopyWithImpl<$Res>
    implements $FlashcardCopyWith<$Res> {
  _$FlashcardCopyWithImpl(this._self, this._then);

  final Flashcard _self;
  final $Res Function(Flashcard) _then;

/// Create a copy of Flashcard
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? front = null,Object? back = null,Object? citation = freezed,}) {
  return _then(Flashcard(
front: null == front ? _self.front : front // ignore: cast_nullable_to_non_nullable
as String,back: null == back ? _self.back : back // ignore: cast_nullable_to_non_nullable
as String,citation: freezed == citation ? _self.citation : citation // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}

}


/// Adds pattern-matching-related methods to [Flashcard].
extension FlashcardPatterns on Flashcard {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _Flashcard value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _Flashcard() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _Flashcard value)  $default,){
final _that = this;
switch (_that) {
case _Flashcard():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _Flashcard value)?  $default,){
final _that = this;
switch (_that) {
case _Flashcard() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String front,  String back,  int? citation)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _Flashcard() when $default != null:
return $default(_that.front,_that.back,_that.citation);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String front,  String back,  int? citation)  $default,) {final _that = this;
switch (_that) {
case _Flashcard():
return $default(_that.front,_that.back,_that.citation);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String front,  String back,  int? citation)?  $default,) {final _that = this;
switch (_that) {
case _Flashcard() when $default != null:
return $default(_that.front,_that.back,_that.citation);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _Flashcard implements Flashcard {
  const _Flashcard({required this.front, required this.back, this.citation});
  factory _Flashcard.fromJson(Map<String, dynamic> json) => _$FlashcardFromJson(json);

@override final  String front;
@override final  String back;
@override final  int? citation;

/// Create a copy of Flashcard
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$FlashcardCopyWith<_Flashcard> get copyWith => __$FlashcardCopyWithImpl<_Flashcard>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$FlashcardToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _Flashcard&&(identical(other.front, front) || other.front == front)&&(identical(other.back, back) || other.back == back)&&(identical(other.citation, citation) || other.citation == citation));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,front,back,citation);
}

@override
String toString() {
    return 'Flashcard(front: $front, back: $back, citation: $citation)';
}


}

/// @nodoc
abstract mixin class _$FlashcardCopyWith<$Res> implements $FlashcardCopyWith<$Res> {
  factory _$FlashcardCopyWith(_Flashcard value, $Res Function(_Flashcard) _then) = __$FlashcardCopyWithImpl;
@override @useResult
$Res call({
 String front, String back, int? citation
});




}
/// @nodoc
class __$FlashcardCopyWithImpl<$Res>
    implements _$FlashcardCopyWith<$Res> {
  __$FlashcardCopyWithImpl(this._self, this._then);

  final _Flashcard _self;
  final $Res Function(_Flashcard) _then;

/// Create a copy of Flashcard
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? front = null,Object? back = null,Object? citation = freezed,}) {
  return _then(_Flashcard(
front: null == front ? _self.front : front // ignore: cast_nullable_to_non_nullable
as String,back: null == back ? _self.back : back // ignore: cast_nullable_to_non_nullable
as String,citation: freezed == citation ? _self.citation : citation // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}


}


/// @nodoc
mixin _$FlashcardDeck {

 List<Flashcard> get cards;
/// Create a copy of FlashcardDeck
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$FlashcardDeckCopyWith<FlashcardDeck> get copyWith => _$FlashcardDeckCopyWithImpl<FlashcardDeck>(this as FlashcardDeck, _$identity);

  /// Serializes this FlashcardDeck to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as FlashcardDeck;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is FlashcardDeck&&const DeepCollectionEquality().equals(other.cards, _this.cards));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as FlashcardDeck;
  return Object.hash(runtimeType,const DeepCollectionEquality().hash(_this.cards));
}

@override
String toString() {
  final _this = this as FlashcardDeck;
  return 'FlashcardDeck(cards: ${_this.cards})';
}


}

/// @nodoc
abstract mixin class $FlashcardDeckCopyWith<$Res>  {
  factory $FlashcardDeckCopyWith(FlashcardDeck value, $Res Function(FlashcardDeck) _then) = _$FlashcardDeckCopyWithImpl;
@useResult
$Res call({
 List<Flashcard> cards
});




}
/// @nodoc
class _$FlashcardDeckCopyWithImpl<$Res>
    implements $FlashcardDeckCopyWith<$Res> {
  _$FlashcardDeckCopyWithImpl(this._self, this._then);

  final FlashcardDeck _self;
  final $Res Function(FlashcardDeck) _then;

/// Create a copy of FlashcardDeck
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? cards = null,}) {
  return _then(FlashcardDeck(
cards: null == cards ? _self.cards : cards // ignore: cast_nullable_to_non_nullable
as List<Flashcard>,
  ));
}

}


/// Adds pattern-matching-related methods to [FlashcardDeck].
extension FlashcardDeckPatterns on FlashcardDeck {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _FlashcardDeck value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _FlashcardDeck() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _FlashcardDeck value)  $default,){
final _that = this;
switch (_that) {
case _FlashcardDeck():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _FlashcardDeck value)?  $default,){
final _that = this;
switch (_that) {
case _FlashcardDeck() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( List<Flashcard> cards)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _FlashcardDeck() when $default != null:
return $default(_that.cards);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( List<Flashcard> cards)  $default,) {final _that = this;
switch (_that) {
case _FlashcardDeck():
return $default(_that.cards);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( List<Flashcard> cards)?  $default,) {final _that = this;
switch (_that) {
case _FlashcardDeck() when $default != null:
return $default(_that.cards);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _FlashcardDeck implements FlashcardDeck {
  const _FlashcardDeck({required  List<Flashcard> cards}): _cards = cards;
  factory _FlashcardDeck.fromJson(Map<String, dynamic> json) => _$FlashcardDeckFromJson(json);

 final  List<Flashcard> _cards;
@override List<Flashcard> get cards {
  if (_cards is EqualUnmodifiableListView) return _cards;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_cards);
}


/// Create a copy of FlashcardDeck
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$FlashcardDeckCopyWith<_FlashcardDeck> get copyWith => __$FlashcardDeckCopyWithImpl<_FlashcardDeck>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$FlashcardDeckToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _FlashcardDeck&&const DeepCollectionEquality().equals(other.cards, _cards));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,const DeepCollectionEquality().hash(_cards));
}

@override
String toString() {
    return 'FlashcardDeck(cards: $cards)';
}


}

/// @nodoc
abstract mixin class _$FlashcardDeckCopyWith<$Res> implements $FlashcardDeckCopyWith<$Res> {
  factory _$FlashcardDeckCopyWith(_FlashcardDeck value, $Res Function(_FlashcardDeck) _then) = __$FlashcardDeckCopyWithImpl;
@override @useResult
$Res call({
 List<Flashcard> cards
});




}
/// @nodoc
class __$FlashcardDeckCopyWithImpl<$Res>
    implements _$FlashcardDeckCopyWith<$Res> {
  __$FlashcardDeckCopyWithImpl(this._self, this._then);

  final _FlashcardDeck _self;
  final $Res Function(_FlashcardDeck) _then;

/// Create a copy of FlashcardDeck
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? cards = null,}) {
  return _then(_FlashcardDeck(
cards: null == cards ? _self._cards : cards // ignore: cast_nullable_to_non_nullable
as List<Flashcard>,
  ));
}


}


/// @nodoc
mixin _$SummaryTerm {

 String get term; String get meaning;
/// Create a copy of SummaryTerm
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$SummaryTermCopyWith<SummaryTerm> get copyWith => _$SummaryTermCopyWithImpl<SummaryTerm>(this as SummaryTerm, _$identity);

  /// Serializes this SummaryTerm to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as SummaryTerm;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is SummaryTerm&&(identical(other.term, _this.term) || other.term == _this.term)&&(identical(other.meaning, _this.meaning) || other.meaning == _this.meaning));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as SummaryTerm;
  return Object.hash(runtimeType,_this.term,_this.meaning);
}

@override
String toString() {
  final _this = this as SummaryTerm;
  return 'SummaryTerm(term: ${_this.term}, meaning: ${_this.meaning})';
}


}

/// @nodoc
abstract mixin class $SummaryTermCopyWith<$Res>  {
  factory $SummaryTermCopyWith(SummaryTerm value, $Res Function(SummaryTerm) _then) = _$SummaryTermCopyWithImpl;
@useResult
$Res call({
 String term, String meaning
});




}
/// @nodoc
class _$SummaryTermCopyWithImpl<$Res>
    implements $SummaryTermCopyWith<$Res> {
  _$SummaryTermCopyWithImpl(this._self, this._then);

  final SummaryTerm _self;
  final $Res Function(SummaryTerm) _then;

/// Create a copy of SummaryTerm
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? term = null,Object? meaning = null,}) {
  return _then(SummaryTerm(
term: null == term ? _self.term : term // ignore: cast_nullable_to_non_nullable
as String,meaning: null == meaning ? _self.meaning : meaning // ignore: cast_nullable_to_non_nullable
as String,
  ));
}

}


/// Adds pattern-matching-related methods to [SummaryTerm].
extension SummaryTermPatterns on SummaryTerm {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _SummaryTerm value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _SummaryTerm() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _SummaryTerm value)  $default,){
final _that = this;
switch (_that) {
case _SummaryTerm():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _SummaryTerm value)?  $default,){
final _that = this;
switch (_that) {
case _SummaryTerm() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String term,  String meaning)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _SummaryTerm() when $default != null:
return $default(_that.term,_that.meaning);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String term,  String meaning)  $default,) {final _that = this;
switch (_that) {
case _SummaryTerm():
return $default(_that.term,_that.meaning);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String term,  String meaning)?  $default,) {final _that = this;
switch (_that) {
case _SummaryTerm() when $default != null:
return $default(_that.term,_that.meaning);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _SummaryTerm implements SummaryTerm {
  const _SummaryTerm({required this.term, required this.meaning});
  factory _SummaryTerm.fromJson(Map<String, dynamic> json) => _$SummaryTermFromJson(json);

@override final  String term;
@override final  String meaning;

/// Create a copy of SummaryTerm
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$SummaryTermCopyWith<_SummaryTerm> get copyWith => __$SummaryTermCopyWithImpl<_SummaryTerm>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$SummaryTermToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _SummaryTerm&&(identical(other.term, term) || other.term == term)&&(identical(other.meaning, meaning) || other.meaning == meaning));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,term,meaning);
}

@override
String toString() {
    return 'SummaryTerm(term: $term, meaning: $meaning)';
}


}

/// @nodoc
abstract mixin class _$SummaryTermCopyWith<$Res> implements $SummaryTermCopyWith<$Res> {
  factory _$SummaryTermCopyWith(_SummaryTerm value, $Res Function(_SummaryTerm) _then) = __$SummaryTermCopyWithImpl;
@override @useResult
$Res call({
 String term, String meaning
});




}
/// @nodoc
class __$SummaryTermCopyWithImpl<$Res>
    implements _$SummaryTermCopyWith<$Res> {
  __$SummaryTermCopyWithImpl(this._self, this._then);

  final _SummaryTerm _self;
  final $Res Function(_SummaryTerm) _then;

/// Create a copy of SummaryTerm
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? term = null,Object? meaning = null,}) {
  return _then(_SummaryTerm(
term: null == term ? _self.term : term // ignore: cast_nullable_to_non_nullable
as String,meaning: null == meaning ? _self.meaning : meaning // ignore: cast_nullable_to_non_nullable
as String,
  ));
}


}


/// @nodoc
mixin _$StudySummary {

 List<String> get keyPoints; List<SummaryTerm> get terms; List<String> get homework; List<int> get citations;
/// Create a copy of StudySummary
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$StudySummaryCopyWith<StudySummary> get copyWith => _$StudySummaryCopyWithImpl<StudySummary>(this as StudySummary, _$identity);

  /// Serializes this StudySummary to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as StudySummary;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is StudySummary&&const DeepCollectionEquality().equals(other.keyPoints, _this.keyPoints)&&const DeepCollectionEquality().equals(other.terms, _this.terms)&&const DeepCollectionEquality().equals(other.homework, _this.homework)&&const DeepCollectionEquality().equals(other.citations, _this.citations));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as StudySummary;
  return Object.hash(runtimeType,const DeepCollectionEquality().hash(_this.keyPoints),const DeepCollectionEquality().hash(_this.terms),const DeepCollectionEquality().hash(_this.homework),const DeepCollectionEquality().hash(_this.citations));
}

@override
String toString() {
  final _this = this as StudySummary;
  return 'StudySummary(keyPoints: ${_this.keyPoints}, terms: ${_this.terms}, homework: ${_this.homework}, citations: ${_this.citations})';
}


}

/// @nodoc
abstract mixin class $StudySummaryCopyWith<$Res>  {
  factory $StudySummaryCopyWith(StudySummary value, $Res Function(StudySummary) _then) = _$StudySummaryCopyWithImpl;
@useResult
$Res call({
 List<String> keyPoints, List<SummaryTerm> terms, List<String> homework, List<int> citations
});




}
/// @nodoc
class _$StudySummaryCopyWithImpl<$Res>
    implements $StudySummaryCopyWith<$Res> {
  _$StudySummaryCopyWithImpl(this._self, this._then);

  final StudySummary _self;
  final $Res Function(StudySummary) _then;

/// Create a copy of StudySummary
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? keyPoints = null,Object? terms = null,Object? homework = null,Object? citations = null,}) {
  return _then(StudySummary(
keyPoints: null == keyPoints ? _self.keyPoints : keyPoints // ignore: cast_nullable_to_non_nullable
as List<String>,terms: null == terms ? _self.terms : terms // ignore: cast_nullable_to_non_nullable
as List<SummaryTerm>,homework: null == homework ? _self.homework : homework // ignore: cast_nullable_to_non_nullable
as List<String>,citations: null == citations ? _self.citations : citations // ignore: cast_nullable_to_non_nullable
as List<int>,
  ));
}

}


/// Adds pattern-matching-related methods to [StudySummary].
extension StudySummaryPatterns on StudySummary {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _StudySummary value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _StudySummary() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _StudySummary value)  $default,){
final _that = this;
switch (_that) {
case _StudySummary():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _StudySummary value)?  $default,){
final _that = this;
switch (_that) {
case _StudySummary() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( List<String> keyPoints,  List<SummaryTerm> terms,  List<String> homework,  List<int> citations)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _StudySummary() when $default != null:
return $default(_that.keyPoints,_that.terms,_that.homework,_that.citations);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( List<String> keyPoints,  List<SummaryTerm> terms,  List<String> homework,  List<int> citations)  $default,) {final _that = this;
switch (_that) {
case _StudySummary():
return $default(_that.keyPoints,_that.terms,_that.homework,_that.citations);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( List<String> keyPoints,  List<SummaryTerm> terms,  List<String> homework,  List<int> citations)?  $default,) {final _that = this;
switch (_that) {
case _StudySummary() when $default != null:
return $default(_that.keyPoints,_that.terms,_that.homework,_that.citations);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _StudySummary implements StudySummary {
  const _StudySummary({ List<String> keyPoints = const <String>[],  List<SummaryTerm> terms = const <SummaryTerm>[],  List<String> homework = const <String>[],  List<int> citations = const <int>[]}): _keyPoints = keyPoints,_terms = terms,_homework = homework,_citations = citations;
  factory _StudySummary.fromJson(Map<String, dynamic> json) => _$StudySummaryFromJson(json);

 final  List<String> _keyPoints;
@override@JsonKey() List<String> get keyPoints {
  if (_keyPoints is EqualUnmodifiableListView) return _keyPoints;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_keyPoints);
}

 final  List<SummaryTerm> _terms;
@override@JsonKey() List<SummaryTerm> get terms {
  if (_terms is EqualUnmodifiableListView) return _terms;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_terms);
}

 final  List<String> _homework;
@override@JsonKey() List<String> get homework {
  if (_homework is EqualUnmodifiableListView) return _homework;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_homework);
}

 final  List<int> _citations;
@override@JsonKey() List<int> get citations {
  if (_citations is EqualUnmodifiableListView) return _citations;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_citations);
}


/// Create a copy of StudySummary
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$StudySummaryCopyWith<_StudySummary> get copyWith => __$StudySummaryCopyWithImpl<_StudySummary>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$StudySummaryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _StudySummary&&const DeepCollectionEquality().equals(other.keyPoints, _keyPoints)&&const DeepCollectionEquality().equals(other.terms, _terms)&&const DeepCollectionEquality().equals(other.homework, _homework)&&const DeepCollectionEquality().equals(other.citations, _citations));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,const DeepCollectionEquality().hash(_keyPoints),const DeepCollectionEquality().hash(_terms),const DeepCollectionEquality().hash(_homework),const DeepCollectionEquality().hash(_citations));
}

@override
String toString() {
    return 'StudySummary(keyPoints: $keyPoints, terms: $terms, homework: $homework, citations: $citations)';
}


}

/// @nodoc
abstract mixin class _$StudySummaryCopyWith<$Res> implements $StudySummaryCopyWith<$Res> {
  factory _$StudySummaryCopyWith(_StudySummary value, $Res Function(_StudySummary) _then) = __$StudySummaryCopyWithImpl;
@override @useResult
$Res call({
 List<String> keyPoints, List<SummaryTerm> terms, List<String> homework, List<int> citations
});




}
/// @nodoc
class __$StudySummaryCopyWithImpl<$Res>
    implements _$StudySummaryCopyWith<$Res> {
  __$StudySummaryCopyWithImpl(this._self, this._then);

  final _StudySummary _self;
  final $Res Function(_StudySummary) _then;

/// Create a copy of StudySummary
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? keyPoints = null,Object? terms = null,Object? homework = null,Object? citations = null,}) {
  return _then(_StudySummary(
keyPoints: null == keyPoints ? _self._keyPoints : keyPoints // ignore: cast_nullable_to_non_nullable
as List<String>,terms: null == terms ? _self._terms : terms // ignore: cast_nullable_to_non_nullable
as List<SummaryTerm>,homework: null == homework ? _self._homework : homework // ignore: cast_nullable_to_non_nullable
as List<String>,citations: null == citations ? _self._citations : citations // ignore: cast_nullable_to_non_nullable
as List<int>,
  ));
}


}


/// @nodoc
mixin _$StudyPlanTask {

 String get title; int get minutes; String get kind;
/// Create a copy of StudyPlanTask
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$StudyPlanTaskCopyWith<StudyPlanTask> get copyWith => _$StudyPlanTaskCopyWithImpl<StudyPlanTask>(this as StudyPlanTask, _$identity);

  /// Serializes this StudyPlanTask to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as StudyPlanTask;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is StudyPlanTask&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.minutes, _this.minutes) || other.minutes == _this.minutes)&&(identical(other.kind, _this.kind) || other.kind == _this.kind));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as StudyPlanTask;
  return Object.hash(runtimeType,_this.title,_this.minutes,_this.kind);
}

@override
String toString() {
  final _this = this as StudyPlanTask;
  return 'StudyPlanTask(title: ${_this.title}, minutes: ${_this.minutes}, kind: ${_this.kind})';
}


}

/// @nodoc
abstract mixin class $StudyPlanTaskCopyWith<$Res>  {
  factory $StudyPlanTaskCopyWith(StudyPlanTask value, $Res Function(StudyPlanTask) _then) = _$StudyPlanTaskCopyWithImpl;
@useResult
$Res call({
 String title, int minutes, String kind
});




}
/// @nodoc
class _$StudyPlanTaskCopyWithImpl<$Res>
    implements $StudyPlanTaskCopyWith<$Res> {
  _$StudyPlanTaskCopyWithImpl(this._self, this._then);

  final StudyPlanTask _self;
  final $Res Function(StudyPlanTask) _then;

/// Create a copy of StudyPlanTask
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? title = null,Object? minutes = null,Object? kind = null,}) {
  return _then(StudyPlanTask(
title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,minutes: null == minutes ? _self.minutes : minutes // ignore: cast_nullable_to_non_nullable
as int,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as String,
  ));
}

}


/// Adds pattern-matching-related methods to [StudyPlanTask].
extension StudyPlanTaskPatterns on StudyPlanTask {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _StudyPlanTask value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _StudyPlanTask() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _StudyPlanTask value)  $default,){
final _that = this;
switch (_that) {
case _StudyPlanTask():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _StudyPlanTask value)?  $default,){
final _that = this;
switch (_that) {
case _StudyPlanTask() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String title,  int minutes,  String kind)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _StudyPlanTask() when $default != null:
return $default(_that.title,_that.minutes,_that.kind);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String title,  int minutes,  String kind)  $default,) {final _that = this;
switch (_that) {
case _StudyPlanTask():
return $default(_that.title,_that.minutes,_that.kind);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String title,  int minutes,  String kind)?  $default,) {final _that = this;
switch (_that) {
case _StudyPlanTask() when $default != null:
return $default(_that.title,_that.minutes,_that.kind);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _StudyPlanTask implements StudyPlanTask {
  const _StudyPlanTask({required this.title, this.minutes = 0, this.kind = 'study'});
  factory _StudyPlanTask.fromJson(Map<String, dynamic> json) => _$StudyPlanTaskFromJson(json);

@override final  String title;
@override@JsonKey() final  int minutes;
@override@JsonKey() final  String kind;

/// Create a copy of StudyPlanTask
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$StudyPlanTaskCopyWith<_StudyPlanTask> get copyWith => __$StudyPlanTaskCopyWithImpl<_StudyPlanTask>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$StudyPlanTaskToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _StudyPlanTask&&(identical(other.title, title) || other.title == title)&&(identical(other.minutes, minutes) || other.minutes == minutes)&&(identical(other.kind, kind) || other.kind == kind));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,title,minutes,kind);
}

@override
String toString() {
    return 'StudyPlanTask(title: $title, minutes: $minutes, kind: $kind)';
}


}

/// @nodoc
abstract mixin class _$StudyPlanTaskCopyWith<$Res> implements $StudyPlanTaskCopyWith<$Res> {
  factory _$StudyPlanTaskCopyWith(_StudyPlanTask value, $Res Function(_StudyPlanTask) _then) = __$StudyPlanTaskCopyWithImpl;
@override @useResult
$Res call({
 String title, int minutes, String kind
});




}
/// @nodoc
class __$StudyPlanTaskCopyWithImpl<$Res>
    implements _$StudyPlanTaskCopyWith<$Res> {
  __$StudyPlanTaskCopyWithImpl(this._self, this._then);

  final _StudyPlanTask _self;
  final $Res Function(_StudyPlanTask) _then;

/// Create a copy of StudyPlanTask
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? title = null,Object? minutes = null,Object? kind = null,}) {
  return _then(_StudyPlanTask(
title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,minutes: null == minutes ? _self.minutes : minutes // ignore: cast_nullable_to_non_nullable
as int,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as String,
  ));
}


}


/// @nodoc
mixin _$StudyPlanWeek {

 int get week; String get focus; List<StudyPlanTask> get tasks;
/// Create a copy of StudyPlanWeek
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$StudyPlanWeekCopyWith<StudyPlanWeek> get copyWith => _$StudyPlanWeekCopyWithImpl<StudyPlanWeek>(this as StudyPlanWeek, _$identity);

  /// Serializes this StudyPlanWeek to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as StudyPlanWeek;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is StudyPlanWeek&&(identical(other.week, _this.week) || other.week == _this.week)&&(identical(other.focus, _this.focus) || other.focus == _this.focus)&&const DeepCollectionEquality().equals(other.tasks, _this.tasks));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as StudyPlanWeek;
  return Object.hash(runtimeType,_this.week,_this.focus,const DeepCollectionEquality().hash(_this.tasks));
}

@override
String toString() {
  final _this = this as StudyPlanWeek;
  return 'StudyPlanWeek(week: ${_this.week}, focus: ${_this.focus}, tasks: ${_this.tasks})';
}


}

/// @nodoc
abstract mixin class $StudyPlanWeekCopyWith<$Res>  {
  factory $StudyPlanWeekCopyWith(StudyPlanWeek value, $Res Function(StudyPlanWeek) _then) = _$StudyPlanWeekCopyWithImpl;
@useResult
$Res call({
 int week, String focus, List<StudyPlanTask> tasks
});




}
/// @nodoc
class _$StudyPlanWeekCopyWithImpl<$Res>
    implements $StudyPlanWeekCopyWith<$Res> {
  _$StudyPlanWeekCopyWithImpl(this._self, this._then);

  final StudyPlanWeek _self;
  final $Res Function(StudyPlanWeek) _then;

/// Create a copy of StudyPlanWeek
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? week = null,Object? focus = null,Object? tasks = null,}) {
  return _then(StudyPlanWeek(
week: null == week ? _self.week : week // ignore: cast_nullable_to_non_nullable
as int,focus: null == focus ? _self.focus : focus // ignore: cast_nullable_to_non_nullable
as String,tasks: null == tasks ? _self.tasks : tasks // ignore: cast_nullable_to_non_nullable
as List<StudyPlanTask>,
  ));
}

}


/// Adds pattern-matching-related methods to [StudyPlanWeek].
extension StudyPlanWeekPatterns on StudyPlanWeek {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _StudyPlanWeek value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _StudyPlanWeek() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _StudyPlanWeek value)  $default,){
final _that = this;
switch (_that) {
case _StudyPlanWeek():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _StudyPlanWeek value)?  $default,){
final _that = this;
switch (_that) {
case _StudyPlanWeek() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int week,  String focus,  List<StudyPlanTask> tasks)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _StudyPlanWeek() when $default != null:
return $default(_that.week,_that.focus,_that.tasks);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int week,  String focus,  List<StudyPlanTask> tasks)  $default,) {final _that = this;
switch (_that) {
case _StudyPlanWeek():
return $default(_that.week,_that.focus,_that.tasks);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int week,  String focus,  List<StudyPlanTask> tasks)?  $default,) {final _that = this;
switch (_that) {
case _StudyPlanWeek() when $default != null:
return $default(_that.week,_that.focus,_that.tasks);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _StudyPlanWeek implements StudyPlanWeek {
  const _StudyPlanWeek({required this.week, required this.focus,  List<StudyPlanTask> tasks = const <StudyPlanTask>[]}): _tasks = tasks;
  factory _StudyPlanWeek.fromJson(Map<String, dynamic> json) => _$StudyPlanWeekFromJson(json);

@override final  int week;
@override final  String focus;
 final  List<StudyPlanTask> _tasks;
@override@JsonKey() List<StudyPlanTask> get tasks {
  if (_tasks is EqualUnmodifiableListView) return _tasks;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_tasks);
}


/// Create a copy of StudyPlanWeek
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$StudyPlanWeekCopyWith<_StudyPlanWeek> get copyWith => __$StudyPlanWeekCopyWithImpl<_StudyPlanWeek>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$StudyPlanWeekToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _StudyPlanWeek&&(identical(other.week, week) || other.week == week)&&(identical(other.focus, focus) || other.focus == focus)&&const DeepCollectionEquality().equals(other.tasks, _tasks));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,week,focus,const DeepCollectionEquality().hash(_tasks));
}

@override
String toString() {
    return 'StudyPlanWeek(week: $week, focus: $focus, tasks: $tasks)';
}


}

/// @nodoc
abstract mixin class _$StudyPlanWeekCopyWith<$Res> implements $StudyPlanWeekCopyWith<$Res> {
  factory _$StudyPlanWeekCopyWith(_StudyPlanWeek value, $Res Function(_StudyPlanWeek) _then) = __$StudyPlanWeekCopyWithImpl;
@override @useResult
$Res call({
 int week, String focus, List<StudyPlanTask> tasks
});




}
/// @nodoc
class __$StudyPlanWeekCopyWithImpl<$Res>
    implements _$StudyPlanWeekCopyWith<$Res> {
  __$StudyPlanWeekCopyWithImpl(this._self, this._then);

  final _StudyPlanWeek _self;
  final $Res Function(_StudyPlanWeek) _then;

/// Create a copy of StudyPlanWeek
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? week = null,Object? focus = null,Object? tasks = null,}) {
  return _then(_StudyPlanWeek(
week: null == week ? _self.week : week // ignore: cast_nullable_to_non_nullable
as int,focus: null == focus ? _self.focus : focus // ignore: cast_nullable_to_non_nullable
as String,tasks: null == tasks ? _self._tasks : tasks // ignore: cast_nullable_to_non_nullable
as List<StudyPlanTask>,
  ));
}


}


/// @nodoc
mixin _$StudyPlan {

 List<StudyPlanWeek> get weeks; List<String> get tips;
/// Create a copy of StudyPlan
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$StudyPlanCopyWith<StudyPlan> get copyWith => _$StudyPlanCopyWithImpl<StudyPlan>(this as StudyPlan, _$identity);

  /// Serializes this StudyPlan to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as StudyPlan;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is StudyPlan&&const DeepCollectionEquality().equals(other.weeks, _this.weeks)&&const DeepCollectionEquality().equals(other.tips, _this.tips));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as StudyPlan;
  return Object.hash(runtimeType,const DeepCollectionEquality().hash(_this.weeks),const DeepCollectionEquality().hash(_this.tips));
}

@override
String toString() {
  final _this = this as StudyPlan;
  return 'StudyPlan(weeks: ${_this.weeks}, tips: ${_this.tips})';
}


}

/// @nodoc
abstract mixin class $StudyPlanCopyWith<$Res>  {
  factory $StudyPlanCopyWith(StudyPlan value, $Res Function(StudyPlan) _then) = _$StudyPlanCopyWithImpl;
@useResult
$Res call({
 List<StudyPlanWeek> weeks, List<String> tips
});




}
/// @nodoc
class _$StudyPlanCopyWithImpl<$Res>
    implements $StudyPlanCopyWith<$Res> {
  _$StudyPlanCopyWithImpl(this._self, this._then);

  final StudyPlan _self;
  final $Res Function(StudyPlan) _then;

/// Create a copy of StudyPlan
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? weeks = null,Object? tips = null,}) {
  return _then(StudyPlan(
weeks: null == weeks ? _self.weeks : weeks // ignore: cast_nullable_to_non_nullable
as List<StudyPlanWeek>,tips: null == tips ? _self.tips : tips // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}

}


/// Adds pattern-matching-related methods to [StudyPlan].
extension StudyPlanPatterns on StudyPlan {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _StudyPlan value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _StudyPlan() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _StudyPlan value)  $default,){
final _that = this;
switch (_that) {
case _StudyPlan():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _StudyPlan value)?  $default,){
final _that = this;
switch (_that) {
case _StudyPlan() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( List<StudyPlanWeek> weeks,  List<String> tips)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _StudyPlan() when $default != null:
return $default(_that.weeks,_that.tips);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( List<StudyPlanWeek> weeks,  List<String> tips)  $default,) {final _that = this;
switch (_that) {
case _StudyPlan():
return $default(_that.weeks,_that.tips);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( List<StudyPlanWeek> weeks,  List<String> tips)?  $default,) {final _that = this;
switch (_that) {
case _StudyPlan() when $default != null:
return $default(_that.weeks,_that.tips);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _StudyPlan implements StudyPlan {
  const _StudyPlan({ List<StudyPlanWeek> weeks = const <StudyPlanWeek>[],  List<String> tips = const <String>[]}): _weeks = weeks,_tips = tips;
  factory _StudyPlan.fromJson(Map<String, dynamic> json) => _$StudyPlanFromJson(json);

 final  List<StudyPlanWeek> _weeks;
@override@JsonKey() List<StudyPlanWeek> get weeks {
  if (_weeks is EqualUnmodifiableListView) return _weeks;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_weeks);
}

 final  List<String> _tips;
@override@JsonKey() List<String> get tips {
  if (_tips is EqualUnmodifiableListView) return _tips;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_tips);
}


/// Create a copy of StudyPlan
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$StudyPlanCopyWith<_StudyPlan> get copyWith => __$StudyPlanCopyWithImpl<_StudyPlan>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$StudyPlanToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _StudyPlan&&const DeepCollectionEquality().equals(other.weeks, _weeks)&&const DeepCollectionEquality().equals(other.tips, _tips));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,const DeepCollectionEquality().hash(_weeks),const DeepCollectionEquality().hash(_tips));
}

@override
String toString() {
    return 'StudyPlan(weeks: $weeks, tips: $tips)';
}


}

/// @nodoc
abstract mixin class _$StudyPlanCopyWith<$Res> implements $StudyPlanCopyWith<$Res> {
  factory _$StudyPlanCopyWith(_StudyPlan value, $Res Function(_StudyPlan) _then) = __$StudyPlanCopyWithImpl;
@override @useResult
$Res call({
 List<StudyPlanWeek> weeks, List<String> tips
});




}
/// @nodoc
class __$StudyPlanCopyWithImpl<$Res>
    implements _$StudyPlanCopyWith<$Res> {
  __$StudyPlanCopyWithImpl(this._self, this._then);

  final _StudyPlan _self;
  final $Res Function(_StudyPlan) _then;

/// Create a copy of StudyPlan
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? weeks = null,Object? tips = null,}) {
  return _then(_StudyPlan(
weeks: null == weeks ? _self._weeks : weeks // ignore: cast_nullable_to_non_nullable
as List<StudyPlanWeek>,tips: null == tips ? _self._tips : tips // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}


}


/// @nodoc
mixin _$QuizAnswerResult {

 int get chosen; int get correctIndex; bool get correct; String get explanation;
/// Create a copy of QuizAnswerResult
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$QuizAnswerResultCopyWith<QuizAnswerResult> get copyWith => _$QuizAnswerResultCopyWithImpl<QuizAnswerResult>(this as QuizAnswerResult, _$identity);

  /// Serializes this QuizAnswerResult to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as QuizAnswerResult;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is QuizAnswerResult&&(identical(other.chosen, _this.chosen) || other.chosen == _this.chosen)&&(identical(other.correctIndex, _this.correctIndex) || other.correctIndex == _this.correctIndex)&&(identical(other.correct, _this.correct) || other.correct == _this.correct)&&(identical(other.explanation, _this.explanation) || other.explanation == _this.explanation));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as QuizAnswerResult;
  return Object.hash(runtimeType,_this.chosen,_this.correctIndex,_this.correct,_this.explanation);
}

@override
String toString() {
  final _this = this as QuizAnswerResult;
  return 'QuizAnswerResult(chosen: ${_this.chosen}, correctIndex: ${_this.correctIndex}, correct: ${_this.correct}, explanation: ${_this.explanation})';
}


}

/// @nodoc
abstract mixin class $QuizAnswerResultCopyWith<$Res>  {
  factory $QuizAnswerResultCopyWith(QuizAnswerResult value, $Res Function(QuizAnswerResult) _then) = _$QuizAnswerResultCopyWithImpl;
@useResult
$Res call({
 int chosen, int correctIndex, bool correct, String explanation
});




}
/// @nodoc
class _$QuizAnswerResultCopyWithImpl<$Res>
    implements $QuizAnswerResultCopyWith<$Res> {
  _$QuizAnswerResultCopyWithImpl(this._self, this._then);

  final QuizAnswerResult _self;
  final $Res Function(QuizAnswerResult) _then;

/// Create a copy of QuizAnswerResult
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? chosen = null,Object? correctIndex = null,Object? correct = null,Object? explanation = null,}) {
  return _then(QuizAnswerResult(
chosen: null == chosen ? _self.chosen : chosen // ignore: cast_nullable_to_non_nullable
as int,correctIndex: null == correctIndex ? _self.correctIndex : correctIndex // ignore: cast_nullable_to_non_nullable
as int,correct: null == correct ? _self.correct : correct // ignore: cast_nullable_to_non_nullable
as bool,explanation: null == explanation ? _self.explanation : explanation // ignore: cast_nullable_to_non_nullable
as String,
  ));
}

}


/// Adds pattern-matching-related methods to [QuizAnswerResult].
extension QuizAnswerResultPatterns on QuizAnswerResult {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _QuizAnswerResult value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _QuizAnswerResult() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _QuizAnswerResult value)  $default,){
final _that = this;
switch (_that) {
case _QuizAnswerResult():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _QuizAnswerResult value)?  $default,){
final _that = this;
switch (_that) {
case _QuizAnswerResult() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int chosen,  int correctIndex,  bool correct,  String explanation)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _QuizAnswerResult() when $default != null:
return $default(_that.chosen,_that.correctIndex,_that.correct,_that.explanation);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int chosen,  int correctIndex,  bool correct,  String explanation)  $default,) {final _that = this;
switch (_that) {
case _QuizAnswerResult():
return $default(_that.chosen,_that.correctIndex,_that.correct,_that.explanation);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int chosen,  int correctIndex,  bool correct,  String explanation)?  $default,) {final _that = this;
switch (_that) {
case _QuizAnswerResult() when $default != null:
return $default(_that.chosen,_that.correctIndex,_that.correct,_that.explanation);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _QuizAnswerResult implements QuizAnswerResult {
  const _QuizAnswerResult({required this.chosen, required this.correctIndex, required this.correct, this.explanation = ''});
  factory _QuizAnswerResult.fromJson(Map<String, dynamic> json) => _$QuizAnswerResultFromJson(json);

@override final  int chosen;
@override final  int correctIndex;
@override final  bool correct;
@override@JsonKey() final  String explanation;

/// Create a copy of QuizAnswerResult
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$QuizAnswerResultCopyWith<_QuizAnswerResult> get copyWith => __$QuizAnswerResultCopyWithImpl<_QuizAnswerResult>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$QuizAnswerResultToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _QuizAnswerResult&&(identical(other.chosen, chosen) || other.chosen == chosen)&&(identical(other.correctIndex, correctIndex) || other.correctIndex == correctIndex)&&(identical(other.correct, correct) || other.correct == correct)&&(identical(other.explanation, explanation) || other.explanation == explanation));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,chosen,correctIndex,correct,explanation);
}

@override
String toString() {
    return 'QuizAnswerResult(chosen: $chosen, correctIndex: $correctIndex, correct: $correct, explanation: $explanation)';
}


}

/// @nodoc
abstract mixin class _$QuizAnswerResultCopyWith<$Res> implements $QuizAnswerResultCopyWith<$Res> {
  factory _$QuizAnswerResultCopyWith(_QuizAnswerResult value, $Res Function(_QuizAnswerResult) _then) = __$QuizAnswerResultCopyWithImpl;
@override @useResult
$Res call({
 int chosen, int correctIndex, bool correct, String explanation
});




}
/// @nodoc
class __$QuizAnswerResultCopyWithImpl<$Res>
    implements _$QuizAnswerResultCopyWith<$Res> {
  __$QuizAnswerResultCopyWithImpl(this._self, this._then);

  final _QuizAnswerResult _self;
  final $Res Function(_QuizAnswerResult) _then;

/// Create a copy of QuizAnswerResult
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? chosen = null,Object? correctIndex = null,Object? correct = null,Object? explanation = null,}) {
  return _then(_QuizAnswerResult(
chosen: null == chosen ? _self.chosen : chosen // ignore: cast_nullable_to_non_nullable
as int,correctIndex: null == correctIndex ? _self.correctIndex : correctIndex // ignore: cast_nullable_to_non_nullable
as int,correct: null == correct ? _self.correct : correct // ignore: cast_nullable_to_non_nullable
as bool,explanation: null == explanation ? _self.explanation : explanation // ignore: cast_nullable_to_non_nullable
as String,
  ));
}


}


/// @nodoc
mixin _$QuizAttempt {

 int get score; int get total; List<int> get answers; List<QuizAnswerResult> get results; String? get id; DateTime? get createdAt;
/// Create a copy of QuizAttempt
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$QuizAttemptCopyWith<QuizAttempt> get copyWith => _$QuizAttemptCopyWithImpl<QuizAttempt>(this as QuizAttempt, _$identity);

  /// Serializes this QuizAttempt to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as QuizAttempt;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is QuizAttempt&&(identical(other.score, _this.score) || other.score == _this.score)&&(identical(other.total, _this.total) || other.total == _this.total)&&const DeepCollectionEquality().equals(other.answers, _this.answers)&&const DeepCollectionEquality().equals(other.results, _this.results)&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as QuizAttempt;
  return Object.hash(runtimeType,_this.score,_this.total,const DeepCollectionEquality().hash(_this.answers),const DeepCollectionEquality().hash(_this.results),_this.id,_this.createdAt);
}

@override
String toString() {
  final _this = this as QuizAttempt;
  return 'QuizAttempt(score: ${_this.score}, total: ${_this.total}, answers: ${_this.answers}, results: ${_this.results}, id: ${_this.id}, createdAt: ${_this.createdAt})';
}


}

/// @nodoc
abstract mixin class $QuizAttemptCopyWith<$Res>  {
  factory $QuizAttemptCopyWith(QuizAttempt value, $Res Function(QuizAttempt) _then) = _$QuizAttemptCopyWithImpl;
@useResult
$Res call({
 int score, int total, List<int> answers, List<QuizAnswerResult> results, String? id, DateTime? createdAt
});




}
/// @nodoc
class _$QuizAttemptCopyWithImpl<$Res>
    implements $QuizAttemptCopyWith<$Res> {
  _$QuizAttemptCopyWithImpl(this._self, this._then);

  final QuizAttempt _self;
  final $Res Function(QuizAttempt) _then;

/// Create a copy of QuizAttempt
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? score = null,Object? total = null,Object? answers = null,Object? results = null,Object? id = freezed,Object? createdAt = freezed,}) {
  return _then(QuizAttempt(
score: null == score ? _self.score : score // ignore: cast_nullable_to_non_nullable
as int,total: null == total ? _self.total : total // ignore: cast_nullable_to_non_nullable
as int,answers: null == answers ? _self.answers : answers // ignore: cast_nullable_to_non_nullable
as List<int>,results: null == results ? _self.results : results // ignore: cast_nullable_to_non_nullable
as List<QuizAnswerResult>,id: freezed == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String?,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [QuizAttempt].
extension QuizAttemptPatterns on QuizAttempt {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _QuizAttempt value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _QuizAttempt() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _QuizAttempt value)  $default,){
final _that = this;
switch (_that) {
case _QuizAttempt():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _QuizAttempt value)?  $default,){
final _that = this;
switch (_that) {
case _QuizAttempt() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int score,  int total,  List<int> answers,  List<QuizAnswerResult> results,  String? id,  DateTime? createdAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _QuizAttempt() when $default != null:
return $default(_that.score,_that.total,_that.answers,_that.results,_that.id,_that.createdAt);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int score,  int total,  List<int> answers,  List<QuizAnswerResult> results,  String? id,  DateTime? createdAt)  $default,) {final _that = this;
switch (_that) {
case _QuizAttempt():
return $default(_that.score,_that.total,_that.answers,_that.results,_that.id,_that.createdAt);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int score,  int total,  List<int> answers,  List<QuizAnswerResult> results,  String? id,  DateTime? createdAt)?  $default,) {final _that = this;
switch (_that) {
case _QuizAttempt() when $default != null:
return $default(_that.score,_that.total,_that.answers,_that.results,_that.id,_that.createdAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _QuizAttempt implements QuizAttempt {
  const _QuizAttempt({required this.score, required this.total,  List<int> answers = const <int>[],  List<QuizAnswerResult> results = const <QuizAnswerResult>[], this.id, this.createdAt}): _answers = answers,_results = results;
  factory _QuizAttempt.fromJson(Map<String, dynamic> json) => _$QuizAttemptFromJson(json);

@override final  int score;
@override final  int total;
 final  List<int> _answers;
@override@JsonKey() List<int> get answers {
  if (_answers is EqualUnmodifiableListView) return _answers;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_answers);
}

 final  List<QuizAnswerResult> _results;
@override@JsonKey() List<QuizAnswerResult> get results {
  if (_results is EqualUnmodifiableListView) return _results;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_results);
}

@override final  String? id;
@override final  DateTime? createdAt;

/// Create a copy of QuizAttempt
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$QuizAttemptCopyWith<_QuizAttempt> get copyWith => __$QuizAttemptCopyWithImpl<_QuizAttempt>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$QuizAttemptToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _QuizAttempt&&(identical(other.score, score) || other.score == score)&&(identical(other.total, total) || other.total == total)&&const DeepCollectionEquality().equals(other.answers, _answers)&&const DeepCollectionEquality().equals(other.results, _results)&&(identical(other.id, id) || other.id == id)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,score,total,const DeepCollectionEquality().hash(_answers),const DeepCollectionEquality().hash(_results),id,createdAt);
}

@override
String toString() {
    return 'QuizAttempt(score: $score, total: $total, answers: $answers, results: $results, id: $id, createdAt: $createdAt)';
}


}

/// @nodoc
abstract mixin class _$QuizAttemptCopyWith<$Res> implements $QuizAttemptCopyWith<$Res> {
  factory _$QuizAttemptCopyWith(_QuizAttempt value, $Res Function(_QuizAttempt) _then) = __$QuizAttemptCopyWithImpl;
@override @useResult
$Res call({
 int score, int total, List<int> answers, List<QuizAnswerResult> results, String? id, DateTime? createdAt
});




}
/// @nodoc
class __$QuizAttemptCopyWithImpl<$Res>
    implements _$QuizAttemptCopyWith<$Res> {
  __$QuizAttemptCopyWithImpl(this._self, this._then);

  final _QuizAttempt _self;
  final $Res Function(_QuizAttempt) _then;

/// Create a copy of QuizAttempt
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? score = null,Object? total = null,Object? answers = null,Object? results = null,Object? id = freezed,Object? createdAt = freezed,}) {
  return _then(_QuizAttempt(
score: null == score ? _self.score : score // ignore: cast_nullable_to_non_nullable
as int,total: null == total ? _self.total : total // ignore: cast_nullable_to_non_nullable
as int,answers: null == answers ? _self._answers : answers // ignore: cast_nullable_to_non_nullable
as List<int>,results: null == results ? _self._results : results // ignore: cast_nullable_to_non_nullable
as List<QuizAnswerResult>,id: freezed == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String?,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$StudyItem {

 String get id;@JsonKey(unknownEnumValue: StudyItemKind.unknown) StudyItemKind get kind; String get title; String? get bookingId; bool get sharedWithBooking; bool get isMine; List<String> get sourceDocumentIds; Quiz? get quiz; FlashcardDeck? get flashcards; StudySummary? get summary; StudyPlan? get studyPlan; QuizAttempt? get lastAttempt; DateTime? get createdAt;
/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$StudyItemCopyWith<StudyItem> get copyWith => _$StudyItemCopyWithImpl<StudyItem>(this as StudyItem, _$identity);

  /// Serializes this StudyItem to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as StudyItem;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is StudyItem&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.kind, _this.kind) || other.kind == _this.kind)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.sharedWithBooking, _this.sharedWithBooking) || other.sharedWithBooking == _this.sharedWithBooking)&&(identical(other.isMine, _this.isMine) || other.isMine == _this.isMine)&&const DeepCollectionEquality().equals(other.sourceDocumentIds, _this.sourceDocumentIds)&&(identical(other.quiz, _this.quiz) || other.quiz == _this.quiz)&&(identical(other.flashcards, _this.flashcards) || other.flashcards == _this.flashcards)&&(identical(other.summary, _this.summary) || other.summary == _this.summary)&&(identical(other.studyPlan, _this.studyPlan) || other.studyPlan == _this.studyPlan)&&(identical(other.lastAttempt, _this.lastAttempt) || other.lastAttempt == _this.lastAttempt)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as StudyItem;
  return Object.hash(runtimeType,_this.id,_this.kind,_this.title,_this.bookingId,_this.sharedWithBooking,_this.isMine,const DeepCollectionEquality().hash(_this.sourceDocumentIds),_this.quiz,_this.flashcards,_this.summary,_this.studyPlan,_this.lastAttempt,_this.createdAt);
}

@override
String toString() {
  final _this = this as StudyItem;
  return 'StudyItem(id: ${_this.id}, kind: ${_this.kind}, title: ${_this.title}, bookingId: ${_this.bookingId}, sharedWithBooking: ${_this.sharedWithBooking}, isMine: ${_this.isMine}, sourceDocumentIds: ${_this.sourceDocumentIds}, quiz: ${_this.quiz}, flashcards: ${_this.flashcards}, summary: ${_this.summary}, studyPlan: ${_this.studyPlan}, lastAttempt: ${_this.lastAttempt}, createdAt: ${_this.createdAt})';
}


}

/// @nodoc
abstract mixin class $StudyItemCopyWith<$Res>  {
  factory $StudyItemCopyWith(StudyItem value, $Res Function(StudyItem) _then) = _$StudyItemCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: StudyItemKind.unknown) StudyItemKind kind, String title, String? bookingId, bool sharedWithBooking, bool isMine, List<String> sourceDocumentIds, Quiz? quiz, FlashcardDeck? flashcards, StudySummary? summary, StudyPlan? studyPlan, QuizAttempt? lastAttempt, DateTime? createdAt
});


$QuizCopyWith<$Res>? get quiz;$FlashcardDeckCopyWith<$Res>? get flashcards;$StudySummaryCopyWith<$Res>? get summary;$StudyPlanCopyWith<$Res>? get studyPlan;$QuizAttemptCopyWith<$Res>? get lastAttempt;

}
/// @nodoc
class _$StudyItemCopyWithImpl<$Res>
    implements $StudyItemCopyWith<$Res> {
  _$StudyItemCopyWithImpl(this._self, this._then);

  final StudyItem _self;
  final $Res Function(StudyItem) _then;

/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? kind = null,Object? title = null,Object? bookingId = freezed,Object? sharedWithBooking = null,Object? isMine = null,Object? sourceDocumentIds = null,Object? quiz = freezed,Object? flashcards = freezed,Object? summary = freezed,Object? studyPlan = freezed,Object? lastAttempt = freezed,Object? createdAt = freezed,}) {
  return _then(StudyItem(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as StudyItemKind,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,sharedWithBooking: null == sharedWithBooking ? _self.sharedWithBooking : sharedWithBooking // ignore: cast_nullable_to_non_nullable
as bool,isMine: null == isMine ? _self.isMine : isMine // ignore: cast_nullable_to_non_nullable
as bool,sourceDocumentIds: null == sourceDocumentIds ? _self.sourceDocumentIds : sourceDocumentIds // ignore: cast_nullable_to_non_nullable
as List<String>,quiz: freezed == quiz ? _self.quiz : quiz // ignore: cast_nullable_to_non_nullable
as Quiz?,flashcards: freezed == flashcards ? _self.flashcards : flashcards // ignore: cast_nullable_to_non_nullable
as FlashcardDeck?,summary: freezed == summary ? _self.summary : summary // ignore: cast_nullable_to_non_nullable
as StudySummary?,studyPlan: freezed == studyPlan ? _self.studyPlan : studyPlan // ignore: cast_nullable_to_non_nullable
as StudyPlan?,lastAttempt: freezed == lastAttempt ? _self.lastAttempt : lastAttempt // ignore: cast_nullable_to_non_nullable
as QuizAttempt?,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}
/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$QuizCopyWith<$Res>? get quiz {
    if (_self.quiz == null) {
    return null;
  }

  return $QuizCopyWith<$Res>(_self.quiz!, (value) {
    return _then(_self.copyWith(quiz: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$FlashcardDeckCopyWith<$Res>? get flashcards {
    if (_self.flashcards == null) {
    return null;
  }

  return $FlashcardDeckCopyWith<$Res>(_self.flashcards!, (value) {
    return _then(_self.copyWith(flashcards: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$StudySummaryCopyWith<$Res>? get summary {
    if (_self.summary == null) {
    return null;
  }

  return $StudySummaryCopyWith<$Res>(_self.summary!, (value) {
    return _then(_self.copyWith(summary: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$StudyPlanCopyWith<$Res>? get studyPlan {
    if (_self.studyPlan == null) {
    return null;
  }

  return $StudyPlanCopyWith<$Res>(_self.studyPlan!, (value) {
    return _then(_self.copyWith(studyPlan: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$QuizAttemptCopyWith<$Res>? get lastAttempt {
    if (_self.lastAttempt == null) {
    return null;
  }

  return $QuizAttemptCopyWith<$Res>(_self.lastAttempt!, (value) {
    return _then(_self.copyWith(lastAttempt: value));
  });
}
}


/// Adds pattern-matching-related methods to [StudyItem].
extension StudyItemPatterns on StudyItem {
/// A variant of `map` that fallback to returning `orElse`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _StudyItem value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _StudyItem() when $default != null:
return $default(_that);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// Callbacks receives the raw object, upcasted.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case final Subclass2 value:
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _StudyItem value)  $default,){
final _that = this;
switch (_that) {
case _StudyItem():
return $default(_that);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `map` that fallback to returning `null`.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case final Subclass value:
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _StudyItem value)?  $default,){
final _that = this;
switch (_that) {
case _StudyItem() when $default != null:
return $default(_that);case _:
  return null;

}
}
/// A variant of `when` that fallback to an `orElse` callback.
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return orElse();
/// }
/// ```

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: StudyItemKind.unknown)  StudyItemKind kind,  String title,  String? bookingId,  bool sharedWithBooking,  bool isMine,  List<String> sourceDocumentIds,  Quiz? quiz,  FlashcardDeck? flashcards,  StudySummary? summary,  StudyPlan? studyPlan,  QuizAttempt? lastAttempt,  DateTime? createdAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _StudyItem() when $default != null:
return $default(_that.id,_that.kind,_that.title,_that.bookingId,_that.sharedWithBooking,_that.isMine,_that.sourceDocumentIds,_that.quiz,_that.flashcards,_that.summary,_that.studyPlan,_that.lastAttempt,_that.createdAt);case _:
  return orElse();

}
}
/// A `switch`-like method, using callbacks.
///
/// As opposed to `map`, this offers destructuring.
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case Subclass2(:final field2):
///     return ...;
/// }
/// ```

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: StudyItemKind.unknown)  StudyItemKind kind,  String title,  String? bookingId,  bool sharedWithBooking,  bool isMine,  List<String> sourceDocumentIds,  Quiz? quiz,  FlashcardDeck? flashcards,  StudySummary? summary,  StudyPlan? studyPlan,  QuizAttempt? lastAttempt,  DateTime? createdAt)  $default,) {final _that = this;
switch (_that) {
case _StudyItem():
return $default(_that.id,_that.kind,_that.title,_that.bookingId,_that.sharedWithBooking,_that.isMine,_that.sourceDocumentIds,_that.quiz,_that.flashcards,_that.summary,_that.studyPlan,_that.lastAttempt,_that.createdAt);case _:
  throw StateError('Unexpected subclass');

}
}
/// A variant of `when` that fallback to returning `null`
///
/// It is equivalent to doing:
/// ```dart
/// switch (sealedClass) {
///   case Subclass(:final field):
///     return ...;
///   case _:
///     return null;
/// }
/// ```

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: StudyItemKind.unknown)  StudyItemKind kind,  String title,  String? bookingId,  bool sharedWithBooking,  bool isMine,  List<String> sourceDocumentIds,  Quiz? quiz,  FlashcardDeck? flashcards,  StudySummary? summary,  StudyPlan? studyPlan,  QuizAttempt? lastAttempt,  DateTime? createdAt)?  $default,) {final _that = this;
switch (_that) {
case _StudyItem() when $default != null:
return $default(_that.id,_that.kind,_that.title,_that.bookingId,_that.sharedWithBooking,_that.isMine,_that.sourceDocumentIds,_that.quiz,_that.flashcards,_that.summary,_that.studyPlan,_that.lastAttempt,_that.createdAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _StudyItem implements StudyItem {
  const _StudyItem({required this.id, @JsonKey(unknownEnumValue: StudyItemKind.unknown) required this.kind, required this.title, this.bookingId, this.sharedWithBooking = false, this.isMine = false,  List<String> sourceDocumentIds = const <String>[], this.quiz, this.flashcards, this.summary, this.studyPlan, this.lastAttempt, this.createdAt}): _sourceDocumentIds = sourceDocumentIds;
  factory _StudyItem.fromJson(Map<String, dynamic> json) => _$StudyItemFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: StudyItemKind.unknown) final  StudyItemKind kind;
@override final  String title;
@override final  String? bookingId;
@override@JsonKey() final  bool sharedWithBooking;
@override@JsonKey() final  bool isMine;
 final  List<String> _sourceDocumentIds;
@override@JsonKey() List<String> get sourceDocumentIds {
  if (_sourceDocumentIds is EqualUnmodifiableListView) return _sourceDocumentIds;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_sourceDocumentIds);
}

@override final  Quiz? quiz;
@override final  FlashcardDeck? flashcards;
@override final  StudySummary? summary;
@override final  StudyPlan? studyPlan;
@override final  QuizAttempt? lastAttempt;
@override final  DateTime? createdAt;

/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$StudyItemCopyWith<_StudyItem> get copyWith => __$StudyItemCopyWithImpl<_StudyItem>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$StudyItemToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _StudyItem&&(identical(other.id, id) || other.id == id)&&(identical(other.kind, kind) || other.kind == kind)&&(identical(other.title, title) || other.title == title)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.sharedWithBooking, sharedWithBooking) || other.sharedWithBooking == sharedWithBooking)&&(identical(other.isMine, isMine) || other.isMine == isMine)&&const DeepCollectionEquality().equals(other.sourceDocumentIds, _sourceDocumentIds)&&(identical(other.quiz, quiz) || other.quiz == quiz)&&(identical(other.flashcards, flashcards) || other.flashcards == flashcards)&&(identical(other.summary, summary) || other.summary == summary)&&(identical(other.studyPlan, studyPlan) || other.studyPlan == studyPlan)&&(identical(other.lastAttempt, lastAttempt) || other.lastAttempt == lastAttempt)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,kind,title,bookingId,sharedWithBooking,isMine,const DeepCollectionEquality().hash(_sourceDocumentIds),quiz,flashcards,summary,studyPlan,lastAttempt,createdAt);
}

@override
String toString() {
    return 'StudyItem(id: $id, kind: $kind, title: $title, bookingId: $bookingId, sharedWithBooking: $sharedWithBooking, isMine: $isMine, sourceDocumentIds: $sourceDocumentIds, quiz: $quiz, flashcards: $flashcards, summary: $summary, studyPlan: $studyPlan, lastAttempt: $lastAttempt, createdAt: $createdAt)';
}


}

/// @nodoc
abstract mixin class _$StudyItemCopyWith<$Res> implements $StudyItemCopyWith<$Res> {
  factory _$StudyItemCopyWith(_StudyItem value, $Res Function(_StudyItem) _then) = __$StudyItemCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: StudyItemKind.unknown) StudyItemKind kind, String title, String? bookingId, bool sharedWithBooking, bool isMine, List<String> sourceDocumentIds, Quiz? quiz, FlashcardDeck? flashcards, StudySummary? summary, StudyPlan? studyPlan, QuizAttempt? lastAttempt, DateTime? createdAt
});


@override $QuizCopyWith<$Res>? get quiz;@override $FlashcardDeckCopyWith<$Res>? get flashcards;@override $StudySummaryCopyWith<$Res>? get summary;@override $StudyPlanCopyWith<$Res>? get studyPlan;@override $QuizAttemptCopyWith<$Res>? get lastAttempt;

}
/// @nodoc
class __$StudyItemCopyWithImpl<$Res>
    implements _$StudyItemCopyWith<$Res> {
  __$StudyItemCopyWithImpl(this._self, this._then);

  final _StudyItem _self;
  final $Res Function(_StudyItem) _then;

/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? kind = null,Object? title = null,Object? bookingId = freezed,Object? sharedWithBooking = null,Object? isMine = null,Object? sourceDocumentIds = null,Object? quiz = freezed,Object? flashcards = freezed,Object? summary = freezed,Object? studyPlan = freezed,Object? lastAttempt = freezed,Object? createdAt = freezed,}) {
  return _then(_StudyItem(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as StudyItemKind,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,sharedWithBooking: null == sharedWithBooking ? _self.sharedWithBooking : sharedWithBooking // ignore: cast_nullable_to_non_nullable
as bool,isMine: null == isMine ? _self.isMine : isMine // ignore: cast_nullable_to_non_nullable
as bool,sourceDocumentIds: null == sourceDocumentIds ? _self._sourceDocumentIds : sourceDocumentIds // ignore: cast_nullable_to_non_nullable
as List<String>,quiz: freezed == quiz ? _self.quiz : quiz // ignore: cast_nullable_to_non_nullable
as Quiz?,flashcards: freezed == flashcards ? _self.flashcards : flashcards // ignore: cast_nullable_to_non_nullable
as FlashcardDeck?,summary: freezed == summary ? _self.summary : summary // ignore: cast_nullable_to_non_nullable
as StudySummary?,studyPlan: freezed == studyPlan ? _self.studyPlan : studyPlan // ignore: cast_nullable_to_non_nullable
as StudyPlan?,lastAttempt: freezed == lastAttempt ? _self.lastAttempt : lastAttempt // ignore: cast_nullable_to_non_nullable
as QuizAttempt?,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$QuizCopyWith<$Res>? get quiz {
    if (_self.quiz == null) {
    return null;
  }

  return $QuizCopyWith<$Res>(_self.quiz!, (value) {
    return _then(_self.copyWith(quiz: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$FlashcardDeckCopyWith<$Res>? get flashcards {
    if (_self.flashcards == null) {
    return null;
  }

  return $FlashcardDeckCopyWith<$Res>(_self.flashcards!, (value) {
    return _then(_self.copyWith(flashcards: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$StudySummaryCopyWith<$Res>? get summary {
    if (_self.summary == null) {
    return null;
  }

  return $StudySummaryCopyWith<$Res>(_self.summary!, (value) {
    return _then(_self.copyWith(summary: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$StudyPlanCopyWith<$Res>? get studyPlan {
    if (_self.studyPlan == null) {
    return null;
  }

  return $StudyPlanCopyWith<$Res>(_self.studyPlan!, (value) {
    return _then(_self.copyWith(studyPlan: value));
  });
}/// Create a copy of StudyItem
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$QuizAttemptCopyWith<$Res>? get lastAttempt {
    if (_self.lastAttempt == null) {
    return null;
  }

  return $QuizAttemptCopyWith<$Res>(_self.lastAttempt!, (value) {
    return _then(_self.copyWith(lastAttempt: value));
  });
}
}

// dart format on
