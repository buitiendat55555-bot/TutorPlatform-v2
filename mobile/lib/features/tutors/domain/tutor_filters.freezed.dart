// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'tutor_filters.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;
/// @nodoc
mixin _$TutorFilters {

 String? get q; String? get subjectId; String? get gradeLevelId; int? get minRate; int? get maxRate; double? get minRating;/// Chỉ `online`/`offline` (không lọc theo `both`).
 TeachingMode? get mode; String? get area; TutorSort get sort;
/// Create a copy of TutorFilters
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorFiltersCopyWith<TutorFilters> get copyWith => _$TutorFiltersCopyWithImpl<TutorFilters>(this as TutorFilters, _$identity);



@override
bool operator ==(Object other) {
  final _this = this as TutorFilters;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorFilters&&(identical(other.q, _this.q) || other.q == _this.q)&&(identical(other.subjectId, _this.subjectId) || other.subjectId == _this.subjectId)&&(identical(other.gradeLevelId, _this.gradeLevelId) || other.gradeLevelId == _this.gradeLevelId)&&(identical(other.minRate, _this.minRate) || other.minRate == _this.minRate)&&(identical(other.maxRate, _this.maxRate) || other.maxRate == _this.maxRate)&&(identical(other.minRating, _this.minRating) || other.minRating == _this.minRating)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&(identical(other.area, _this.area) || other.area == _this.area)&&(identical(other.sort, _this.sort) || other.sort == _this.sort));
}


@override
int get hashCode {
  final _this = this as TutorFilters;
  return Object.hash(runtimeType,_this.q,_this.subjectId,_this.gradeLevelId,_this.minRate,_this.maxRate,_this.minRating,_this.mode,_this.area,_this.sort);
}

@override
String toString() {
  final _this = this as TutorFilters;
  return 'TutorFilters(q: ${_this.q}, subjectId: ${_this.subjectId}, gradeLevelId: ${_this.gradeLevelId}, minRate: ${_this.minRate}, maxRate: ${_this.maxRate}, minRating: ${_this.minRating}, mode: ${_this.mode}, area: ${_this.area}, sort: ${_this.sort})';
}


}

/// @nodoc
abstract mixin class $TutorFiltersCopyWith<$Res>  {
  factory $TutorFiltersCopyWith(TutorFilters value, $Res Function(TutorFilters) _then) = _$TutorFiltersCopyWithImpl;
@useResult
$Res call({
 String? q, String? subjectId, String? gradeLevelId, int? minRate, int? maxRate, double? minRating, TeachingMode? mode, String? area, TutorSort sort
});




}
/// @nodoc
class _$TutorFiltersCopyWithImpl<$Res>
    implements $TutorFiltersCopyWith<$Res> {
  _$TutorFiltersCopyWithImpl(this._self, this._then);

  final TutorFilters _self;
  final $Res Function(TutorFilters) _then;

/// Create a copy of TutorFilters
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? q = freezed,Object? subjectId = freezed,Object? gradeLevelId = freezed,Object? minRate = freezed,Object? maxRate = freezed,Object? minRating = freezed,Object? mode = freezed,Object? area = freezed,Object? sort = null,}) {
  return _then(TutorFilters(
q: freezed == q ? _self.q : q // ignore: cast_nullable_to_non_nullable
as String?,subjectId: freezed == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String?,gradeLevelId: freezed == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String?,minRate: freezed == minRate ? _self.minRate : minRate // ignore: cast_nullable_to_non_nullable
as int?,maxRate: freezed == maxRate ? _self.maxRate : maxRate // ignore: cast_nullable_to_non_nullable
as int?,minRating: freezed == minRating ? _self.minRating : minRating // ignore: cast_nullable_to_non_nullable
as double?,mode: freezed == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as TeachingMode?,area: freezed == area ? _self.area : area // ignore: cast_nullable_to_non_nullable
as String?,sort: null == sort ? _self.sort : sort // ignore: cast_nullable_to_non_nullable
as TutorSort,
  ));
}

}


