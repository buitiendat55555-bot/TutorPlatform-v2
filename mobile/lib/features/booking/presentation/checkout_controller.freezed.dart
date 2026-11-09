// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'checkout_controller.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;
/// @nodoc
mixin _$CheckoutState {

 CheckoutMethod get method; bool get busy; bool get expired; bool get paidWithWallet;/// Backend phát URL thanh toán không an toàn.
 bool get unsafeUrl; Object? get error;
/// Create a copy of CheckoutState
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$CheckoutStateCopyWith<CheckoutState> get copyWith => _$CheckoutStateCopyWithImpl<CheckoutState>(this as CheckoutState, _$identity);



@override
bool operator ==(Object other) {
  final _this = this as CheckoutState;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is CheckoutState&&(identical(other.method, _this.method) || other.method == _this.method)&&(identical(other.busy, _this.busy) || other.busy == _this.busy)&&(identical(other.expired, _this.expired) || other.expired == _this.expired)&&(identical(other.paidWithWallet, _this.paidWithWallet) || other.paidWithWallet == _this.paidWithWallet)&&(identical(other.unsafeUrl, _this.unsafeUrl) || other.unsafeUrl == _this.unsafeUrl)&&const DeepCollectionEquality().equals(other.error, _this.error));
}


@override
int get hashCode {
  final _this = this as CheckoutState;
  return Object.hash(runtimeType,_this.method,_this.busy,_this.expired,_this.paidWithWallet,_this.unsafeUrl,const DeepCollectionEquality().hash(_this.error));
}

@override
String toString() {
  final _this = this as CheckoutState;
  return 'CheckoutState(method: ${_this.method}, busy: ${_this.busy}, expired: ${_this.expired}, paidWithWallet: ${_this.paidWithWallet}, unsafeUrl: ${_this.unsafeUrl}, error: ${_this.error})';
}


}

/// @nodoc
abstract mixin class $CheckoutStateCopyWith<$Res>  {
  factory $CheckoutStateCopyWith(CheckoutState value, $Res Function(CheckoutState) _then) = _$CheckoutStateCopyWithImpl;
@useResult
$Res call({
 CheckoutMethod method, bool busy, bool expired, bool paidWithWallet, bool unsafeUrl, Object? error
});




}
/// @nodoc
class _$CheckoutStateCopyWithImpl<$Res>
    implements $CheckoutStateCopyWith<$Res> {
  _$CheckoutStateCopyWithImpl(this._self, this._then);

  final CheckoutState _self;
  final $Res Function(CheckoutState) _then;

/// Create a copy of CheckoutState
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? method = null,Object? busy = null,Object? expired = null,Object? paidWithWallet = null,Object? unsafeUrl = null,Object? error = freezed,}) {
  return _then(CheckoutState(
method: null == method ? _self.method : method // ignore: cast_nullable_to_non_nullable
as CheckoutMethod,busy: null == busy ? _self.busy : busy // ignore: cast_nullable_to_non_nullable
as bool,expired: null == expired ? _self.expired : expired // ignore: cast_nullable_to_non_nullable
as bool,paidWithWallet: null == paidWithWallet ? _self.paidWithWallet : paidWithWallet // ignore: cast_nullable_to_non_nullable
as bool,unsafeUrl: null == unsafeUrl ? _self.unsafeUrl : unsafeUrl // ignore: cast_nullable_to_non_nullable
as bool,error: freezed == error ? _self.error : error ,
  ));
}

}


