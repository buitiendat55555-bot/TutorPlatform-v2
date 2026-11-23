// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'gamification_me.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$GamificationBadge {

 String get code; String get name; String get description; bool get earned; DateTime? get awardedAt;
/// Create a copy of GamificationBadge
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$GamificationBadgeCopyWith<GamificationBadge> get copyWith => _$GamificationBadgeCopyWithImpl<GamificationBadge>(this as GamificationBadge, _$identity);

  /// Serializes this GamificationBadge to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as GamificationBadge;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is GamificationBadge&&(identical(other.code, _this.code) || other.code == _this.code)&&(identical(other.name, _this.name) || other.name == _this.name)&&(identical(other.description, _this.description) || other.description == _this.description)&&(identical(other.earned, _this.earned) || other.earned == _this.earned)&&(identical(other.awardedAt, _this.awardedAt) || other.awardedAt == _this.awardedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as GamificationBadge;
  return Object.hash(runtimeType,_this.code,_this.name,_this.description,_this.earned,_this.awardedAt);
}

@override
String toString() {
  final _this = this as GamificationBadge;
  return 'GamificationBadge(code: ${_this.code}, name: ${_this.name}, description: ${_this.description}, earned: ${_this.earned}, awardedAt: ${_this.awardedAt})';
}


}

