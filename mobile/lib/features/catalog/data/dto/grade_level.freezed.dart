// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'grade_level.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$GradeLevel {

 String get id; String get name; String get slug; int get sortOrder;
/// Create a copy of GradeLevel
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$GradeLevelCopyWith<GradeLevel> get copyWith => _$GradeLevelCopyWithImpl<GradeLevel>(this as GradeLevel, _$identity);

  /// Serializes this GradeLevel to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as GradeLevel;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is GradeLevel&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.name, _this.name) || other.name == _this.name)&&(identical(other.slug, _this.slug) || other.slug == _this.slug)&&(identical(other.sortOrder, _this.sortOrder) || other.sortOrder == _this.sortOrder));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as GradeLevel;
  return Object.hash(runtimeType,_this.id,_this.name,_this.slug,_this.sortOrder);
}

@override
String toString() {
  final _this = this as GradeLevel;
  return 'GradeLevel(id: ${_this.id}, name: ${_this.name}, slug: ${_this.slug}, sortOrder: ${_this.sortOrder})';
}


}

/// @nodoc
abstract mixin class $GradeLevelCopyWith<$Res>  {
  factory $GradeLevelCopyWith(GradeLevel value, $Res Function(GradeLevel) _then) = _$GradeLevelCopyWithImpl;
@useResult
$Res call({
 String id, String name, String slug, int sortOrder
});




}
/// @nodoc
class _$GradeLevelCopyWithImpl<$Res>
    implements $GradeLevelCopyWith<$Res> {
  _$GradeLevelCopyWithImpl(this._self, this._then);

  final GradeLevel _self;
  final $Res Function(GradeLevel) _then;

/// Create a copy of GradeLevel
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? name = null,Object? slug = null,Object? sortOrder = null,}) {
  return _then(GradeLevel(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,name: null == name ? _self.name : name // ignore: cast_nullable_to_non_nullable
as String,slug: null == slug ? _self.slug : slug // ignore: cast_nullable_to_non_nullable
as String,sortOrder: null == sortOrder ? _self.sortOrder : sortOrder // ignore: cast_nullable_to_non_nullable
as int,
  ));
}

}


/// Adds pattern-matching-related methods to [GradeLevel].
extension GradeLevelPatterns on GradeLevel {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _GradeLevel value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _GradeLevel() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _GradeLevel value)  $default,){
final _that = this;
switch (_that) {
case _GradeLevel():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _GradeLevel value)?  $default,){
final _that = this;
switch (_that) {
case _GradeLevel() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String name,  String slug,  int sortOrder)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _GradeLevel() when $default != null:
return $default(_that.id,_that.name,_that.slug,_that.sortOrder);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String name,  String slug,  int sortOrder)  $default,) {final _that = this;
switch (_that) {
case _GradeLevel():
return $default(_that.id,_that.name,_that.slug,_that.sortOrder);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String name,  String slug,  int sortOrder)?  $default,) {final _that = this;
switch (_that) {
case _GradeLevel() when $default != null:
return $default(_that.id,_that.name,_that.slug,_that.sortOrder);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _GradeLevel implements GradeLevel {
  const _GradeLevel({required this.id, required this.name, required this.slug, required this.sortOrder});
  factory _GradeLevel.fromJson(Map<String, dynamic> json) => _$GradeLevelFromJson(json);

@override final  String id;
@override final  String name;
@override final  String slug;
@override final  int sortOrder;

/// Create a copy of GradeLevel
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$GradeLevelCopyWith<_GradeLevel> get copyWith => __$GradeLevelCopyWithImpl<_GradeLevel>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$GradeLevelToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _GradeLevel&&(identical(other.id, id) || other.id == id)&&(identical(other.name, name) || other.name == name)&&(identical(other.slug, slug) || other.slug == slug)&&(identical(other.sortOrder, sortOrder) || other.sortOrder == sortOrder));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,name,slug,sortOrder);
}

@override
String toString() {
    return 'GradeLevel(id: $id, name: $name, slug: $slug, sortOrder: $sortOrder)';
}


}

/// @nodoc
abstract mixin class _$GradeLevelCopyWith<$Res> implements $GradeLevelCopyWith<$Res> {
  factory _$GradeLevelCopyWith(_GradeLevel value, $Res Function(_GradeLevel) _then) = __$GradeLevelCopyWithImpl;
@override @useResult
$Res call({
 String id, String name, String slug, int sortOrder
});




}
/// @nodoc
class __$GradeLevelCopyWithImpl<$Res>
    implements _$GradeLevelCopyWith<$Res> {
  __$GradeLevelCopyWithImpl(this._self, this._then);

  final _GradeLevel _self;
  final $Res Function(_GradeLevel) _then;

/// Create a copy of GradeLevel
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? name = null,Object? slug = null,Object? sortOrder = null,}) {
  return _then(_GradeLevel(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,name: null == name ? _self.name : name // ignore: cast_nullable_to_non_nullable
as String,slug: null == slug ? _self.slug : slug // ignore: cast_nullable_to_non_nullable
as String,sortOrder: null == sortOrder ? _self.sortOrder : sortOrder // ignore: cast_nullable_to_non_nullable
as int,
  ));
}


}

// dart format on
