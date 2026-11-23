// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'create_booking.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$CreateBooking {

 String get tutorId; String get subjectId; String get gradeLevelId; String get mode; DateTime get startsAt; int get durationMinutes; int? get weeks; String? get couponCode;
/// Create a copy of CreateBooking
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$CreateBookingCopyWith<CreateBooking> get copyWith => _$CreateBookingCopyWithImpl<CreateBooking>(this as CreateBooking, _$identity);

  /// Serializes this CreateBooking to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as CreateBooking;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is CreateBooking&&(identical(other.tutorId, _this.tutorId) || other.tutorId == _this.tutorId)&&(identical(other.subjectId, _this.subjectId) || other.subjectId == _this.subjectId)&&(identical(other.gradeLevelId, _this.gradeLevelId) || other.gradeLevelId == _this.gradeLevelId)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&(identical(other.startsAt, _this.startsAt) || other.startsAt == _this.startsAt)&&(identical(other.durationMinutes, _this.durationMinutes) || other.durationMinutes == _this.durationMinutes)&&(identical(other.weeks, _this.weeks) || other.weeks == _this.weeks)&&(identical(other.couponCode, _this.couponCode) || other.couponCode == _this.couponCode));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as CreateBooking;
  return Object.hash(runtimeType,_this.tutorId,_this.subjectId,_this.gradeLevelId,_this.mode,_this.startsAt,_this.durationMinutes,_this.weeks,_this.couponCode);
}

@override
String toString() {
  final _this = this as CreateBooking;
  return 'CreateBooking(tutorId: ${_this.tutorId}, subjectId: ${_this.subjectId}, gradeLevelId: ${_this.gradeLevelId}, mode: ${_this.mode}, startsAt: ${_this.startsAt}, durationMinutes: ${_this.durationMinutes}, weeks: ${_this.weeks}, couponCode: ${_this.couponCode})';
}


}