/// @nodoc
abstract mixin class $GamificationBadgeCopyWith<$Res>  {
  factory $GamificationBadgeCopyWith(GamificationBadge value, $Res Function(GamificationBadge) _then) = _$GamificationBadgeCopyWithImpl;
@useResult
$Res call({
 String code, String name, String description, bool earned, DateTime? awardedAt
});




}
/// @nodoc
class _$GamificationBadgeCopyWithImpl<$Res>
    implements $GamificationBadgeCopyWith<$Res> {
  _$GamificationBadgeCopyWithImpl(this._self, this._then);

  final GamificationBadge _self;
  final $Res Function(GamificationBadge) _then;

/// Create a copy of GamificationBadge
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? code = null,Object? name = null,Object? description = null,Object? earned = null,Object? awardedAt = freezed,}) {
  return _then(GamificationBadge(
code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,name: null == name ? _self.name : name // ignore: cast_nullable_to_non_nullable
as String,description: null == description ? _self.description : description // ignore: cast_nullable_to_non_nullable
as String,earned: null == earned ? _self.earned : earned // ignore: cast_nullable_to_non_nullable
as bool,awardedAt: freezed == awardedAt ? _self.awardedAt : awardedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [GamificationBadge].
extension GamificationBadgePatterns on GamificationBadge {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _GamificationBadge value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _GamificationBadge() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _GamificationBadge value)  $default,){
final _that = this;
switch (_that) {
case _GamificationBadge():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _GamificationBadge value)?  $default,){
final _that = this;
switch (_that) {
case _GamificationBadge() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String code,  String name,  String description,  bool earned,  DateTime? awardedAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _GamificationBadge() when $default != null:
return $default(_that.code,_that.name,_that.description,_that.earned,_that.awardedAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String code,  String name,  String description,  bool earned,  DateTime? awardedAt)  $default,) {final _that = this;
switch (_that) {
case _GamificationBadge():
return $default(_that.code,_that.name,_that.description,_that.earned,_that.awardedAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String code,  String name,  String description,  bool earned,  DateTime? awardedAt)?  $default,) {final _that = this;
switch (_that) {
case _GamificationBadge() when $default != null:
return $default(_that.code,_that.name,_that.description,_that.earned,_that.awardedAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _GamificationBadge implements GamificationBadge {
  const _GamificationBadge({required this.code, required this.name, required this.description, required this.earned, this.awardedAt});
  factory _GamificationBadge.fromJson(Map<String, dynamic> json) => _$GamificationBadgeFromJson(json);

@override final  String code;
@override final  String name;
@override final  String description;
@override final  bool earned;
@override final  DateTime? awardedAt;

/// Create a copy of GamificationBadge
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$GamificationBadgeCopyWith<_GamificationBadge> get copyWith => __$GamificationBadgeCopyWithImpl<_GamificationBadge>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$GamificationBadgeToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _GamificationBadge&&(identical(other.code, code) || other.code == code)&&(identical(other.name, name) || other.name == name)&&(identical(other.description, description) || other.description == description)&&(identical(other.earned, earned) || other.earned == earned)&&(identical(other.awardedAt, awardedAt) || other.awardedAt == awardedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,code,name,description,earned,awardedAt);
}

@override
String toString() {
    return 'GamificationBadge(code: $code, name: $name, description: $description, earned: $earned, awardedAt: $awardedAt)';
}


}

/// @nodoc
abstract mixin class _$GamificationBadgeCopyWith<$Res> implements $GamificationBadgeCopyWith<$Res> {
  factory _$GamificationBadgeCopyWith(_GamificationBadge value, $Res Function(_GamificationBadge) _then) = __$GamificationBadgeCopyWithImpl;
@override @useResult
$Res call({
 String code, String name, String description, bool earned, DateTime? awardedAt
});




}
/// @nodoc
class __$GamificationBadgeCopyWithImpl<$Res>
    implements _$GamificationBadgeCopyWith<$Res> {
  __$GamificationBadgeCopyWithImpl(this._self, this._then);

  final _GamificationBadge _self;
  final $Res Function(_GamificationBadge) _then;

/// Create a copy of GamificationBadge
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? code = null,Object? name = null,Object? description = null,Object? earned = null,Object? awardedAt = freezed,}) {
  return _then(_GamificationBadge(
code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,name: null == name ? _self.name : name // ignore: cast_nullable_to_non_nullable
as String,description: null == description ? _self.description : description // ignore: cast_nullable_to_non_nullable
as String,earned: null == earned ? _self.earned : earned // ignore: cast_nullable_to_non_nullable
as bool,awardedAt: freezed == awardedAt ? _self.awardedAt : awardedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$XpEntry {

 String get kind; int get points; DateTime get createdAt;
/// Create a copy of XpEntry
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$XpEntryCopyWith<XpEntry> get copyWith => _$XpEntryCopyWithImpl<XpEntry>(this as XpEntry, _$identity);

  /// Serializes this XpEntry to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as XpEntry;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is XpEntry&&(identical(other.kind, _this.kind) || other.kind == _this.kind)&&(identical(other.points, _this.points) || other.points == _this.points)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as XpEntry;
  return Object.hash(runtimeType,_this.kind,_this.points,_this.createdAt);
}

@override
String toString() {
  final _this = this as XpEntry;
  return 'XpEntry(kind: ${_this.kind}, points: ${_this.points}, createdAt: ${_this.createdAt})';
}


}

/// @nodoc
abstract mixin class $XpEntryCopyWith<$Res>  {
  factory $XpEntryCopyWith(XpEntry value, $Res Function(XpEntry) _then) = _$XpEntryCopyWithImpl;
@useResult
$Res call({
 String kind, int points, DateTime createdAt
});




}
/// @nodoc
class _$XpEntryCopyWithImpl<$Res>
    implements $XpEntryCopyWith<$Res> {
  _$XpEntryCopyWithImpl(this._self, this._then);

  final XpEntry _self;
  final $Res Function(XpEntry) _then;

/// Create a copy of XpEntry
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? kind = null,Object? points = null,Object? createdAt = null,}) {
  return _then(XpEntry(
kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as String,points: null == points ? _self.points : points // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,
  ));
}

}


/// Adds pattern-matching-related methods to [XpEntry].
extension XpEntryPatterns on XpEntry {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _XpEntry value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _XpEntry() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _XpEntry value)  $default,){
final _that = this;
switch (_that) {
case _XpEntry():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _XpEntry value)?  $default,){
final _that = this;
switch (_that) {
case _XpEntry() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String kind,  int points,  DateTime createdAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _XpEntry() when $default != null:
return $default(_that.kind,_that.points,_that.createdAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String kind,  int points,  DateTime createdAt)  $default,) {final _that = this;
switch (_that) {
case _XpEntry():
return $default(_that.kind,_that.points,_that.createdAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String kind,  int points,  DateTime createdAt)?  $default,) {final _that = this;
switch (_that) {
case _XpEntry() when $default != null:
return $default(_that.kind,_that.points,_that.createdAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _XpEntry implements XpEntry {
  const _XpEntry({required this.kind, required this.points, required this.createdAt});
  factory _XpEntry.fromJson(Map<String, dynamic> json) => _$XpEntryFromJson(json);

@override final  String kind;
@override final  int points;
@override final  DateTime createdAt;

/// Create a copy of XpEntry
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$XpEntryCopyWith<_XpEntry> get copyWith => __$XpEntryCopyWithImpl<_XpEntry>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$XpEntryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _XpEntry&&(identical(other.kind, kind) || other.kind == kind)&&(identical(other.points, points) || other.points == points)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,kind,points,createdAt);
}

@override
String toString() {
    return 'XpEntry(kind: $kind, points: $points, createdAt: $createdAt)';
}


}

/// @nodoc
abstract mixin class _$XpEntryCopyWith<$Res> implements $XpEntryCopyWith<$Res> {
  factory _$XpEntryCopyWith(_XpEntry value, $Res Function(_XpEntry) _then) = __$XpEntryCopyWithImpl;
@override @useResult
$Res call({
 String kind, int points, DateTime createdAt
});




}
/// @nodoc
class __$XpEntryCopyWithImpl<$Res>
    implements _$XpEntryCopyWith<$Res> {
  __$XpEntryCopyWithImpl(this._self, this._then);

  final _XpEntry _self;
  final $Res Function(_XpEntry) _then;

/// Create a copy of XpEntry
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? kind = null,Object? points = null,Object? createdAt = null,}) {
  return _then(_XpEntry(
kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as String,points: null == points ? _self.points : points // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,
  ));
}


}


/// @nodoc
mixin _$GamificationMe {

 int get totalXp; int get level; int get xpIntoLevel; int get xpForNextLevel; List<GamificationBadge> get badges; List<XpEntry> get recent;
/// Create a copy of GamificationMe
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$GamificationMeCopyWith<GamificationMe> get copyWith => _$GamificationMeCopyWithImpl<GamificationMe>(this as GamificationMe, _$identity);

  /// Serializes this GamificationMe to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as GamificationMe;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is GamificationMe&&(identical(other.totalXp, _this.totalXp) || other.totalXp == _this.totalXp)&&(identical(other.level, _this.level) || other.level == _this.level)&&(identical(other.xpIntoLevel, _this.xpIntoLevel) || other.xpIntoLevel == _this.xpIntoLevel)&&(identical(other.xpForNextLevel, _this.xpForNextLevel) || other.xpForNextLevel == _this.xpForNextLevel)&&const DeepCollectionEquality().equals(other.badges, _this.badges)&&const DeepCollectionEquality().equals(other.recent, _this.recent));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as GamificationMe;
  return Object.hash(runtimeType,_this.totalXp,_this.level,_this.xpIntoLevel,_this.xpForNextLevel,const DeepCollectionEquality().hash(_this.badges),const DeepCollectionEquality().hash(_this.recent));
}

@override
String toString() {
  final _this = this as GamificationMe;
  return 'GamificationMe(totalXp: ${_this.totalXp}, level: ${_this.level}, xpIntoLevel: ${_this.xpIntoLevel}, xpForNextLevel: ${_this.xpForNextLevel}, badges: ${_this.badges}, recent: ${_this.recent})';
}


}

/// @nodoc
abstract mixin class $GamificationMeCopyWith<$Res>  {
  factory $GamificationMeCopyWith(GamificationMe value, $Res Function(GamificationMe) _then) = _$GamificationMeCopyWithImpl;
@useResult
$Res call({
 int totalXp, int level, int xpIntoLevel, int xpForNextLevel, List<GamificationBadge> badges, List<XpEntry> recent
});




}
/// @nodoc
class _$GamificationMeCopyWithImpl<$Res>
    implements $GamificationMeCopyWith<$Res> {
  _$GamificationMeCopyWithImpl(this._self, this._then);

  final GamificationMe _self;
  final $Res Function(GamificationMe) _then;

/// Create a copy of GamificationMe
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? totalXp = null,Object? level = null,Object? xpIntoLevel = null,Object? xpForNextLevel = null,Object? badges = null,Object? recent = null,}) {
  return _then(GamificationMe(
totalXp: null == totalXp ? _self.totalXp : totalXp // ignore: cast_nullable_to_non_nullable
as int,level: null == level ? _self.level : level // ignore: cast_nullable_to_non_nullable
as int,xpIntoLevel: null == xpIntoLevel ? _self.xpIntoLevel : xpIntoLevel // ignore: cast_nullable_to_non_nullable
as int,xpForNextLevel: null == xpForNextLevel ? _self.xpForNextLevel : xpForNextLevel // ignore: cast_nullable_to_non_nullable
as int,badges: null == badges ? _self.badges : badges // ignore: cast_nullable_to_non_nullable
as List<GamificationBadge>,recent: null == recent ? _self.recent : recent // ignore: cast_nullable_to_non_nullable
as List<XpEntry>,
  ));
}

}


/// Adds pattern-matching-related methods to [GamificationMe].
extension GamificationMePatterns on GamificationMe {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _GamificationMe value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _GamificationMe() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _GamificationMe value)  $default,){
final _that = this;
switch (_that) {
case _GamificationMe():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _GamificationMe value)?  $default,){
final _that = this;
switch (_that) {
case _GamificationMe() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int totalXp,  int level,  int xpIntoLevel,  int xpForNextLevel,  List<GamificationBadge> badges,  List<XpEntry> recent)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _GamificationMe() when $default != null:
return $default(_that.totalXp,_that.level,_that.xpIntoLevel,_that.xpForNextLevel,_that.badges,_that.recent);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int totalXp,  int level,  int xpIntoLevel,  int xpForNextLevel,  List<GamificationBadge> badges,  List<XpEntry> recent)  $default,) {final _that = this;
switch (_that) {
case _GamificationMe():
return $default(_that.totalXp,_that.level,_that.xpIntoLevel,_that.xpForNextLevel,_that.badges,_that.recent);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int totalXp,  int level,  int xpIntoLevel,  int xpForNextLevel,  List<GamificationBadge> badges,  List<XpEntry> recent)?  $default,) {final _that = this;
switch (_that) {
case _GamificationMe() when $default != null:
return $default(_that.totalXp,_that.level,_that.xpIntoLevel,_that.xpForNextLevel,_that.badges,_that.recent);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _GamificationMe extends GamificationMe {
  const _GamificationMe({required this.totalXp, required this.level, required this.xpIntoLevel, required this.xpForNextLevel,  List<GamificationBadge> badges = const <GamificationBadge>[],  List<XpEntry> recent = const <XpEntry>[]}): _badges = badges,_recent = recent,super._();
  factory _GamificationMe.fromJson(Map<String, dynamic> json) => _$GamificationMeFromJson(json);

@override final  int totalXp;
@override final  int level;
@override final  int xpIntoLevel;
@override final  int xpForNextLevel;
 final  List<GamificationBadge> _badges;
@override@JsonKey() List<GamificationBadge> get badges {
  if (_badges is EqualUnmodifiableListView) return _badges;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_badges);
}

 final  List<XpEntry> _recent;
@override@JsonKey() List<XpEntry> get recent {
  if (_recent is EqualUnmodifiableListView) return _recent;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_recent);
}


/// Create a copy of GamificationMe
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$GamificationMeCopyWith<_GamificationMe> get copyWith => __$GamificationMeCopyWithImpl<_GamificationMe>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$GamificationMeToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _GamificationMe&&(identical(other.totalXp, totalXp) || other.totalXp == totalXp)&&(identical(other.level, level) || other.level == level)&&(identical(other.xpIntoLevel, xpIntoLevel) || other.xpIntoLevel == xpIntoLevel)&&(identical(other.xpForNextLevel, xpForNextLevel) || other.xpForNextLevel == xpForNextLevel)&&const DeepCollectionEquality().equals(other.badges, _badges)&&const DeepCollectionEquality().equals(other.recent, _recent));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,totalXp,level,xpIntoLevel,xpForNextLevel,const DeepCollectionEquality().hash(_badges),const DeepCollectionEquality().hash(_recent));
}

