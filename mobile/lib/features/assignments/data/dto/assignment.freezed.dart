// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'assignment.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$AssignmentSummary {

 String get id; String get bookingId; String get subjectName; String get tutorName; String get studentName; String get title; DateTime get dueAt;@JsonKey(unknownEnumValue: AssignmentStatus.unknown) AssignmentStatus get status; DateTime get createdAt; DateTime? get submittedAt;@ScoreConverter() double? get aiScore;@ScoreConverter() double? get finalScore;
/// Create a copy of AssignmentSummary
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AssignmentSummaryCopyWith<AssignmentSummary> get copyWith => _$AssignmentSummaryCopyWithImpl<AssignmentSummary>(this as AssignmentSummary, _$identity);

  /// Serializes this AssignmentSummary to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AssignmentSummary;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AssignmentSummary&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.subjectName, _this.subjectName) || other.subjectName == _this.subjectName)&&(identical(other.tutorName, _this.tutorName) || other.tutorName == _this.tutorName)&&(identical(other.studentName, _this.studentName) || other.studentName == _this.studentName)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.dueAt, _this.dueAt) || other.dueAt == _this.dueAt)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.submittedAt, _this.submittedAt) || other.submittedAt == _this.submittedAt)&&(identical(other.aiScore, _this.aiScore) || other.aiScore == _this.aiScore)&&(identical(other.finalScore, _this.finalScore) || other.finalScore == _this.finalScore));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AssignmentSummary;
  return Object.hash(runtimeType,_this.id,_this.bookingId,_this.subjectName,_this.tutorName,_this.studentName,_this.title,_this.dueAt,_this.status,_this.createdAt,_this.submittedAt,_this.aiScore,_this.finalScore);
}

@override
String toString() {
  final _this = this as AssignmentSummary;
  return 'AssignmentSummary(id: ${_this.id}, bookingId: ${_this.bookingId}, subjectName: ${_this.subjectName}, tutorName: ${_this.tutorName}, studentName: ${_this.studentName}, title: ${_this.title}, dueAt: ${_this.dueAt}, status: ${_this.status}, createdAt: ${_this.createdAt}, submittedAt: ${_this.submittedAt}, aiScore: ${_this.aiScore}, finalScore: ${_this.finalScore})';
}


}

/// @nodoc
abstract mixin class $AssignmentSummaryCopyWith<$Res>  {
  factory $AssignmentSummaryCopyWith(AssignmentSummary value, $Res Function(AssignmentSummary) _then) = _$AssignmentSummaryCopyWithImpl;
@useResult
$Res call({
 String id, String bookingId, String subjectName, String tutorName, String studentName, String title, DateTime dueAt,@JsonKey(unknownEnumValue: AssignmentStatus.unknown) AssignmentStatus status, DateTime createdAt, DateTime? submittedAt,@ScoreConverter() double? aiScore,@ScoreConverter() double? finalScore
});




}
/// @nodoc
class _$AssignmentSummaryCopyWithImpl<$Res>
    implements $AssignmentSummaryCopyWith<$Res> {
  _$AssignmentSummaryCopyWithImpl(this._self, this._then);

  final AssignmentSummary _self;
  final $Res Function(AssignmentSummary) _then;

/// Create a copy of AssignmentSummary
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? bookingId = null,Object? subjectName = null,Object? tutorName = null,Object? studentName = null,Object? title = null,Object? dueAt = null,Object? status = null,Object? createdAt = null,Object? submittedAt = freezed,Object? aiScore = freezed,Object? finalScore = freezed,}) {
  return _then(AssignmentSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,bookingId: null == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,tutorName: null == tutorName ? _self.tutorName : tutorName // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,dueAt: null == dueAt ? _self.dueAt : dueAt // ignore: cast_nullable_to_non_nullable
as DateTime,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as AssignmentStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,submittedAt: freezed == submittedAt ? _self.submittedAt : submittedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,aiScore: freezed == aiScore ? _self.aiScore : aiScore // ignore: cast_nullable_to_non_nullable
as double?,finalScore: freezed == finalScore ? _self.finalScore : finalScore // ignore: cast_nullable_to_non_nullable
as double?,
  ));
}

}


