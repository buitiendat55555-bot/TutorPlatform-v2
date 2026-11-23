// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'booking_wizard_controller.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;
/// @nodoc
mixin _$WizardState {

 int get step;/// `subjectId:gradeLevelId`.
 String? get subjectKey; BookingMode? get mode; int get durationMinutes;/// 1 = lịch đơn lẻ; ≥ 2 = lặp hằng tuần.
 int get weeks;/// Giờ bắt đầu buổi đầu (UTC).
 DateTime? get startsAt; bool get submitting; Object? get error; bool get slotConflict;/// Mã đang gõ ở ô "Mã giảm giá".
 String get couponInput;/// Kết quả áp mã hợp lệ (đúng với tổng tiền lúc kiểm tra); null = chưa áp.
 CouponCheck? get coupon; bool get couponChecking;/// Lý do mã không dùng được (câu tiếng Việt), hoặc lỗi gọi API.
 String? get couponMessage; Object? get couponError;
/// Create a copy of WizardState
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$WizardStateCopyWith<WizardState> get copyWith => _$WizardStateCopyWithImpl<WizardState>(this as WizardState, _$identity);



@override
bool operator ==(Object other) {
  final _this = this as WizardState;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is WizardState&&(identical(other.step, _this.step) || other.step == _this.step)&&(identical(other.subjectKey, _this.subjectKey) || other.subjectKey == _this.subjectKey)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&(identical(other.durationMinutes, _this.durationMinutes) || other.durationMinutes == _this.durationMinutes)&&(identical(other.weeks, _this.weeks) || other.weeks == _this.weeks)&&(identical(other.startsAt, _this.startsAt) || other.startsAt == _this.startsAt)&&(identical(other.submitting, _this.submitting) || other.submitting == _this.submitting)&&const DeepCollectionEquality().equals(other.error, _this.error)&&(identical(other.slotConflict, _this.slotConflict) || other.slotConflict == _this.slotConflict)&&(identical(other.couponInput, _this.couponInput) || other.couponInput == _this.couponInput)&&(identical(other.coupon, _this.coupon) || other.coupon == _this.coupon)&&(identical(other.couponChecking, _this.couponChecking) || other.couponChecking == _this.couponChecking)&&(identical(other.couponMessage, _this.couponMessage) || other.couponMessage == _this.couponMessage)&&const DeepCollectionEquality().equals(other.couponError, _this.couponError));
}


@override
int get hashCode {
  final _this = this as WizardState;
  return Object.hash(runtimeType,_this.step,_this.subjectKey,_this.mode,_this.durationMinutes,_this.weeks,_this.startsAt,_this.submitting,const DeepCollectionEquality().hash(_this.error),_this.slotConflict,_this.couponInput,_this.coupon,_this.couponChecking,_this.couponMessage,const DeepCollectionEquality().hash(_this.couponError));
}

@override
String toString() {
  final _this = this as WizardState;
  return 'WizardState(step: ${_this.step}, subjectKey: ${_this.subjectKey}, mode: ${_this.mode}, durationMinutes: ${_this.durationMinutes}, weeks: ${_this.weeks}, startsAt: ${_this.startsAt}, submitting: ${_this.submitting}, error: ${_this.error}, slotConflict: ${_this.slotConflict}, couponInput: ${_this.couponInput}, coupon: ${_this.coupon}, couponChecking: ${_this.couponChecking}, couponMessage: ${_this.couponMessage}, couponError: ${_this.couponError})';
}


}

/// @nodoc
abstract mixin class $WizardStateCopyWith<$Res>  {
  factory $WizardStateCopyWith(WizardState value, $Res Function(WizardState) _then) = _$WizardStateCopyWithImpl;
@useResult
$Res call({
 int step, String? subjectKey, BookingMode? mode, int durationMinutes, int weeks, DateTime? startsAt, bool submitting, Object? error, bool slotConflict, String couponInput, CouponCheck? coupon, bool couponChecking, String? couponMessage, Object? couponError
});


$CouponCheckCopyWith<$Res>? get coupon;

}
/// @nodoc
class _$WizardStateCopyWithImpl<$Res>
    implements $WizardStateCopyWith<$Res> {
  _$WizardStateCopyWithImpl(this._self, this._then);

  final WizardState _self;
  final $Res Function(WizardState) _then;

/// Create a copy of WizardState
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? step = null,Object? subjectKey = freezed,Object? mode = freezed,Object? durationMinutes = null,Object? weeks = null,Object? startsAt = freezed,Object? submitting = null,Object? error = freezed,Object? slotConflict = null,Object? couponInput = null,Object? coupon = freezed,Object? couponChecking = null,Object? couponMessage = freezed,Object? couponError = freezed,}) {
  return _then(WizardState(
step: null == step ? _self.step : step // ignore: cast_nullable_to_non_nullable
as int,subjectKey: freezed == subjectKey ? _self.subjectKey : subjectKey // ignore: cast_nullable_to_non_nullable
as String?,mode: freezed == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as BookingMode?,durationMinutes: null == durationMinutes ? _self.durationMinutes : durationMinutes // ignore: cast_nullable_to_non_nullable
as int,weeks: null == weeks ? _self.weeks : weeks // ignore: cast_nullable_to_non_nullable
as int,startsAt: freezed == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,submitting: null == submitting ? _self.submitting : submitting // ignore: cast_nullable_to_non_nullable
as bool,error: freezed == error ? _self.error : error ,slotConflict: null == slotConflict ? _self.slotConflict : slotConflict // ignore: cast_nullable_to_non_nullable
as bool,couponInput: null == couponInput ? _self.couponInput : couponInput // ignore: cast_nullable_to_non_nullable
as String,coupon: freezed == coupon ? _self.coupon : coupon // ignore: cast_nullable_to_non_nullable
as CouponCheck?,couponChecking: null == couponChecking ? _self.couponChecking : couponChecking // ignore: cast_nullable_to_non_nullable
as bool,couponMessage: freezed == couponMessage ? _self.couponMessage : couponMessage // ignore: cast_nullable_to_non_nullable
as String?,couponError: freezed == couponError ? _self.couponError : couponError ,
  ));
}
/// Create a copy of WizardState
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$CouponCheckCopyWith<$Res>? get coupon {
    if (_self.coupon == null) {
    return null;
  }

  return $CouponCheckCopyWith<$Res>(_self.coupon!, (value) {
    return _then(_self.copyWith(coupon: value));
  });
}
}