/// Adds pattern-matching-related methods to [TutorFilters].
extension TutorFiltersPatterns on TutorFilters {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorFilters value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorFilters() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorFilters value)  $default,){
final _that = this;
switch (_that) {
case _TutorFilters():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorFilters value)?  $default,){
final _that = this;
switch (_that) {
case _TutorFilters() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String? q,  String? subjectId,  String? gradeLevelId,  int? minRate,  int? maxRate,  double? minRating,  TeachingMode? mode,  String? area,  TutorSort sort)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorFilters() when $default != null:
return $default(_that.q,_that.subjectId,_that.gradeLevelId,_that.minRate,_that.maxRate,_that.minRating,_that.mode,_that.area,_that.sort);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String? q,  String? subjectId,  String? gradeLevelId,  int? minRate,  int? maxRate,  double? minRating,  TeachingMode? mode,  String? area,  TutorSort sort)  $default,) {final _that = this;
switch (_that) {
case _TutorFilters():
return $default(_that.q,_that.subjectId,_that.gradeLevelId,_that.minRate,_that.maxRate,_that.minRating,_that.mode,_that.area,_that.sort);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String? q,  String? subjectId,  String? gradeLevelId,  int? minRate,  int? maxRate,  double? minRating,  TeachingMode? mode,  String? area,  TutorSort sort)?  $default,) {final _that = this;
switch (_that) {
case _TutorFilters() when $default != null:
return $default(_that.q,_that.subjectId,_that.gradeLevelId,_that.minRate,_that.maxRate,_that.minRating,_that.mode,_that.area,_that.sort);case _:
  return null;

}
}

}

/// @nodoc


class _TutorFilters extends TutorFilters {
  const _TutorFilters({this.q, this.subjectId, this.gradeLevelId, this.minRate, this.maxRate, this.minRating, this.mode, this.area, this.sort = TutorSort.rating}): super._();
  

@override final  String? q;
@override final  String? subjectId;
@override final  String? gradeLevelId;
@override final  int? minRate;
@override final  int? maxRate;
@override final  double? minRating;
/// Chỉ `online`/`offline` (không lọc theo `both`).
@override final  TeachingMode? mode;
@override final  String? area;
@override@JsonKey() final  TutorSort sort;

/// Create a copy of TutorFilters
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorFiltersCopyWith<_TutorFilters> get copyWith => __$TutorFiltersCopyWithImpl<_TutorFilters>(this, _$identity);



@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorFilters&&(identical(other.q, q) || other.q == q)&&(identical(other.subjectId, subjectId) || other.subjectId == subjectId)&&(identical(other.gradeLevelId, gradeLevelId) || other.gradeLevelId == gradeLevelId)&&(identical(other.minRate, minRate) || other.minRate == minRate)&&(identical(other.maxRate, maxRate) || other.maxRate == maxRate)&&(identical(other.minRating, minRating) || other.minRating == minRating)&&(identical(other.mode, mode) || other.mode == mode)&&(identical(other.area, area) || other.area == area)&&(identical(other.sort, sort) || other.sort == sort));
}


@override
int get hashCode {
    return Object.hash(runtimeType,q,subjectId,gradeLevelId,minRate,maxRate,minRating,mode,area,sort);
}

@override
String toString() {
    return 'TutorFilters(q: $q, subjectId: $subjectId, gradeLevelId: $gradeLevelId, minRate: $minRate, maxRate: $maxRate, minRating: $minRating, mode: $mode, area: $area, sort: $sort)';
}


}

/// @nodoc
abstract mixin class _$TutorFiltersCopyWith<$Res> implements $TutorFiltersCopyWith<$Res> {
  factory _$TutorFiltersCopyWith(_TutorFilters value, $Res Function(_TutorFilters) _then) = __$TutorFiltersCopyWithImpl;
@override @useResult
$Res call({
 String? q, String? subjectId, String? gradeLevelId, int? minRate, int? maxRate, double? minRating, TeachingMode? mode, String? area, TutorSort sort
});




}
/// @nodoc
class __$TutorFiltersCopyWithImpl<$Res>
    implements _$TutorFiltersCopyWith<$Res> {
  __$TutorFiltersCopyWithImpl(this._self, this._then);

  final _TutorFilters _self;
  final $Res Function(_TutorFilters) _then;

/// Create a copy of TutorFilters
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? q = freezed,Object? subjectId = freezed,Object? gradeLevelId = freezed,Object? minRate = freezed,Object? maxRate = freezed,Object? minRating = freezed,Object? mode = freezed,Object? area = freezed,Object? sort = null,}) {
  return _then(_TutorFilters(
q: freezed == q ? _self.q : q // ignore: cast_nullable_to_non_nullable
as String?,subjectId: freezed == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String?,gradeLevelId: freezed == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String?,minRate: freezed == minRate ? _self.minRate : minRate // ignore: cast_nullable_to_non_nullable
as int?,maxRate: freezed == maxRate ? _self.maxRate : maxRate // ignore: cast_nullable_to_non_nullable
as int?,minRating: freezed == minRating ? _self.minRating : minRating // ignore: cast_nullable_to_non_nullable
as double?,mode: freezed == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as TeachingMode?,area: freezed == area ? _self.area : area // ignore: cast_nullable_to_non_nullable
as String?,sort: null == sort ? _self.sort : sort // ignore: cast_nullable_to_non_nullable
as TutorSort,
  ));
}


}

// dart format on