/// Adds pattern-matching-related methods to [AssignmentSummary].
extension AssignmentSummaryPatterns on AssignmentSummary {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AssignmentSummary value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AssignmentSummary() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AssignmentSummary value)  $default,){
final _that = this;
switch (_that) {
case _AssignmentSummary():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AssignmentSummary value)?  $default,){
final _that = this;
switch (_that) {
case _AssignmentSummary() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String bookingId,  String subjectName,  String tutorName,  String studentName,  String title,  DateTime dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown)  AssignmentStatus status,  DateTime createdAt,  DateTime? submittedAt, @ScoreConverter()  double? aiScore, @ScoreConverter()  double? finalScore)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AssignmentSummary() when $default != null:
return $default(_that.id,_that.bookingId,_that.subjectName,_that.tutorName,_that.studentName,_that.title,_that.dueAt,_that.status,_that.createdAt,_that.submittedAt,_that.aiScore,_that.finalScore);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String bookingId,  String subjectName,  String tutorName,  String studentName,  String title,  DateTime dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown)  AssignmentStatus status,  DateTime createdAt,  DateTime? submittedAt, @ScoreConverter()  double? aiScore, @ScoreConverter()  double? finalScore)  $default,) {final _that = this;
switch (_that) {
case _AssignmentSummary():
return $default(_that.id,_that.bookingId,_that.subjectName,_that.tutorName,_that.studentName,_that.title,_that.dueAt,_that.status,_that.createdAt,_that.submittedAt,_that.aiScore,_that.finalScore);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String bookingId,  String subjectName,  String tutorName,  String studentName,  String title,  DateTime dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown)  AssignmentStatus status,  DateTime createdAt,  DateTime? submittedAt, @ScoreConverter()  double? aiScore, @ScoreConverter()  double? finalScore)?  $default,) {final _that = this;
switch (_that) {
case _AssignmentSummary() when $default != null:
return $default(_that.id,_that.bookingId,_that.subjectName,_that.tutorName,_that.studentName,_that.title,_that.dueAt,_that.status,_that.createdAt,_that.submittedAt,_that.aiScore,_that.finalScore);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AssignmentSummary implements AssignmentSummary {
  const _AssignmentSummary({required this.id, required this.bookingId, required this.subjectName, required this.tutorName, required this.studentName, required this.title, required this.dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown) required this.status, required this.createdAt, this.submittedAt, @ScoreConverter() this.aiScore, @ScoreConverter() this.finalScore});
  factory _AssignmentSummary.fromJson(Map<String, dynamic> json) => _$AssignmentSummaryFromJson(json);

@override final  String id;
@override final  String bookingId;
@override final  String subjectName;
@override final  String tutorName;
@override final  String studentName;
@override final  String title;
@override final  DateTime dueAt;
@override@JsonKey(unknownEnumValue: AssignmentStatus.unknown) final  AssignmentStatus status;
@override final  DateTime createdAt;
@override final  DateTime? submittedAt;
@override@ScoreConverter() final  double? aiScore;
@override@ScoreConverter() final  double? finalScore;

/// Create a copy of AssignmentSummary
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AssignmentSummaryCopyWith<_AssignmentSummary> get copyWith => __$AssignmentSummaryCopyWithImpl<_AssignmentSummary>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AssignmentSummaryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AssignmentSummary&&(identical(other.id, id) || other.id == id)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.subjectName, subjectName) || other.subjectName == subjectName)&&(identical(other.tutorName, tutorName) || other.tutorName == tutorName)&&(identical(other.studentName, studentName) || other.studentName == studentName)&&(identical(other.title, title) || other.title == title)&&(identical(other.dueAt, dueAt) || other.dueAt == dueAt)&&(identical(other.status, status) || other.status == status)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.submittedAt, submittedAt) || other.submittedAt == submittedAt)&&(identical(other.aiScore, aiScore) || other.aiScore == aiScore)&&(identical(other.finalScore, finalScore) || other.finalScore == finalScore));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,bookingId,subjectName,tutorName,studentName,title,dueAt,status,createdAt,submittedAt,aiScore,finalScore);
}

