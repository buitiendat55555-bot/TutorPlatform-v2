// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'public_config.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$PublicConfig {

 int get paymentTimeoutMinutes; int get freeCancellationHours; int get disputeWindowHours; int get classroomJoinBeforeMinutes; int get classroomJoinAfterMinutes; String get timeZone; int get minLeadTimeHours; int get maxAdvanceDays;
/// Create a copy of PublicConfig
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$PublicConfigCopyWith<PublicConfig> get copyWith => _$PublicConfigCopyWithImpl<PublicConfig>(this as PublicConfig, _$identity);

  /// Serializes this PublicConfig to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as PublicConfig;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is PublicConfig&&(identical(other.paymentTimeoutMinutes, _this.paymentTimeoutMinutes) || other.paymentTimeoutMinutes == _this.paymentTimeoutMinutes)&&(identical(other.freeCancellationHours, _this.freeCancellationHours) || other.freeCancellationHours == _this.freeCancellationHours)&&(identical(other.disputeWindowHours, _this.disputeWindowHours) || other.disputeWindowHours == _this.disputeWindowHours)&&(identical(other.classroomJoinBeforeMinutes, _this.classroomJoinBeforeMinutes) || other.classroomJoinBeforeMinutes == _this.classroomJoinBeforeMinutes)&&(identical(other.classroomJoinAfterMinutes, _this.classroomJoinAfterMinutes) || other.classroomJoinAfterMinutes == _this.classroomJoinAfterMinutes)&&(identical(other.timeZone, _this.timeZone) || other.timeZone == _this.timeZone)&&(identical(other.minLeadTimeHours, _this.minLeadTimeHours) || other.minLeadTimeHours == _this.minLeadTimeHours)&&(identical(other.maxAdvanceDays, _this.maxAdvanceDays) || other.maxAdvanceDays == _this.maxAdvanceDays));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as PublicConfig;
  return Object.hash(runtimeType,_this.paymentTimeoutMinutes,_this.freeCancellationHours,_this.disputeWindowHours,_this.classroomJoinBeforeMinutes,_this.classroomJoinAfterMinutes,_this.timeZone,_this.minLeadTimeHours,_this.maxAdvanceDays);
}

@override
String toString() {
  final _this = this as PublicConfig;
  return 'PublicConfig(paymentTimeoutMinutes: ${_this.paymentTimeoutMinutes}, freeCancellationHours: ${_this.freeCancellationHours}, disputeWindowHours: ${_this.disputeWindowHours}, classroomJoinBeforeMinutes: ${_this.classroomJoinBeforeMinutes}, classroomJoinAfterMinutes: ${_this.classroomJoinAfterMinutes}, timeZone: ${_this.timeZone}, minLeadTimeHours: ${_this.minLeadTimeHours}, maxAdvanceDays: ${_this.maxAdvanceDays})';
}


}

/// @nodoc
abstract mixin class $PublicConfigCopyWith<$Res>  {
  factory $PublicConfigCopyWith(PublicConfig value, $Res Function(PublicConfig) _then) = _$PublicConfigCopyWithImpl;
@useResult
$Res call({
 int paymentTimeoutMinutes, int freeCancellationHours, int disputeWindowHours, int classroomJoinBeforeMinutes, int classroomJoinAfterMinutes, String timeZone, int minLeadTimeHours, int maxAdvanceDays
});




}
/// @nodoc
class _$PublicConfigCopyWithImpl<$Res>
    implements $PublicConfigCopyWith<$Res> {
  _$PublicConfigCopyWithImpl(this._self, this._then);

  final PublicConfig _self;
  final $Res Function(PublicConfig) _then;

/// Create a copy of PublicConfig
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? paymentTimeoutMinutes = null,Object? freeCancellationHours = null,Object? disputeWindowHours = null,Object? classroomJoinBeforeMinutes = null,Object? classroomJoinAfterMinutes = null,Object? timeZone = null,Object? minLeadTimeHours = null,Object? maxAdvanceDays = null,}) {
  return _then(PublicConfig(
paymentTimeoutMinutes: null == paymentTimeoutMinutes ? _self.paymentTimeoutMinutes : paymentTimeoutMinutes // ignore: cast_nullable_to_non_nullable
as int,freeCancellationHours: null == freeCancellationHours ? _self.freeCancellationHours : freeCancellationHours // ignore: cast_nullable_to_non_nullable
as int,disputeWindowHours: null == disputeWindowHours ? _self.disputeWindowHours : disputeWindowHours // ignore: cast_nullable_to_non_nullable
as int,classroomJoinBeforeMinutes: null == classroomJoinBeforeMinutes ? _self.classroomJoinBeforeMinutes : classroomJoinBeforeMinutes // ignore: cast_nullable_to_non_nullable
as int,classroomJoinAfterMinutes: null == classroomJoinAfterMinutes ? _self.classroomJoinAfterMinutes : classroomJoinAfterMinutes // ignore: cast_nullable_to_non_nullable
as int,timeZone: null == timeZone ? _self.timeZone : timeZone // ignore: cast_nullable_to_non_nullable
as String,minLeadTimeHours: null == minLeadTimeHours ? _self.minLeadTimeHours : minLeadTimeHours // ignore: cast_nullable_to_non_nullable
as int,maxAdvanceDays: null == maxAdvanceDays ? _self.maxAdvanceDays : maxAdvanceDays // ignore: cast_nullable_to_non_nullable
as int,
  ));
}

}