/// Adds pattern-matching-related methods to [WizardState].
extension WizardStatePatterns on WizardState {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _WizardState value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _WizardState() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _WizardState value)  $default,){
final _that = this;
switch (_that) {
case _WizardState():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _WizardState value)?  $default,){
final _that = this;
switch (_that) {
case _WizardState() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int step,  String? subjectKey,  BookingMode? mode,  int durationMinutes,  int weeks,  DateTime? startsAt,  bool submitting,  Object? error,  bool slotConflict,  String couponInput,  CouponCheck? coupon,  bool couponChecking,  String? couponMessage,  Object? couponError)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _WizardState() when $default != null:
return $default(_that.step,_that.subjectKey,_that.mode,_that.durationMinutes,_that.weeks,_that.startsAt,_that.submitting,_that.error,_that.slotConflict,_that.couponInput,_that.coupon,_that.couponChecking,_that.couponMessage,_that.couponError);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int step,  String? subjectKey,  BookingMode? mode,  int durationMinutes,  int weeks,  DateTime? startsAt,  bool submitting,  Object? error,  bool slotConflict,  String couponInput,  CouponCheck? coupon,  bool couponChecking,  String? couponMessage,  Object? couponError)  $default,) {final _that = this;
switch (_that) {
case _WizardState():
return $default(_that.step,_that.subjectKey,_that.mode,_that.durationMinutes,_that.weeks,_that.startsAt,_that.submitting,_that.error,_that.slotConflict,_that.couponInput,_that.coupon,_that.couponChecking,_that.couponMessage,_that.couponError);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int step,  String? subjectKey,  BookingMode? mode,  int durationMinutes,  int weeks,  DateTime? startsAt,  bool submitting,  Object? error,  bool slotConflict,  String couponInput,  CouponCheck? coupon,  bool couponChecking,  String? couponMessage,  Object? couponError)?  $default,) {final _that = this;
switch (_that) {
case _WizardState() when $default != null:
return $default(_that.step,_that.subjectKey,_that.mode,_that.durationMinutes,_that.weeks,_that.startsAt,_that.submitting,_that.error,_that.slotConflict,_that.couponInput,_that.coupon,_that.couponChecking,_that.couponMessage,_that.couponError);case _:
  return null;

}
}

}

/// @nodoc


class _WizardState extends WizardState {
  const _WizardState({this.step = 1, this.subjectKey, this.mode, this.durationMinutes = 90, this.weeks = 1, this.startsAt, this.submitting = false, this.error, this.slotConflict = false, this.couponInput = '', this.coupon, this.couponChecking = false, this.couponMessage, this.couponError}): super._();
  

@override@JsonKey() final  int step;
/// `subjectId:gradeLevelId`.
@override final  String? subjectKey;
@override final  BookingMode? mode;
@override@JsonKey() final  int durationMinutes;
/// 1 = lịch đơn lẻ; ≥ 2 = lặp hằng tuần.
@override@JsonKey() final  int weeks;
/// Giờ bắt đầu buổi đầu (UTC).
@override final  DateTime? startsAt;
@override@JsonKey() final  bool submitting;
@override final  Object? error;
@override@JsonKey() final  bool slotConflict;
/// Mã đang gõ ở ô "Mã giảm giá".
@override@JsonKey() final  String couponInput;
/// Kết quả áp mã hợp lệ (đúng với tổng tiền lúc kiểm tra); null = chưa áp.
@override final  CouponCheck? coupon;
@override@JsonKey() final  bool couponChecking;
/// Lý do mã không dùng được (câu tiếng Việt), hoặc lỗi gọi API.
@override final  String? couponMessage;
@override final  Object? couponError;

/// Create a copy of WizardState
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$WizardStateCopyWith<_WizardState> get copyWith => __$WizardStateCopyWithImpl<_WizardState>(this, _$identity);



@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _WizardState&&(identical(other.step, step) || other.step == step)&&(identical(other.subjectKey, subjectKey) || other.subjectKey == subjectKey)&&(identical(other.mode, mode) || other.mode == mode)&&(identical(other.durationMinutes, durationMinutes) || other.durationMinutes == durationMinutes)&&(identical(other.weeks, weeks) || other.weeks == weeks)&&(identical(other.startsAt, startsAt) || other.startsAt == startsAt)&&(identical(other.submitting, submitting) || other.submitting == submitting)&&const DeepCollectionEquality().equals(other.error, error)&&(identical(other.slotConflict, slotConflict) || other.slotConflict == slotConflict)&&(identical(other.couponInput, couponInput) || other.couponInput == couponInput)&&(identical(other.coupon, coupon) || other.coupon == coupon)&&(identical(other.couponChecking, couponChecking) || other.couponChecking == couponChecking)&&(identical(other.couponMessage, couponMessage) || other.couponMessage == couponMessage)&&const DeepCollectionEquality().equals(other.couponError, couponError));
}