@override
String toString() {
    return 'AssignmentSummary(id: $id, bookingId: $bookingId, subjectName: $subjectName, tutorName: $tutorName, studentName: $studentName, title: $title, dueAt: $dueAt, status: $status, createdAt: $createdAt, submittedAt: $submittedAt, aiScore: $aiScore, finalScore: $finalScore)';
}


}

/// @nodoc
abstract mixin class _$AssignmentSummaryCopyWith<$Res> implements $AssignmentSummaryCopyWith<$Res> {
  factory _$AssignmentSummaryCopyWith(_AssignmentSummary value, $Res Function(_AssignmentSummary) _then) = __$AssignmentSummaryCopyWithImpl;
@override @useResult
$Res call({
 String id, String bookingId, String subjectName, String tutorName, String studentName, String title, DateTime dueAt,@JsonKey(unknownEnumValue: AssignmentStatus.unknown) AssignmentStatus status, DateTime createdAt, DateTime? submittedAt,@ScoreConverter() double? aiScore,@ScoreConverter() double? finalScore
});




}
/// @nodoc
class __$AssignmentSummaryCopyWithImpl<$Res>
    implements _$AssignmentSummaryCopyWith<$Res> {
  __$AssignmentSummaryCopyWithImpl(this._self, this._then);

  final _AssignmentSummary _self;
  final $Res Function(_AssignmentSummary) _then;

/// Create a copy of AssignmentSummary
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? bookingId = null,Object? subjectName = null,Object? tutorName = null,Object? studentName = null,Object? title = null,Object? dueAt = null,Object? status = null,Object? createdAt = null,Object? submittedAt = freezed,Object? aiScore = freezed,Object? finalScore = freezed,}) {
  return _then(_AssignmentSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,bookingId: null == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,tutorName: null == tutorName ? _self.tutorName : tutorName // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,dueAt: null == dueAt ? _self.dueAt : dueAt // ignore: cast_nullable_to_non_nullable
as DateTime,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as AssignmentStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,submittedAt: freezed == submittedAt ? _self.submittedAt : submittedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,aiScore: freezed == aiScore ? _self.aiScore : aiScore // ignore: cast_nullable_to_non_nullable
as double?,finalScore: freezed == finalScore ? _self.finalScore : finalScore // ignore: cast_nullable_to_non_nullable
as double?,
  ));
}


}


/// @nodoc
mixin _$Assignment {

 String get id; String get bookingId; String get subjectName; String get tutorId; String get tutorName; String get studentId; String get studentName; String get title; String get instructions; DateTime get dueAt;@JsonKey(unknownEnumValue: AssignmentStatus.unknown) AssignmentStatus get status; DateTime get createdAt;@ScoreConverter() double? get maxScore; String? get submissionText; DateTime? get submittedAt;@ScoreConverter() double? get aiScore; String? get aiFeedback; DateTime? get aiGradedAt;@ScoreConverter() double? get finalScore; String? get tutorFeedback; DateTime? get gradedAt;
/// Create a copy of Assignment
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AssignmentCopyWith<Assignment> get copyWith => _$AssignmentCopyWithImpl<Assignment>(this as Assignment, _$identity);

  /// Serializes this Assignment to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as Assignment;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is Assignment&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.subjectName, _this.subjectName) || other.subjectName == _this.subjectName)&&(identical(other.tutorId, _this.tutorId) || other.tutorId == _this.tutorId)&&(identical(other.tutorName, _this.tutorName) || other.tutorName == _this.tutorName)&&(identical(other.studentId, _this.studentId) || other.studentId == _this.studentId)&&(identical(other.studentName, _this.studentName) || other.studentName == _this.studentName)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.instructions, _this.instructions) || other.instructions == _this.instructions)&&(identical(other.dueAt, _this.dueAt) || other.dueAt == _this.dueAt)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.maxScore, _this.maxScore) || other.maxScore == _this.maxScore)&&(identical(other.submissionText, _this.submissionText) || other.submissionText == _this.submissionText)&&(identical(other.submittedAt, _this.submittedAt) || other.submittedAt == _this.submittedAt)&&(identical(other.aiScore, _this.aiScore) || other.aiScore == _this.aiScore)&&(identical(other.aiFeedback, _this.aiFeedback) || other.aiFeedback == _this.aiFeedback)&&(identical(other.aiGradedAt, _this.aiGradedAt) || other.aiGradedAt == _this.aiGradedAt)&&(identical(other.finalScore, _this.finalScore) || other.finalScore == _this.finalScore)&&(identical(other.tutorFeedback, _this.tutorFeedback) || other.tutorFeedback == _this.tutorFeedback)&&(identical(other.gradedAt, _this.gradedAt) || other.gradedAt == _this.gradedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as Assignment;
  return Object.hashAll([runtimeType,_this.id,_this.bookingId,_this.subjectName,_this.tutorId,_this.tutorName,_this.studentId,_this.studentName,_this.title,_this.instructions,_this.dueAt,_this.status,_this.createdAt,_this.maxScore,_this.submissionText,_this.submittedAt,_this.aiScore,_this.aiFeedback,_this.aiGradedAt,_this.finalScore,_this.tutorFeedback,_this.gradedAt]);
}