/// Adds pattern-matching-related methods to [CheckoutState].
extension CheckoutStatePatterns on CheckoutState {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _CheckoutState value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _CheckoutState() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _CheckoutState value)  $default,){
final _that = this;
switch (_that) {
case _CheckoutState():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _CheckoutState value)?  $default,){
final _that = this;
switch (_that) {
case _CheckoutState() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( CheckoutMethod method,  bool busy,  bool expired,  bool paidWithWallet,  bool unsafeUrl,  Object? error)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _CheckoutState() when $default != null:
return $default(_that.method,_that.busy,_that.expired,_that.paidWithWallet,_that.unsafeUrl,_that.error);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( CheckoutMethod method,  bool busy,  bool expired,  bool paidWithWallet,  bool unsafeUrl,  Object? error)  $default,) {final _that = this;
switch (_that) {
case _CheckoutState():
return $default(_that.method,_that.busy,_that.expired,_that.paidWithWallet,_that.unsafeUrl,_that.error);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( CheckoutMethod method,  bool busy,  bool expired,  bool paidWithWallet,  bool unsafeUrl,  Object? error)?  $default,) {final _that = this;
switch (_that) {
case _CheckoutState() when $default != null:
return $default(_that.method,_that.busy,_that.expired,_that.paidWithWallet,_that.unsafeUrl,_that.error);case _:
  return null;

}
}

}

/// @nodoc


class _CheckoutState implements CheckoutState {
  const _CheckoutState({this.method = CheckoutMethod.vnpay, this.busy = false, this.expired = false, this.paidWithWallet = false, this.unsafeUrl = false, this.error});
  

@override@JsonKey() final  CheckoutMethod method;
@override@JsonKey() final  bool busy;
@override@JsonKey() final  bool expired;
@override@JsonKey() final  bool paidWithWallet;
/// Backend phát URL thanh toán không an toàn.
@override@JsonKey() final  bool unsafeUrl;
@override final  Object? error;

/// Create a copy of CheckoutState
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$CheckoutStateCopyWith<_CheckoutState> get copyWith => __$CheckoutStateCopyWithImpl<_CheckoutState>(this, _$identity);



@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _CheckoutState&&(identical(other.method, method) || other.method == method)&&(identical(other.busy, busy) || other.busy == busy)&&(identical(other.expired, expired) || other.expired == expired)&&(identical(other.paidWithWallet, paidWithWallet) || other.paidWithWallet == paidWithWallet)&&(identical(other.unsafeUrl, unsafeUrl) || other.unsafeUrl == unsafeUrl)&&const DeepCollectionEquality().equals(other.error, error));
}


@override
int get hashCode {
    return Object.hash(runtimeType,method,busy,expired,paidWithWallet,unsafeUrl,const DeepCollectionEquality().hash(error));
}

@override
String toString() {
    return 'CheckoutState(method: $method, busy: $busy, expired: $expired, paidWithWallet: $paidWithWallet, unsafeUrl: $unsafeUrl, error: $error)';
}


}

/// @nodoc
abstract mixin class _$CheckoutStateCopyWith<$Res> implements $CheckoutStateCopyWith<$Res> {
  factory _$CheckoutStateCopyWith(_CheckoutState value, $Res Function(_CheckoutState) _then) = __$CheckoutStateCopyWithImpl;
@override @useResult
$Res call({
 CheckoutMethod method, bool busy, bool expired, bool paidWithWallet, bool unsafeUrl, Object? error
});




}
/// @nodoc
class __$CheckoutStateCopyWithImpl<$Res>
    implements _$CheckoutStateCopyWith<$Res> {
  __$CheckoutStateCopyWithImpl(this._self, this._then);

  final _CheckoutState _self;
  final $Res Function(_CheckoutState) _then;

/// Create a copy of CheckoutState
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? method = null,Object? busy = null,Object? expired = null,Object? paidWithWallet = null,Object? unsafeUrl = null,Object? error = freezed,}) {
  return _then(_CheckoutState(
method: null == method ? _self.method : method // ignore: cast_nullable_to_non_nullable
as CheckoutMethod,busy: null == busy ? _self.busy : busy // ignore: cast_nullable_to_non_nullable
as bool,expired: null == expired ? _self.expired : expired // ignore: cast_nullable_to_non_nullable
as bool,paidWithWallet: null == paidWithWallet ? _self.paidWithWallet : paidWithWallet // ignore: cast_nullable_to_non_nullable
as bool,unsafeUrl: null == unsafeUrl ? _self.unsafeUrl : unsafeUrl // ignore: cast_nullable_to_non_nullable
as bool,error: freezed == error ? _self.error : error ,
  ));
}


}

// dart format on
