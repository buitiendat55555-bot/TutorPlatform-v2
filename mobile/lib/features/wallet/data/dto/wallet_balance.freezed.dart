// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'wallet_balance.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$WalletBalance {

@MoneyConverter() int get available;@MoneyConverter() int get escrow;@MoneyConverter() int get withdrawalHold;
/// Create a copy of WalletBalance
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$WalletBalanceCopyWith<WalletBalance> get copyWith => _$WalletBalanceCopyWithImpl<WalletBalance>(this as WalletBalance, _$identity);

  /// Serializes this WalletBalance to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as WalletBalance;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is WalletBalance&&(identical(other.available, _this.available) || other.available == _this.available)&&(identical(other.escrow, _this.escrow) || other.escrow == _this.escrow)&&(identical(other.withdrawalHold, _this.withdrawalHold) || other.withdrawalHold == _this.withdrawalHold));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as WalletBalance;
  return Object.hash(runtimeType,_this.available,_this.escrow,_this.withdrawalHold);
}

@override
String toString() {
  final _this = this as WalletBalance;
  return 'WalletBalance(available: ${_this.available}, escrow: ${_this.escrow}, withdrawalHold: ${_this.withdrawalHold})';
}


}

/// @nodoc
abstract mixin class $WalletBalanceCopyWith<$Res>  {
  factory $WalletBalanceCopyWith(WalletBalance value, $Res Function(WalletBalance) _then) = _$WalletBalanceCopyWithImpl;
@useResult
$Res call({
@MoneyConverter() int available,@MoneyConverter() int escrow,@MoneyConverter() int withdrawalHold
});




}
/// @nodoc
class _$WalletBalanceCopyWithImpl<$Res>
    implements $WalletBalanceCopyWith<$Res> {
  _$WalletBalanceCopyWithImpl(this._self, this._then);

  final WalletBalance _self;
  final $Res Function(WalletBalance) _then;

/// Create a copy of WalletBalance
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? available = null,Object? escrow = null,Object? withdrawalHold = null,}) {
  return _then(WalletBalance(
available: null == available ? _self.available : available // ignore: cast_nullable_to_non_nullable
as int,escrow: null == escrow ? _self.escrow : escrow // ignore: cast_nullable_to_non_nullable
as int,withdrawalHold: null == withdrawalHold ? _self.withdrawalHold : withdrawalHold // ignore: cast_nullable_to_non_nullable
as int,
  ));
}

}


/// Adds pattern-matching-related methods to [WalletBalance].
extension WalletBalancePatterns on WalletBalance {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _WalletBalance value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _WalletBalance() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _WalletBalance value)  $default,){
final _that = this;
switch (_that) {
case _WalletBalance():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _WalletBalance value)?  $default,){
final _that = this;
switch (_that) {
case _WalletBalance() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function(@MoneyConverter()  int available, @MoneyConverter()  int escrow, @MoneyConverter()  int withdrawalHold)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _WalletBalance() when $default != null:
return $default(_that.available,_that.escrow,_that.withdrawalHold);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function(@MoneyConverter()  int available, @MoneyConverter()  int escrow, @MoneyConverter()  int withdrawalHold)  $default,) {final _that = this;
switch (_that) {
case _WalletBalance():
return $default(_that.available,_that.escrow,_that.withdrawalHold);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function(@MoneyConverter()  int available, @MoneyConverter()  int escrow, @MoneyConverter()  int withdrawalHold)?  $default,) {final _that = this;
switch (_that) {
case _WalletBalance() when $default != null:
return $default(_that.available,_that.escrow,_that.withdrawalHold);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _WalletBalance implements WalletBalance {
  const _WalletBalance({@MoneyConverter() required this.available, @MoneyConverter() required this.escrow, @MoneyConverter() required this.withdrawalHold});
  factory _WalletBalance.fromJson(Map<String, dynamic> json) => _$WalletBalanceFromJson(json);

@override@MoneyConverter() final  int available;
@override@MoneyConverter() final  int escrow;
@override@MoneyConverter() final  int withdrawalHold;

/// Create a copy of WalletBalance
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$WalletBalanceCopyWith<_WalletBalance> get copyWith => __$WalletBalanceCopyWithImpl<_WalletBalance>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$WalletBalanceToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _WalletBalance&&(identical(other.available, available) || other.available == available)&&(identical(other.escrow, escrow) || other.escrow == escrow)&&(identical(other.withdrawalHold, withdrawalHold) || other.withdrawalHold == withdrawalHold));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,available,escrow,withdrawalHold);
}

@override
String toString() {
    return 'WalletBalance(available: $available, escrow: $escrow, withdrawalHold: $withdrawalHold)';
}


}

/// @nodoc
abstract mixin class _$WalletBalanceCopyWith<$Res> implements $WalletBalanceCopyWith<$Res> {
  factory _$WalletBalanceCopyWith(_WalletBalance value, $Res Function(_WalletBalance) _then) = __$WalletBalanceCopyWithImpl;
@override @useResult
$Res call({
@MoneyConverter() int available,@MoneyConverter() int escrow,@MoneyConverter() int withdrawalHold
});




}
/// @nodoc
class __$WalletBalanceCopyWithImpl<$Res>
    implements _$WalletBalanceCopyWith<$Res> {
  __$WalletBalanceCopyWithImpl(this._self, this._then);

  final _WalletBalance _self;
  final $Res Function(_WalletBalance) _then;

/// Create a copy of WalletBalance
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? available = null,Object? escrow = null,Object? withdrawalHold = null,}) {
  return _then(_WalletBalance(
available: null == available ? _self.available : available // ignore: cast_nullable_to_non_nullable
as int,escrow: null == escrow ? _self.escrow : escrow // ignore: cast_nullable_to_non_nullable
as int,withdrawalHold: null == withdrawalHold ? _self.withdrawalHold : withdrawalHold // ignore: cast_nullable_to_non_nullable
as int,
  ));
}


}

// dart format on