@override
String toString() {
  final _this = this as Assignment;
  return 'Assignment(id: ${_this.id}, bookingId: ${_this.bookingId}, subjectName: ${_this.subjectName}, tutorId: ${_this.tutorId}, tutorName: ${_this.tutorName}, studentId: ${_this.studentId}, studentName: ${_this.studentName}, title: ${_this.title}, instructions: ${_this.instructions}, dueAt: ${_this.dueAt}, status: ${_this.status}, createdAt: ${_this.createdAt}, maxScore: ${_this.maxScore}, submissionText: ${_this.submissionText}, submittedAt: ${_this.submittedAt}, aiScore: ${_this.aiScore}, aiFeedback: ${_this.aiFeedback}, aiGradedAt: ${_this.aiGradedAt}, finalScore: ${_this.finalScore}, tutorFeedback: ${_this.tutorFeedback}, gradedAt: ${_this.gradedAt})';
}


}

/// @nodoc
abstract mixin class $AssignmentCopyWith<$Res>  {
  factory $AssignmentCopyWith(Assignment value, $Res Function(Assignment) _then) = _$AssignmentCopyWithImpl;
@useResult
$Res call({
 String id, String bookingId, String subjectName, String tutorId, String tutorName, String studentId, String studentName, String title, String instructions, DateTime dueAt,@JsonKey(unknownEnumValue: AssignmentStatus.unknown) AssignmentStatus status, DateTime createdAt,@ScoreConverter() double? maxScore, String? submissionText, DateTime? submittedAt,@ScoreConverter() double? aiScore, String? aiFeedback, DateTime? aiGradedAt,@ScoreConverter() double? finalScore, String? tutorFeedback, DateTime? gradedAt
});




}
/// @nodoc
class _$AssignmentCopyWithImpl<$Res>
    implements $AssignmentCopyWith<$Res> {
  _$AssignmentCopyWithImpl(this._self, this._then);

  final Assignment _self;
  final $Res Function(Assignment) _then;

/// Create a copy of Assignment
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? bookingId = null,Object? subjectName = null,Object? tutorId = null,Object? tutorName = null,Object? studentId = null,Object? studentName = null,Object? title = null,Object? instructions = null,Object? dueAt = null,Object? status = null,Object? createdAt = null,Object? maxScore = freezed,Object? submissionText = freezed,Object? submittedAt = freezed,Object? aiScore = freezed,Object? aiFeedback = freezed,Object? aiGradedAt = freezed,Object? finalScore = freezed,Object? tutorFeedback = freezed,Object? gradedAt = freezed,}) {
  return _then(Assignment(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,bookingId: null == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,tutorId: null == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String,tutorName: null == tutorName ? _self.tutorName : tutorName // ignore: cast_nullable_to_non_nullable
as String,studentId: null == studentId ? _self.studentId : studentId // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,instructions: null == instructions ? _self.instructions : instructions // ignore: cast_nullable_to_non_nullable
as String,dueAt: null == dueAt ? _self.dueAt : dueAt // ignore: cast_nullable_to_non_nullable
as DateTime,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as AssignmentStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,maxScore: freezed == maxScore ? _self.maxScore : maxScore // ignore: cast_nullable_to_non_nullable
as double?,submissionText: freezed == submissionText ? _self.submissionText : submissionText // ignore: cast_nullable_to_non_nullable
as String?,submittedAt: freezed == submittedAt ? _self.submittedAt : submittedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,aiScore: freezed == aiScore ? _self.aiScore : aiScore // ignore: cast_nullable_to_non_nullable
as double?,aiFeedback: freezed == aiFeedback ? _self.aiFeedback : aiFeedback // ignore: cast_nullable_to_non_nullable
as String?,aiGradedAt: freezed == aiGradedAt ? _self.aiGradedAt : aiGradedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,finalScore: freezed == finalScore ? _self.finalScore : finalScore // ignore: cast_nullable_to_non_nullable
as double?,tutorFeedback: freezed == tutorFeedback ? _self.tutorFeedback : tutorFeedback // ignore: cast_nullable_to_non_nullable
as String?,gradedAt: freezed == gradedAt ? _self.gradedAt : gradedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [Assignment].
extension AssignmentPatterns on Assignment {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _Assignment value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _Assignment() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _Assignment value)  $default,){
final _that = this;
switch (_that) {
case _Assignment():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _Assignment value)?  $default,){
final _that = this;
switch (_that) {
case _Assignment() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String bookingId,  String subjectName,  String tutorId,  String tutorName,  String studentId,  String studentName,  String title,  String instructions,  DateTime dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown)  AssignmentStatus status,  DateTime createdAt, @ScoreConverter()  double? maxScore,  String? submissionText,  DateTime? submittedAt, @ScoreConverter()  double? aiScore,  String? aiFeedback,  DateTime? aiGradedAt, @ScoreConverter()  double? finalScore,  String? tutorFeedback,  DateTime? gradedAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _Assignment() when $default != null:
return $default(_that.id,_that.bookingId,_that.subjectName,_that.tutorId,_that.tutorName,_that.studentId,_that.studentName,_that.title,_that.instructions,_that.dueAt,_that.status,_that.createdAt,_that.maxScore,_that.submissionText,_that.submittedAt,_that.aiScore,_that.aiFeedback,_that.aiGradedAt,_that.finalScore,_that.tutorFeedback,_that.gradedAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String bookingId,  String subjectName,  String tutorId,  String tutorName,  String studentId,  String studentName,  String title,  String instructions,  DateTime dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown)  AssignmentStatus status,  DateTime createdAt, @ScoreConverter()  double? maxScore,  String? submissionText,  DateTime? submittedAt, @ScoreConverter()  double? aiScore,  String? aiFeedback,  DateTime? aiGradedAt, @ScoreConverter()  double? finalScore,  String? tutorFeedback,  DateTime? gradedAt)  $default,) {final _that = this;
switch (_that) {
case _Assignment():
return $default(_that.id,_that.bookingId,_that.subjectName,_that.tutorId,_that.tutorName,_that.studentId,_that.studentName,_that.title,_that.instructions,_that.dueAt,_that.status,_that.createdAt,_that.maxScore,_that.submissionText,_that.submittedAt,_that.aiScore,_that.aiFeedback,_that.aiGradedAt,_that.finalScore,_that.tutorFeedback,_that.gradedAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String bookingId,  String subjectName,  String tutorId,  String tutorName,  String studentId,  String studentName,  String title,  String instructions,  DateTime dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown)  AssignmentStatus status,  DateTime createdAt, @ScoreConverter()  double? maxScore,  String? submissionText,  DateTime? submittedAt, @ScoreConverter()  double? aiScore,  String? aiFeedback,  DateTime? aiGradedAt, @ScoreConverter()  double? finalScore,  String? tutorFeedback,  DateTime? gradedAt)?  $default,) {final _that = this;
switch (_that) {
case _Assignment() when $default != null:
return $default(_that.id,_that.bookingId,_that.subjectName,_that.tutorId,_that.tutorName,_that.studentId,_that.studentName,_that.title,_that.instructions,_that.dueAt,_that.status,_that.createdAt,_that.maxScore,_that.submissionText,_that.submittedAt,_that.aiScore,_that.aiFeedback,_that.aiGradedAt,_that.finalScore,_that.tutorFeedback,_that.gradedAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _Assignment extends Assignment {
  const _Assignment({required this.id, required this.bookingId, required this.subjectName, required this.tutorId, required this.tutorName, required this.studentId, required this.studentName, required this.title, required this.instructions, required this.dueAt, @JsonKey(unknownEnumValue: AssignmentStatus.unknown) required this.status, required this.createdAt, @ScoreConverter() this.maxScore = 10.0, this.submissionText, this.submittedAt, @ScoreConverter() this.aiScore, this.aiFeedback, this.aiGradedAt, @ScoreConverter() this.finalScore, this.tutorFeedback, this.gradedAt}): super._();
  factory _Assignment.fromJson(Map<String, dynamic> json) => _$AssignmentFromJson(json);

@override final  String id;
@override final  String bookingId;
@override final  String subjectName;
@override final  String tutorId;
@override final  String tutorName;
@override final  String studentId;
@override final  String studentName;
@override final  String title;
@override final  String instructions;
@override final  DateTime dueAt;
@override@JsonKey(unknownEnumValue: AssignmentStatus.unknown) final  AssignmentStatus status;
@override final  DateTime createdAt;
@override@JsonKey()@ScoreConverter() final  double? maxScore;
@override final  String? submissionText;
@override final  DateTime? submittedAt;
@override@ScoreConverter() final  double? aiScore;
@override final  String? aiFeedback;
@override final  DateTime? aiGradedAt;
@override@ScoreConverter() final  double? finalScore;
@override final  String? tutorFeedback;
@override final  DateTime? gradedAt;

/// Create a copy of Assignment
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AssignmentCopyWith<_Assignment> get copyWith => __$AssignmentCopyWithImpl<_Assignment>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AssignmentToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _Assignment&&(identical(other.id, id) || other.id == id)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.subjectName, subjectName) || other.subjectName == subjectName)&&(identical(other.tutorId, tutorId) || other.tutorId == tutorId)&&(identical(other.tutorName, tutorName) || other.tutorName == tutorName)&&(identical(other.studentId, studentId) || other.studentId == studentId)&&(identical(other.studentName, studentName) || other.studentName == studentName)&&(identical(other.title, title) || other.title == title)&&(identical(other.instructions, instructions) || other.instructions == instructions)&&(identical(other.dueAt, dueAt) || other.dueAt == dueAt)&&(identical(other.status, status) || other.status == status)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.maxScore, maxScore) || other.maxScore == maxScore)&&(identical(other.submissionText, submissionText) || other.submissionText == submissionText)&&(identical(other.submittedAt, submittedAt) || other.submittedAt == submittedAt)&&(identical(other.aiScore, aiScore) || other.aiScore == aiScore)&&(identical(other.aiFeedback, aiFeedback) || other.aiFeedback == aiFeedback)&&(identical(other.aiGradedAt, aiGradedAt) || other.aiGradedAt == aiGradedAt)&&(identical(other.finalScore, finalScore) || other.finalScore == finalScore)&&(identical(other.tutorFeedback, tutorFeedback) || other.tutorFeedback == tutorFeedback)&&(identical(other.gradedAt, gradedAt) || other.gradedAt == gradedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hashAll([runtimeType,id,bookingId,subjectName,tutorId,tutorName,studentId,studentName,title,instructions,dueAt,status,createdAt,maxScore,submissionText,submittedAt,aiScore,aiFeedback,aiGradedAt,finalScore,tutorFeedback,gradedAt]);
}

@override
String toString() {
    return 'Assignment(id: $id, bookingId: $bookingId, subjectName: $subjectName, tutorId: $tutorId, tutorName: $tutorName, studentId: $studentId, studentName: $studentName, title: $title, instructions: $instructions, dueAt: $dueAt, status: $status, createdAt: $createdAt, maxScore: $maxScore, submissionText: $submissionText, submittedAt: $submittedAt, aiScore: $aiScore, aiFeedback: $aiFeedback, aiGradedAt: $aiGradedAt, finalScore: $finalScore, tutorFeedback: $tutorFeedback, gradedAt: $gradedAt)';
}


}