/// Adds pattern-matching-related methods to [PublicConfig].
extension PublicConfigPatterns on PublicConfig {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _PublicConfig value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _PublicConfig() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _PublicConfig value)  $default,){
final _that = this;
switch (_that) {
case _PublicConfig():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _PublicConfig value)?  $default,){
final _that = this;
switch (_that) {
case _PublicConfig() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int paymentTimeoutMinutes,  int freeCancellationHours,  int disputeWindowHours,  int classroomJoinBeforeMinutes,  int classroomJoinAfterMinutes,  String timeZone,  int minLeadTimeHours,  int maxAdvanceDays)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _PublicConfig() when $default != null:
return $default(_that.paymentTimeoutMinutes,_that.freeCancellationHours,_that.disputeWindowHours,_that.classroomJoinBeforeMinutes,_that.classroomJoinAfterMinutes,_that.timeZone,_that.minLeadTimeHours,_that.maxAdvanceDays);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int paymentTimeoutMinutes,  int freeCancellationHours,  int disputeWindowHours,  int classroomJoinBeforeMinutes,  int classroomJoinAfterMinutes,  String timeZone,  int minLeadTimeHours,  int maxAdvanceDays)  $default,) {final _that = this;
switch (_that) {
case _PublicConfig():
return $default(_that.paymentTimeoutMinutes,_that.freeCancellationHours,_that.disputeWindowHours,_that.classroomJoinBeforeMinutes,_that.classroomJoinAfterMinutes,_that.timeZone,_that.minLeadTimeHours,_that.maxAdvanceDays);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int paymentTimeoutMinutes,  int freeCancellationHours,  int disputeWindowHours,  int classroomJoinBeforeMinutes,  int classroomJoinAfterMinutes,  String timeZone,  int minLeadTimeHours,  int maxAdvanceDays)?  $default,) {final _that = this;
switch (_that) {
case _PublicConfig() when $default != null:
return $default(_that.paymentTimeoutMinutes,_that.freeCancellationHours,_that.disputeWindowHours,_that.classroomJoinBeforeMinutes,_that.classroomJoinAfterMinutes,_that.timeZone,_that.minLeadTimeHours,_that.maxAdvanceDays);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _PublicConfig extends PublicConfig {
  const _PublicConfig({required this.paymentTimeoutMinutes, required this.freeCancellationHours, required this.disputeWindowHours, required this.classroomJoinBeforeMinutes, required this.classroomJoinAfterMinutes, required this.timeZone, this.minLeadTimeHours = 2, this.maxAdvanceDays = 60}): super._();
  factory _PublicConfig.fromJson(Map<String, dynamic> json) => _$PublicConfigFromJson(json);

@override final  int paymentTimeoutMinutes;
@override final  int freeCancellationHours;
@override final  int disputeWindowHours;
@override final  int classroomJoinBeforeMinutes;
@override final  int classroomJoinAfterMinutes;
@override final  String timeZone;
@override@JsonKey() final  int minLeadTimeHours;
@override@JsonKey() final  int maxAdvanceDays;

/// Create a copy of PublicConfig
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$PublicConfigCopyWith<_PublicConfig> get copyWith => __$PublicConfigCopyWithImpl<_PublicConfig>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$PublicConfigToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _PublicConfig&&(identical(other.paymentTimeoutMinutes, paymentTimeoutMinutes) || other.paymentTimeoutMinutes == paymentTimeoutMinutes)&&(identical(other.freeCancellationHours, freeCancellationHours) || other.freeCancellationHours == freeCancellationHours)&&(identical(other.disputeWindowHours, disputeWindowHours) || other.disputeWindowHours == disputeWindowHours)&&(identical(other.classroomJoinBeforeMinutes, classroomJoinBeforeMinutes) || other.classroomJoinBeforeMinutes == classroomJoinBeforeMinutes)&&(identical(other.classroomJoinAfterMinutes, classroomJoinAfterMinutes) || other.classroomJoinAfterMinutes == classroomJoinAfterMinutes)&&(identical(other.timeZone, timeZone) || other.timeZone == timeZone)&&(identical(other.minLeadTimeHours, minLeadTimeHours) || other.minLeadTimeHours == minLeadTimeHours)&&(identical(other.maxAdvanceDays, maxAdvanceDays) || other.maxAdvanceDays == maxAdvanceDays));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,paymentTimeoutMinutes,freeCancellationHours,disputeWindowHours,classroomJoinBeforeMinutes,classroomJoinAfterMinutes,timeZone,minLeadTimeHours,maxAdvanceDays);
}