@override
int get hashCode {
    return Object.hash(runtimeType,step,subjectKey,mode,durationMinutes,weeks,startsAt,submitting,const DeepCollectionEquality().hash(error),slotConflict,couponInput,coupon,couponChecking,couponMessage,const DeepCollectionEquality().hash(couponError));
}

@override
String toString() {
    return 'WizardState(step: $step, subjectKey: $subjectKey, mode: $mode, durationMinutes: $durationMinutes, weeks: $weeks, startsAt: $startsAt, submitting: $submitting, error: $error, slotConflict: $slotConflict, couponInput: $couponInput, coupon: $coupon, couponChecking: $couponChecking, couponMessage: $couponMessage, couponError: $couponError)';
}


}

/// @nodoc
abstract mixin class _$WizardStateCopyWith<$Res> implements $WizardStateCopyWith<$Res> {
  factory _$WizardStateCopyWith(_WizardState value, $Res Function(_WizardState) _then) = __$WizardStateCopyWithImpl;
@override @useResult
$Res call({
 int step, String? subjectKey, BookingMode? mode, int durationMinutes, int weeks, DateTime? startsAt, bool submitting, Object? error, bool slotConflict, String couponInput, CouponCheck? coupon, bool couponChecking, String? couponMessage, Object? couponError
});


@override $CouponCheckCopyWith<$Res>? get coupon;

}
/// @nodoc
class __$WizardStateCopyWithImpl<$Res>
    implements _$WizardStateCopyWith<$Res> {
  __$WizardStateCopyWithImpl(this._self, this._then);

  final _WizardState _self;
  final $Res Function(_WizardState) _then;

/// Create a copy of WizardState
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? step = null,Object? subjectKey = freezed,Object? mode = freezed,Object? durationMinutes = null,Object? weeks = null,Object? startsAt = freezed,Object? submitting = null,Object? error = freezed,Object? slotConflict = null,Object? couponInput = null,Object? coupon = freezed,Object? couponChecking = null,Object? couponMessage = freezed,Object? couponError = freezed,}) {
  return _then(_WizardState(
step: null == step ? _self.step : step // ignore: cast_nullable_to_non_nullable
as int,subjectKey: freezed == subjectKey ? _self.subjectKey : subjectKey // ignore: cast_nullable_to_non_nullable
as String?,mode: freezed == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as BookingMode?,durationMinutes: null == durationMinutes ? _self.durationMinutes : durationMinutes // ignore: cast_nullable_to_non_nullable
as int,weeks: null == weeks ? _self.weeks : weeks // ignore: cast_nullable_to_non_nullable
as int,startsAt: freezed == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,submitting: null == submitting ? _self.submitting : submitting // ignore: cast_nullable_to_non_nullable
as bool,error: freezed == error ? _self.error : error ,slotConflict: null == slotConflict ? _self.slotConflict : slotConflict // ignore: cast_nullable_to_non_nullable
as bool,couponInput: null == couponInput ? _self.couponInput : couponInput // ignore: cast_nullable_to_non_nullable
as String,coupon: freezed == coupon ? _self.coupon : coupon // ignore: cast_nullable_to_non_nullable
as CouponCheck?,couponChecking: null == couponChecking ? _self.couponChecking : couponChecking // ignore: cast_nullable_to_non_nullable
as bool,couponMessage: freezed == couponMessage ? _self.couponMessage : couponMessage // ignore: cast_nullable_to_non_nullable
as String?,couponError: freezed == couponError ? _self.couponError : couponError ,
  ));
}

/// Create a copy of WizardState
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$CouponCheckCopyWith<$Res>? get coupon {
    if (_self.coupon == null) {
    return null;
  }

  return $CouponCheckCopyWith<$Res>(_self.coupon!, (value) {
    return _then(_self.copyWith(coupon: value));
  });
}
}

// dart format on