/// @nodoc
abstract mixin class _$AssignmentCopyWith<$Res> implements $AssignmentCopyWith<$Res> {
  factory _$AssignmentCopyWith(_Assignment value, $Res Function(_Assignment) _then) = __$AssignmentCopyWithImpl;
@override @useResult
$Res call({
 String id, String bookingId, String subjectName, String tutorId, String tutorName, String studentId, String studentName, String title, String instructions, DateTime dueAt,@JsonKey(unknownEnumValue: AssignmentStatus.unknown) AssignmentStatus status, DateTime createdAt,@ScoreConverter() double? maxScore, String? submissionText, DateTime? submittedAt,@ScoreConverter() double? aiScore, String? aiFeedback, DateTime? aiGradedAt,@ScoreConverter() double? finalScore, String? tutorFeedback, DateTime? gradedAt
});




}
/// @nodoc
class __$AssignmentCopyWithImpl<$Res>
    implements _$AssignmentCopyWith<$Res> {
  __$AssignmentCopyWithImpl(this._self, this._then);

  final _Assignment _self;
  final $Res Function(_Assignment) _then;

/// Create a copy of Assignment
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? bookingId = null,Object? subjectName = null,Object? tutorId = null,Object? tutorName = null,Object? studentId = null,Object? studentName = null,Object? title = null,Object? instructions = null,Object? dueAt = null,Object? status = null,Object? createdAt = null,Object? maxScore = freezed,Object? submissionText = freezed,Object? submittedAt = freezed,Object? aiScore = freezed,Object? aiFeedback = freezed,Object? aiGradedAt = freezed,Object? finalScore = freezed,Object? tutorFeedback = freezed,Object? gradedAt = freezed,}) {
  return _then(_Assignment(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,bookingId: null == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,tutorId: null == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String,tutorName: null == tutorName ? _self.tutorName : tutorName // ignore: cast_nullable_to_non_nullable
as String,studentId: null == studentId ? _self.studentId : studentId // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,instructions: null == instructions ? _self.instructions : instructions // ignore: cast_nullable_to_non_nullable
as String,dueAt: null == dueAt ? _self.dueAt : dueAt // ignore: cast_nullable_to_non_nullable
as DateTime,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as AssignmentStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,maxScore: freezed == maxScore ? _self.maxScore : maxScore // ignore: cast_nullable_to_non_nullable
as double?,submissionText: freezed == submissionText ? _self.submissionText : submissionText // ignore: cast_nullable_to_non_nullable
as String?,submittedAt: freezed == submittedAt ? _self.submittedAt : submittedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,aiScore: freezed == aiScore ? _self.aiScore : aiScore // ignore: cast_nullable_to_non_nullable
as double?,aiFeedback: freezed == aiFeedback ? _self.aiFeedback : aiFeedback // ignore: cast_nullable_to_non_nullable
as String?,aiGradedAt: freezed == aiGradedAt ? _self.aiGradedAt : aiGradedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,finalScore: freezed == finalScore ? _self.finalScore : finalScore // ignore: cast_nullable_to_non_nullable
as double?,tutorFeedback: freezed == tutorFeedback ? _self.tutorFeedback : tutorFeedback // ignore: cast_nullable_to_non_nullable
as String?,gradedAt: freezed == gradedAt ? _self.gradedAt : gradedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}

// dart format on