/// @nodoc
abstract mixin class $CreateBookingCopyWith<$Res>  {
  factory $CreateBookingCopyWith(CreateBooking value, $Res Function(CreateBooking) _then) = _$CreateBookingCopyWithImpl;
@useResult
$Res call({
 String tutorId, String subjectId, String gradeLevelId, String mode, DateTime startsAt, int durationMinutes, int? weeks, String? couponCode
});




}
/// @nodoc
class _$CreateBookingCopyWithImpl<$Res>
    implements $CreateBookingCopyWith<$Res> {
  _$CreateBookingCopyWithImpl(this._self, this._then);

  final CreateBooking _self;
  final $Res Function(CreateBooking) _then;

/// Create a copy of CreateBooking
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? tutorId = null,Object? subjectId = null,Object? gradeLevelId = null,Object? mode = null,Object? startsAt = null,Object? durationMinutes = null,Object? weeks = freezed,Object? couponCode = freezed,}) {
  return _then(CreateBooking(
tutorId: null == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String,subjectId: null == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String,gradeLevelId: null == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as String,startsAt: null == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime,durationMinutes: null == durationMinutes ? _self.durationMinutes : durationMinutes // ignore: cast_nullable_to_non_nullable
as int,weeks: freezed == weeks ? _self.weeks : weeks // ignore: cast_nullable_to_non_nullable
as int?,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [CreateBooking].
extension CreateBookingPatterns on CreateBooking {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _CreateBooking value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _CreateBooking() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _CreateBooking value)  $default,){
final _that = this;
switch (_that) {
case _CreateBooking():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _CreateBooking value)?  $default,){
final _that = this;
switch (_that) {
case _CreateBooking() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String tutorId,  String subjectId,  String gradeLevelId,  String mode,  DateTime startsAt,  int durationMinutes,  int? weeks,  String? couponCode)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _CreateBooking() when $default != null:
return $default(_that.tutorId,_that.subjectId,_that.gradeLevelId,_that.mode,_that.startsAt,_that.durationMinutes,_that.weeks,_that.couponCode);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String tutorId,  String subjectId,  String gradeLevelId,  String mode,  DateTime startsAt,  int durationMinutes,  int? weeks,  String? couponCode)  $default,) {final _that = this;
switch (_that) {
case _CreateBooking():
return $default(_that.tutorId,_that.subjectId,_that.gradeLevelId,_that.mode,_that.startsAt,_that.durationMinutes,_that.weeks,_that.couponCode);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String tutorId,  String subjectId,  String gradeLevelId,  String mode,  DateTime startsAt,  int durationMinutes,  int? weeks,  String? couponCode)?  $default,) {final _that = this;
switch (_that) {
case _CreateBooking() when $default != null:
return $default(_that.tutorId,_that.subjectId,_that.gradeLevelId,_that.mode,_that.startsAt,_that.durationMinutes,_that.weeks,_that.couponCode);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _CreateBooking implements CreateBooking {
  const _CreateBooking({required this.tutorId, required this.subjectId, required this.gradeLevelId, required this.mode, required this.startsAt, required this.durationMinutes, this.weeks, this.couponCode});
  factory _CreateBooking.fromJson(Map<String, dynamic> json) => _$CreateBookingFromJson(json);

@override final  String tutorId;
@override final  String subjectId;
@override final  String gradeLevelId;
@override final  String mode;
@override final  DateTime startsAt;
@override final  int durationMinutes;
@override final  int? weeks;
@override final  String? couponCode;

/// Create a copy of CreateBooking
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$CreateBookingCopyWith<_CreateBooking> get copyWith => __$CreateBookingCopyWithImpl<_CreateBooking>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$CreateBookingToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _CreateBooking&&(identical(other.tutorId, tutorId) || other.tutorId == tutorId)&&(identical(other.subjectId, subjectId) || other.subjectId == subjectId)&&(identical(other.gradeLevelId, gradeLevelId) || other.gradeLevelId == gradeLevelId)&&(identical(other.mode, mode) || other.mode == mode)&&(identical(other.startsAt, startsAt) || other.startsAt == startsAt)&&(identical(other.durationMinutes, durationMinutes) || other.durationMinutes == durationMinutes)&&(identical(other.weeks, weeks) || other.weeks == weeks)&&(identical(other.couponCode, couponCode) || other.couponCode == couponCode));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,tutorId,subjectId,gradeLevelId,mode,startsAt,durationMinutes,weeks,couponCode);
}

@override
String toString() {
    return 'CreateBooking(tutorId: $tutorId, subjectId: $subjectId, gradeLevelId: $gradeLevelId, mode: $mode, startsAt: $startsAt, durationMinutes: $durationMinutes, weeks: $weeks, couponCode: $couponCode)';
}


}

/// @nodoc
abstract mixin class _$CreateBookingCopyWith<$Res> implements $CreateBookingCopyWith<$Res> {
  factory _$CreateBookingCopyWith(_CreateBooking value, $Res Function(_CreateBooking) _then) = __$CreateBookingCopyWithImpl;
@override @useResult
$Res call({
 String tutorId, String subjectId, String gradeLevelId, String mode, DateTime startsAt, int durationMinutes, int? weeks, String? couponCode
});




}
/// @nodoc
class __$CreateBookingCopyWithImpl<$Res>
    implements _$CreateBookingCopyWith<$Res> {
  __$CreateBookingCopyWithImpl(this._self, this._then);

  final _CreateBooking _self;
  final $Res Function(_CreateBooking) _then;

/// Create a copy of CreateBooking
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? tutorId = null,Object? subjectId = null,Object? gradeLevelId = null,Object? mode = null,Object? startsAt = null,Object? durationMinutes = null,Object? weeks = freezed,Object? couponCode = freezed,}) {
  return _then(_CreateBooking(
tutorId: null == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String,subjectId: null == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String,gradeLevelId: null == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as String,startsAt: null == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime,durationMinutes: null == durationMinutes ? _self.durationMinutes : durationMinutes // ignore: cast_nullable_to_non_nullable
as int,weeks: freezed == weeks ? _self.weeks : weeks // ignore: cast_nullable_to_non_nullable
as int?,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
