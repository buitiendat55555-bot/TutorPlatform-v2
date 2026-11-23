// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'coupon_check.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$CouponCheck {

 bool get valid; String get code; String? get kind;@NullableMoneyConverter() int? get value;@NullableMoneyConverter() int? get discountAmount;@NullableMoneyConverter() int? get finalAmount; String? get reason; String? get message;
/// Create a copy of CouponCheck
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$CouponCheckCopyWith<CouponCheck> get copyWith => _$CouponCheckCopyWithImpl<CouponCheck>(this as CouponCheck, _$identity);

  /// Serializes this CouponCheck to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as CouponCheck;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is CouponCheck&&(identical(other.valid, _this.valid) || other.valid == _this.valid)&&(identical(other.code, _this.code) || other.code == _this.code)&&(identical(other.kind, _this.kind) || other.kind == _this.kind)&&(identical(other.value, _this.value) || other.value == _this.value)&&(identical(other.discountAmount, _this.discountAmount) || other.discountAmount == _this.discountAmount)&&(identical(other.finalAmount, _this.finalAmount) || other.finalAmount == _this.finalAmount)&&(identical(other.reason, _this.reason) || other.reason == _this.reason)&&(identical(other.message, _this.message) || other.message == _this.message));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as CouponCheck;
  return Object.hash(runtimeType,_this.valid,_this.code,_this.kind,_this.value,_this.discountAmount,_this.finalAmount,_this.reason,_this.message);
}

@override
String toString() {
  final _this = this as CouponCheck;
  return 'CouponCheck(valid: ${_this.valid}, code: ${_this.code}, kind: ${_this.kind}, value: ${_this.value}, discountAmount: ${_this.discountAmount}, finalAmount: ${_this.finalAmount}, reason: ${_this.reason}, message: ${_this.message})';
}


}

