// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'tutor_subject.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$TutorSubject {

 String get subjectId; String get subjectName; String get gradeLevelId; String get gradeLevelName;
/// Create a copy of TutorSubject
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorSubjectCopyWith<TutorSubject> get copyWith => _$TutorSubjectCopyWithImpl<TutorSubject>(this as TutorSubject, _$identity);

  /// Serializes this TutorSubject to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as TutorSubject;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorSubject&&(identical(other.subjectId, _this.subjectId) || other.subjectId == _this.subjectId)&&(identical(other.subjectName, _this.subjectName) || other.subjectName == _this.subjectName)&&(identical(other.gradeLevelId, _this.gradeLevelId) || other.gradeLevelId == _this.gradeLevelId)&&(identical(other.gradeLevelName, _this.gradeLevelName) || other.gradeLevelName == _this.gradeLevelName));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as TutorSubject;
  return Object.hash(runtimeType,_this.subjectId,_this.subjectName,_this.gradeLevelId,_this.gradeLevelName);
}

@override
String toString() {
  final _this = this as TutorSubject;
  return 'TutorSubject(subjectId: ${_this.subjectId}, subjectName: ${_this.subjectName}, gradeLevelId: ${_this.gradeLevelId}, gradeLevelName: ${_this.gradeLevelName})';
}


}

/// @nodoc
abstract mixin class $TutorSubjectCopyWith<$Res>  {
  factory $TutorSubjectCopyWith(TutorSubject value, $Res Function(TutorSubject) _then) = _$TutorSubjectCopyWithImpl;
@useResult
$Res call({
 String subjectId, String subjectName, String gradeLevelId, String gradeLevelName
});




}
/// @nodoc
class _$TutorSubjectCopyWithImpl<$Res>
    implements $TutorSubjectCopyWith<$Res> {
  _$TutorSubjectCopyWithImpl(this._self, this._then);

  final TutorSubject _self;
  final $Res Function(TutorSubject) _then;

/// Create a copy of TutorSubject
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? subjectId = null,Object? subjectName = null,Object? gradeLevelId = null,Object? gradeLevelName = null,}) {
  return _then(TutorSubject(
subjectId: null == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,gradeLevelId: null == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String,gradeLevelName: null == gradeLevelName ? _self.gradeLevelName : gradeLevelName // ignore: cast_nullable_to_non_nullable
as String,
  ));
}

}


/// Adds pattern-matching-related methods to [TutorSubject].
extension TutorSubjectPatterns on TutorSubject {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorSubject value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorSubject() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorSubject value)  $default,){
final _that = this;
switch (_that) {
case _TutorSubject():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorSubject value)?  $default,){
final _that = this;
switch (_that) {
case _TutorSubject() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String subjectId,  String subjectName,  String gradeLevelId,  String gradeLevelName)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorSubject() when $default != null:
return $default(_that.subjectId,_that.subjectName,_that.gradeLevelId,_that.gradeLevelName);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String subjectId,  String subjectName,  String gradeLevelId,  String gradeLevelName)  $default,) {final _that = this;
switch (_that) {
case _TutorSubject():
return $default(_that.subjectId,_that.subjectName,_that.gradeLevelId,_that.gradeLevelName);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String subjectId,  String subjectName,  String gradeLevelId,  String gradeLevelName)?  $default,) {final _that = this;
switch (_that) {
case _TutorSubject() when $default != null:
return $default(_that.subjectId,_that.subjectName,_that.gradeLevelId,_that.gradeLevelName);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _TutorSubject implements TutorSubject {
  const _TutorSubject({required this.subjectId, required this.subjectName, required this.gradeLevelId, required this.gradeLevelName});
  factory _TutorSubject.fromJson(Map<String, dynamic> json) => _$TutorSubjectFromJson(json);

@override final  String subjectId;
@override final  String subjectName;
@override final  String gradeLevelId;
@override final  String gradeLevelName;

/// Create a copy of TutorSubject
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorSubjectCopyWith<_TutorSubject> get copyWith => __$TutorSubjectCopyWithImpl<_TutorSubject>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$TutorSubjectToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorSubject&&(identical(other.subjectId, subjectId) || other.subjectId == subjectId)&&(identical(other.subjectName, subjectName) || other.subjectName == subjectName)&&(identical(other.gradeLevelId, gradeLevelId) || other.gradeLevelId == gradeLevelId)&&(identical(other.gradeLevelName, gradeLevelName) || other.gradeLevelName == gradeLevelName));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,subjectId,subjectName,gradeLevelId,gradeLevelName);
}

@override
String toString() {
    return 'TutorSubject(subjectId: $subjectId, subjectName: $subjectName, gradeLevelId: $gradeLevelId, gradeLevelName: $gradeLevelName)';
}


}

/// @nodoc
abstract mixin class _$TutorSubjectCopyWith<$Res> implements $TutorSubjectCopyWith<$Res> {
  factory _$TutorSubjectCopyWith(_TutorSubject value, $Res Function(_TutorSubject) _then) = __$TutorSubjectCopyWithImpl;
@override @useResult
$Res call({
 String subjectId, String subjectName, String gradeLevelId, String gradeLevelName
});




}
/// @nodoc
class __$TutorSubjectCopyWithImpl<$Res>
    implements _$TutorSubjectCopyWith<$Res> {
  __$TutorSubjectCopyWithImpl(this._self, this._then);

  final _TutorSubject _self;
  final $Res Function(_TutorSubject) _then;

/// Create a copy of TutorSubject
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? subjectId = null,Object? subjectName = null,Object? gradeLevelId = null,Object? gradeLevelName = null,}) {
  return _then(_TutorSubject(
subjectId: null == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,gradeLevelId: null == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String,gradeLevelName: null == gradeLevelName ? _self.gradeLevelName : gradeLevelName // ignore: cast_nullable_to_non_nullable
as String,
  ));
}


}

// dart format on