@override
String toString() {
    return 'GamificationMe(totalXp: $totalXp, level: $level, xpIntoLevel: $xpIntoLevel, xpForNextLevel: $xpForNextLevel, badges: $badges, recent: $recent)';
}


}

/// @nodoc
abstract mixin class _$GamificationMeCopyWith<$Res> implements $GamificationMeCopyWith<$Res> {
  factory _$GamificationMeCopyWith(_GamificationMe value, $Res Function(_GamificationMe) _then) = __$GamificationMeCopyWithImpl;
@override @useResult
$Res call({
 int totalXp, int level, int xpIntoLevel, int xpForNextLevel, List<GamificationBadge> badges, List<XpEntry> recent
});




}
/// @nodoc
class __$GamificationMeCopyWithImpl<$Res>
    implements _$GamificationMeCopyWith<$Res> {
  __$GamificationMeCopyWithImpl(this._self, this._then);

  final _GamificationMe _self;
  final $Res Function(_GamificationMe) _then;

/// Create a copy of GamificationMe
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? totalXp = null,Object? level = null,Object? xpIntoLevel = null,Object? xpForNextLevel = null,Object? badges = null,Object? recent = null,}) {
  return _then(_GamificationMe(
totalXp: null == totalXp ? _self.totalXp : totalXp // ignore: cast_nullable_to_non_nullable
as int,level: null == level ? _self.level : level // ignore: cast_nullable_to_non_nullable
as int,xpIntoLevel: null == xpIntoLevel ? _self.xpIntoLevel : xpIntoLevel // ignore: cast_nullable_to_non_nullable
as int,xpForNextLevel: null == xpForNextLevel ? _self.xpForNextLevel : xpForNextLevel // ignore: cast_nullable_to_non_nullable
as int,badges: null == badges ? _self._badges : badges // ignore: cast_nullable_to_non_nullable
as List<GamificationBadge>,recent: null == recent ? _self._recent : recent // ignore: cast_nullable_to_non_nullable
as List<XpEntry>,
  ));
}


}

// dart format on
