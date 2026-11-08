// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'tutor_review.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$TutorReview {

 String get id; String get studentName; int get rating; DateTime get createdAt; String? get comment;
/// Create a copy of TutorReview
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorReviewCopyWith<TutorReview> get copyWith => _$TutorReviewCopyWithImpl<TutorReview>(this as TutorReview, _$identity);

  /// Serializes this TutorReview to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as TutorReview;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorReview&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.studentName, _this.studentName) || other.studentName == _this.studentName)&&(identical(other.rating, _this.rating) || other.rating == _this.rating)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.comment, _this.comment) || other.comment == _this.comment));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as TutorReview;
  return Object.hash(runtimeType,_this.id,_this.studentName,_this.rating,_this.createdAt,_this.comment);
}

@override
String toString() {
  final _this = this as TutorReview;
  return 'TutorReview(id: ${_this.id}, studentName: ${_this.studentName}, rating: ${_this.rating}, createdAt: ${_this.createdAt}, comment: ${_this.comment})';
}


}

/// @nodoc
abstract mixin class $TutorReviewCopyWith<$Res>  {
  factory $TutorReviewCopyWith(TutorReview value, $Res Function(TutorReview) _then) = _$TutorReviewCopyWithImpl;
@useResult
$Res call({
 String id, String studentName, int rating, DateTime createdAt, String? comment
});




}
/// @nodoc
class _$TutorReviewCopyWithImpl<$Res>
    implements $TutorReviewCopyWith<$Res> {
  _$TutorReviewCopyWithImpl(this._self, this._then);

  final TutorReview _self;
  final $Res Function(TutorReview) _then;

/// Create a copy of TutorReview
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? studentName = null,Object? rating = null,Object? createdAt = null,Object? comment = freezed,}) {
  return _then(TutorReview(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,rating: null == rating ? _self.rating : rating // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,comment: freezed == comment ? _self.comment : comment // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [TutorReview].
extension TutorReviewPatterns on TutorReview {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorReview value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorReview() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorReview value)  $default,){
final _that = this;
switch (_that) {
case _TutorReview():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorReview value)?  $default,){
final _that = this;
switch (_that) {
case _TutorReview() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String studentName,  int rating,  DateTime createdAt,  String? comment)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorReview() when $default != null:
return $default(_that.id,_that.studentName,_that.rating,_that.createdAt,_that.comment);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String studentName,  int rating,  DateTime createdAt,  String? comment)  $default,) {final _that = this;
switch (_that) {
case _TutorReview():
return $default(_that.id,_that.studentName,_that.rating,_that.createdAt,_that.comment);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String studentName,  int rating,  DateTime createdAt,  String? comment)?  $default,) {final _that = this;
switch (_that) {
case _TutorReview() when $default != null:
return $default(_that.id,_that.studentName,_that.rating,_that.createdAt,_that.comment);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _TutorReview implements TutorReview {
  const _TutorReview({required this.id, required this.studentName, required this.rating, required this.createdAt, this.comment});
  factory _TutorReview.fromJson(Map<String, dynamic> json) => _$TutorReviewFromJson(json);

@override final  String id;
@override final  String studentName;
@override final  int rating;
@override final  DateTime createdAt;
@override final  String? comment;

/// Create a copy of TutorReview
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorReviewCopyWith<_TutorReview> get copyWith => __$TutorReviewCopyWithImpl<_TutorReview>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$TutorReviewToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorReview&&(identical(other.id, id) || other.id == id)&&(identical(other.studentName, studentName) || other.studentName == studentName)&&(identical(other.rating, rating) || other.rating == rating)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.comment, comment) || other.comment == comment));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,studentName,rating,createdAt,comment);
}

@override
String toString() {
    return 'TutorReview(id: $id, studentName: $studentName, rating: $rating, createdAt: $createdAt, comment: $comment)';
}


}

/// @nodoc
abstract mixin class _$TutorReviewCopyWith<$Res> implements $TutorReviewCopyWith<$Res> {
  factory _$TutorReviewCopyWith(_TutorReview value, $Res Function(_TutorReview) _then) = __$TutorReviewCopyWithImpl;
@override @useResult
$Res call({
 String id, String studentName, int rating, DateTime createdAt, String? comment
});




}
/// @nodoc
class __$TutorReviewCopyWithImpl<$Res>
    implements _$TutorReviewCopyWith<$Res> {
  __$TutorReviewCopyWithImpl(this._self, this._then);

  final _TutorReview _self;
  final $Res Function(_TutorReview) _then;

/// Create a copy of TutorReview
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? studentName = null,Object? rating = null,Object? createdAt = null,Object? comment = freezed,}) {
  return _then(_TutorReview(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,rating: null == rating ? _self.rating : rating // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,comment: freezed == comment ? _self.comment : comment // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
