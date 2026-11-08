// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'busy_slot.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$BusySlot {

 DateTime get startsAt; DateTime get endsAt;
/// Create a copy of BusySlot
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BusySlotCopyWith<BusySlot> get copyWith => _$BusySlotCopyWithImpl<BusySlot>(this as BusySlot, _$identity);

  /// Serializes this BusySlot to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as BusySlot;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is BusySlot&&(identical(other.startsAt, _this.startsAt) || other.startsAt == _this.startsAt)&&(identical(other.endsAt, _this.endsAt) || other.endsAt == _this.endsAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as BusySlot;
  return Object.hash(runtimeType,_this.startsAt,_this.endsAt);
}

@override
String toString() {
  final _this = this as BusySlot;
  return 'BusySlot(startsAt: ${_this.startsAt}, endsAt: ${_this.endsAt})';
}


}

/// @nodoc
abstract mixin class $BusySlotCopyWith<$Res>  {
  factory $BusySlotCopyWith(BusySlot value, $Res Function(BusySlot) _then) = _$BusySlotCopyWithImpl;
@useResult
$Res call({
 DateTime startsAt, DateTime endsAt
});




}
/// @nodoc
class _$BusySlotCopyWithImpl<$Res>
    implements $BusySlotCopyWith<$Res> {
  _$BusySlotCopyWithImpl(this._self, this._then);

  final BusySlot _self;
  final $Res Function(BusySlot) _then;

/// Create a copy of BusySlot
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? startsAt = null,Object? endsAt = null,}) {
  return _then(BusySlot(
startsAt: null == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime,endsAt: null == endsAt ? _self.endsAt : endsAt // ignore: cast_nullable_to_non_nullable
as DateTime,
  ));
}

}


/// Adds pattern-matching-related methods to [BusySlot].
extension BusySlotPatterns on BusySlot {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _BusySlot value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _BusySlot() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _BusySlot value)  $default,){
final _that = this;
switch (_that) {
case _BusySlot():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _BusySlot value)?  $default,){
final _that = this;
switch (_that) {
case _BusySlot() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( DateTime startsAt,  DateTime endsAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _BusySlot() when $default != null:
return $default(_that.startsAt,_that.endsAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( DateTime startsAt,  DateTime endsAt)  $default,) {final _that = this;
switch (_that) {
case _BusySlot():
return $default(_that.startsAt,_that.endsAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( DateTime startsAt,  DateTime endsAt)?  $default,) {final _that = this;
switch (_that) {
case _BusySlot() when $default != null:
return $default(_that.startsAt,_that.endsAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _BusySlot implements BusySlot {
  const _BusySlot({required this.startsAt, required this.endsAt});
  factory _BusySlot.fromJson(Map<String, dynamic> json) => _$BusySlotFromJson(json);

@override final  DateTime startsAt;
@override final  DateTime endsAt;

/// Create a copy of BusySlot
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BusySlotCopyWith<_BusySlot> get copyWith => __$BusySlotCopyWithImpl<_BusySlot>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BusySlotToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _BusySlot&&(identical(other.startsAt, startsAt) || other.startsAt == startsAt)&&(identical(other.endsAt, endsAt) || other.endsAt == endsAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,startsAt,endsAt);
}

@override
String toString() {
    return 'BusySlot(startsAt: $startsAt, endsAt: $endsAt)';
}


}

/// @nodoc
abstract mixin class _$BusySlotCopyWith<$Res> implements $BusySlotCopyWith<$Res> {
  factory _$BusySlotCopyWith(_BusySlot value, $Res Function(_BusySlot) _then) = __$BusySlotCopyWithImpl;
@override @useResult
$Res call({
 DateTime startsAt, DateTime endsAt
});




}
/// @nodoc
class __$BusySlotCopyWithImpl<$Res>
    implements _$BusySlotCopyWith<$Res> {
  __$BusySlotCopyWithImpl(this._self, this._then);

  final _BusySlot _self;
  final $Res Function(_BusySlot) _then;

/// Create a copy of BusySlot
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? startsAt = null,Object? endsAt = null,}) {
  return _then(_BusySlot(
startsAt: null == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime,endsAt: null == endsAt ? _self.endsAt : endsAt // ignore: cast_nullable_to_non_nullable
as DateTime,
  ));
}


}

// dart format on