@override
String toString() {
    return 'PublicConfig(paymentTimeoutMinutes: $paymentTimeoutMinutes, freeCancellationHours: $freeCancellationHours, disputeWindowHours: $disputeWindowHours, classroomJoinBeforeMinutes: $classroomJoinBeforeMinutes, classroomJoinAfterMinutes: $classroomJoinAfterMinutes, timeZone: $timeZone, minLeadTimeHours: $minLeadTimeHours, maxAdvanceDays: $maxAdvanceDays)';
}


}

/// @nodoc
abstract mixin class _$PublicConfigCopyWith<$Res> implements $PublicConfigCopyWith<$Res> {
  factory _$PublicConfigCopyWith(_PublicConfig value, $Res Function(_PublicConfig) _then) = __$PublicConfigCopyWithImpl;
@override @useResult
$Res call({
 int paymentTimeoutMinutes, int freeCancellationHours, int disputeWindowHours, int classroomJoinBeforeMinutes, int classroomJoinAfterMinutes, String timeZone, int minLeadTimeHours, int maxAdvanceDays
});




}
/// @nodoc
class __$PublicConfigCopyWithImpl<$Res>
    implements _$PublicConfigCopyWith<$Res> {
  __$PublicConfigCopyWithImpl(this._self, this._then);

  final _PublicConfig _self;
  final $Res Function(_PublicConfig) _then;

/// Create a copy of PublicConfig
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? paymentTimeoutMinutes = null,Object? freeCancellationHours = null,Object? disputeWindowHours = null,Object? classroomJoinBeforeMinutes = null,Object? classroomJoinAfterMinutes = null,Object? timeZone = null,Object? minLeadTimeHours = null,Object? maxAdvanceDays = null,}) {
  return _then(_PublicConfig(
paymentTimeoutMinutes: null == paymentTimeoutMinutes ? _self.paymentTimeoutMinutes : paymentTimeoutMinutes // ignore: cast_nullable_to_non_nullable
as int,freeCancellationHours: null == freeCancellationHours ? _self.freeCancellationHours : freeCancellationHours // ignore: cast_nullable_to_non_nullable
as int,disputeWindowHours: null == disputeWindowHours ? _self.disputeWindowHours : disputeWindowHours // ignore: cast_nullable_to_non_nullable
as int,classroomJoinBeforeMinutes: null == classroomJoinBeforeMinutes ? _self.classroomJoinBeforeMinutes : classroomJoinBeforeMinutes // ignore: cast_nullable_to_non_nullable
as int,classroomJoinAfterMinutes: null == classroomJoinAfterMinutes ? _self.classroomJoinAfterMinutes : classroomJoinAfterMinutes // ignore: cast_nullable_to_non_nullable
as int,timeZone: null == timeZone ? _self.timeZone : timeZone // ignore: cast_nullable_to_non_nullable
as String,minLeadTimeHours: null == minLeadTimeHours ? _self.minLeadTimeHours : minLeadTimeHours // ignore: cast_nullable_to_non_nullable
as int,maxAdvanceDays: null == maxAdvanceDays ? _self.maxAdvanceDays : maxAdvanceDays // ignore: cast_nullable_to_non_nullable
as int,
  ));
}


}

// dart format on