/// @nodoc
abstract mixin class $CouponCheckCopyWith<$Res>  {
  factory $CouponCheckCopyWith(CouponCheck value, $Res Function(CouponCheck) _then) = _$CouponCheckCopyWithImpl;
@useResult
$Res call({
 bool valid, String code, String? kind,@NullableMoneyConverter() int? value,@NullableMoneyConverter() int? discountAmount,@NullableMoneyConverter() int? finalAmount, String? reason, String? message
});




}
/// @nodoc
class _$CouponCheckCopyWithImpl<$Res>
    implements $CouponCheckCopyWith<$Res> {
  _$CouponCheckCopyWithImpl(this._self, this._then);

  final CouponCheck _self;
  final $Res Function(CouponCheck) _then;

/// Create a copy of CouponCheck
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? valid = null,Object? code = null,Object? kind = freezed,Object? value = freezed,Object? discountAmount = freezed,Object? finalAmount = freezed,Object? reason = freezed,Object? message = freezed,}) {
  return _then(CouponCheck(
valid: null == valid ? _self.valid : valid // ignore: cast_nullable_to_non_nullable
as bool,code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,kind: freezed == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as String?,value: freezed == value ? _self.value : value // ignore: cast_nullable_to_non_nullable
as int?,discountAmount: freezed == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int?,finalAmount: freezed == finalAmount ? _self.finalAmount : finalAmount // ignore: cast_nullable_to_non_nullable
as int?,reason: freezed == reason ? _self.reason : reason // ignore: cast_nullable_to_non_nullable
as String?,message: freezed == message ? _self.message : message // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [CouponCheck].
extension CouponCheckPatterns on CouponCheck {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _CouponCheck value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _CouponCheck() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _CouponCheck value)  $default,){
final _that = this;
switch (_that) {
case _CouponCheck():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _CouponCheck value)?  $default,){
final _that = this;
switch (_that) {
case _CouponCheck() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( bool valid,  String code,  String? kind, @NullableMoneyConverter()  int? value, @NullableMoneyConverter()  int? discountAmount, @NullableMoneyConverter()  int? finalAmount,  String? reason,  String? message)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _CouponCheck() when $default != null:
return $default(_that.valid,_that.code,_that.kind,_that.value,_that.discountAmount,_that.finalAmount,_that.reason,_that.message);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( bool valid,  String code,  String? kind, @NullableMoneyConverter()  int? value, @NullableMoneyConverter()  int? discountAmount, @NullableMoneyConverter()  int? finalAmount,  String? reason,  String? message)  $default,) {final _that = this;
switch (_that) {
case _CouponCheck():
return $default(_that.valid,_that.code,_that.kind,_that.value,_that.discountAmount,_that.finalAmount,_that.reason,_that.message);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( bool valid,  String code,  String? kind, @NullableMoneyConverter()  int? value, @NullableMoneyConverter()  int? discountAmount, @NullableMoneyConverter()  int? finalAmount,  String? reason,  String? message)?  $default,) {final _that = this;
switch (_that) {
case _CouponCheck() when $default != null:
return $default(_that.valid,_that.code,_that.kind,_that.value,_that.discountAmount,_that.finalAmount,_that.reason,_that.message);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _CouponCheck implements CouponCheck {
  const _CouponCheck({required this.valid, this.code = '', this.kind, @NullableMoneyConverter() this.value, @NullableMoneyConverter() this.discountAmount, @NullableMoneyConverter() this.finalAmount, this.reason, this.message});
  factory _CouponCheck.fromJson(Map<String, dynamic> json) => _$CouponCheckFromJson(json);

@override final  bool valid;
@override@JsonKey() final  String code;
@override final  String? kind;
@override@NullableMoneyConverter() final  int? value;
@override@NullableMoneyConverter() final  int? discountAmount;
@override@NullableMoneyConverter() final  int? finalAmount;
@override final  String? reason;
@override final  String? message;

/// Create a copy of CouponCheck
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$CouponCheckCopyWith<_CouponCheck> get copyWith => __$CouponCheckCopyWithImpl<_CouponCheck>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$CouponCheckToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _CouponCheck&&(identical(other.valid, valid) || other.valid == valid)&&(identical(other.code, code) || other.code == code)&&(identical(other.kind, kind) || other.kind == kind)&&(identical(other.value, value) || other.value == value)&&(identical(other.discountAmount, discountAmount) || other.discountAmount == discountAmount)&&(identical(other.finalAmount, finalAmount) || other.finalAmount == finalAmount)&&(identical(other.reason, reason) || other.reason == reason)&&(identical(other.message, message) || other.message == message));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,valid,code,kind,value,discountAmount,finalAmount,reason,message);
}

@override
String toString() {
    return 'CouponCheck(valid: $valid, code: $code, kind: $kind, value: $value, discountAmount: $discountAmount, finalAmount: $finalAmount, reason: $reason, message: $message)';
}


}

/// @nodoc
abstract mixin class _$CouponCheckCopyWith<$Res> implements $CouponCheckCopyWith<$Res> {
  factory _$CouponCheckCopyWith(_CouponCheck value, $Res Function(_CouponCheck) _then) = __$CouponCheckCopyWithImpl;
@override @useResult
$Res call({
 bool valid, String code, String? kind,@NullableMoneyConverter() int? value,@NullableMoneyConverter() int? discountAmount,@NullableMoneyConverter() int? finalAmount, String? reason, String? message
});




}
/// @nodoc
class __$CouponCheckCopyWithImpl<$Res>
    implements _$CouponCheckCopyWith<$Res> {
  __$CouponCheckCopyWithImpl(this._self, this._then);

  final _CouponCheck _self;
  final $Res Function(_CouponCheck) _then;

/// Create a copy of CouponCheck
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? valid = null,Object? code = null,Object? kind = freezed,Object? value = freezed,Object? discountAmount = freezed,Object? finalAmount = freezed,Object? reason = freezed,Object? message = freezed,}) {
  return _then(_CouponCheck(
valid: null == valid ? _self.valid : valid // ignore: cast_nullable_to_non_nullable
as bool,code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,kind: freezed == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as String?,value: freezed == value ? _self.value : value // ignore: cast_nullable_to_non_nullable
as int?,discountAmount: freezed == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int?,finalAmount: freezed == finalAmount ? _self.finalAmount : finalAmount // ignore: cast_nullable_to_non_nullable
as int?,reason: freezed == reason ? _self.reason : reason // ignore: cast_nullable_to_non_nullable
as String?,message: freezed == message ? _self.message : message // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
