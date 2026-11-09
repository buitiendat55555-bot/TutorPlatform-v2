// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'my_tutor_profile.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$MyTutorProfile {

 String get id;@JsonKey(unknownEnumValue: TutorApproval.unknown) TutorApproval get status; String? get rejectionReason;
/// Create a copy of MyTutorProfile
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$MyTutorProfileCopyWith<MyTutorProfile> get copyWith => _$MyTutorProfileCopyWithImpl<MyTutorProfile>(this as MyTutorProfile, _$identity);

  /// Serializes this MyTutorProfile to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as MyTutorProfile;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is MyTutorProfile&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.rejectionReason, _this.rejectionReason) || other.rejectionReason == _this.rejectionReason));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as MyTutorProfile;
  return Object.hash(runtimeType,_this.id,_this.status,_this.rejectionReason);
}

@override
String toString() {
  final _this = this as MyTutorProfile;
  return 'MyTutorProfile(id: ${_this.id}, status: ${_this.status}, rejectionReason: ${_this.rejectionReason})';
}


}

/// @nodoc
abstract mixin class $MyTutorProfileCopyWith<$Res>  {
  factory $MyTutorProfileCopyWith(MyTutorProfile value, $Res Function(MyTutorProfile) _then) = _$MyTutorProfileCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: TutorApproval.unknown) TutorApproval status, String? rejectionReason
});




}
/// @nodoc
class _$MyTutorProfileCopyWithImpl<$Res>
    implements $MyTutorProfileCopyWith<$Res> {
  _$MyTutorProfileCopyWithImpl(this._self, this._then);

  final MyTutorProfile _self;
  final $Res Function(MyTutorProfile) _then;

/// Create a copy of MyTutorProfile
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? status = null,Object? rejectionReason = freezed,}) {
  return _then(MyTutorProfile(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as TutorApproval,rejectionReason: freezed == rejectionReason ? _self.rejectionReason : rejectionReason // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [MyTutorProfile].
extension MyTutorProfilePatterns on MyTutorProfile {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _MyTutorProfile value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _MyTutorProfile() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _MyTutorProfile value)  $default,){
final _that = this;
switch (_that) {
case _MyTutorProfile():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _MyTutorProfile value)?  $default,){
final _that = this;
switch (_that) {
case _MyTutorProfile() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: TutorApproval.unknown)  TutorApproval status,  String? rejectionReason)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _MyTutorProfile() when $default != null:
return $default(_that.id,_that.status,_that.rejectionReason);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: TutorApproval.unknown)  TutorApproval status,  String? rejectionReason)  $default,) {final _that = this;
switch (_that) {
case _MyTutorProfile():
return $default(_that.id,_that.status,_that.rejectionReason);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: TutorApproval.unknown)  TutorApproval status,  String? rejectionReason)?  $default,) {final _that = this;
switch (_that) {
case _MyTutorProfile() when $default != null:
return $default(_that.id,_that.status,_that.rejectionReason);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _MyTutorProfile implements MyTutorProfile {
  const _MyTutorProfile({required this.id, @JsonKey(unknownEnumValue: TutorApproval.unknown) required this.status, this.rejectionReason});
  factory _MyTutorProfile.fromJson(Map<String, dynamic> json) => _$MyTutorProfileFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: TutorApproval.unknown) final  TutorApproval status;
@override final  String? rejectionReason;

/// Create a copy of MyTutorProfile
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$MyTutorProfileCopyWith<_MyTutorProfile> get copyWith => __$MyTutorProfileCopyWithImpl<_MyTutorProfile>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$MyTutorProfileToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _MyTutorProfile&&(identical(other.id, id) || other.id == id)&&(identical(other.status, status) || other.status == status)&&(identical(other.rejectionReason, rejectionReason) || other.rejectionReason == rejectionReason));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,status,rejectionReason);
}

@override
String toString() {
    return 'MyTutorProfile(id: $id, status: $status, rejectionReason: $rejectionReason)';
}


}

/// @nodoc
abstract mixin class _$MyTutorProfileCopyWith<$Res> implements $MyTutorProfileCopyWith<$Res> {
  factory _$MyTutorProfileCopyWith(_MyTutorProfile value, $Res Function(_MyTutorProfile) _then) = __$MyTutorProfileCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: TutorApproval.unknown) TutorApproval status, String? rejectionReason
});




}
/// @nodoc
class __$MyTutorProfileCopyWithImpl<$Res>
    implements _$MyTutorProfileCopyWith<$Res> {
  __$MyTutorProfileCopyWithImpl(this._self, this._then);

  final _MyTutorProfile _self;
  final $Res Function(_MyTutorProfile) _then;

/// Create a copy of MyTutorProfile
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? status = null,Object? rejectionReason = freezed,}) {
  return _then(_MyTutorProfile(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as TutorApproval,rejectionReason: freezed == rejectionReason ? _self.rejectionReason : rejectionReason // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
