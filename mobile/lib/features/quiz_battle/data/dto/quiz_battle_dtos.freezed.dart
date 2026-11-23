// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'quiz_battle_dtos.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$QuizBattleSubject {

 String get key; String get name; int get questionCount;
/// Create a copy of QuizBattleSubject
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$QuizBattleSubjectCopyWith<QuizBattleSubject> get copyWith => _$QuizBattleSubjectCopyWithImpl<QuizBattleSubject>(this as QuizBattleSubject, _$identity);

  /// Serializes this QuizBattleSubject to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as QuizBattleSubject;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is QuizBattleSubject&&(identical(other.key, _this.key) || other.key == _this.key)&&(identical(other.name, _this.name) || other.name == _this.name)&&(identical(other.questionCount, _this.questionCount) || other.questionCount == _this.questionCount));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as QuizBattleSubject;
  return Object.hash(runtimeType,_this.key,_this.name,_this.questionCount);
}

@override
String toString() {
  final _this = this as QuizBattleSubject;
  return 'QuizBattleSubject(key: ${_this.key}, name: ${_this.name}, questionCount: ${_this.questionCount})';
}


}

/// @nodoc
abstract mixin class $QuizBattleSubjectCopyWith<$Res>  {
  factory $QuizBattleSubjectCopyWith(QuizBattleSubject value, $Res Function(QuizBattleSubject) _then) = _$QuizBattleSubjectCopyWithImpl;
@useResult
$Res call({
 String key, String name, int questionCount
});




}
/// @nodoc
class _$QuizBattleSubjectCopyWithImpl<$Res>
    implements $QuizBattleSubjectCopyWith<$Res> {
  _$QuizBattleSubjectCopyWithImpl(this._self, this._then);

  final QuizBattleSubject _self;
  final $Res Function(QuizBattleSubject) _then;

/// Create a copy of QuizBattleSubject
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? key = null,Object? name = null,Object? questionCount = null,}) {
  return _then(QuizBattleSubject(
key: null == key ? _self.key : key // ignore: cast_nullable_to_non_nullable
as String,name: null == name ? _self.name : name // ignore: cast_nullable_to_non_nullable
as String,questionCount: null == questionCount ? _self.questionCount : questionCount // ignore: cast_nullable_to_non_nullable
as int,
  ));
}

}


/// Adds pattern-matching-related methods to [QuizBattleSubject].
extension QuizBattleSubjectPatterns on QuizBattleSubject {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _QuizBattleSubject value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _QuizBattleSubject() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _QuizBattleSubject value)  $default,){
final _that = this;
switch (_that) {
case _QuizBattleSubject():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _QuizBattleSubject value)?  $default,){
final _that = this;
switch (_that) {
case _QuizBattleSubject() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String key,  String name,  int questionCount)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _QuizBattleSubject() when $default != null:
return $default(_that.key,_that.name,_that.questionCount);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String key,  String name,  int questionCount)  $default,) {final _that = this;
switch (_that) {
case _QuizBattleSubject():
return $default(_that.key,_that.name,_that.questionCount);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String key,  String name,  int questionCount)?  $default,) {final _that = this;
switch (_that) {
case _QuizBattleSubject() when $default != null:
return $default(_that.key,_that.name,_that.questionCount);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _QuizBattleSubject implements QuizBattleSubject {
  const _QuizBattleSubject({required this.key, required this.name, required this.questionCount});
  factory _QuizBattleSubject.fromJson(Map<String, dynamic> json) => _$QuizBattleSubjectFromJson(json);

@override final  String key;
@override final  String name;
@override final  int questionCount;

/// Create a copy of QuizBattleSubject
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$QuizBattleSubjectCopyWith<_QuizBattleSubject> get copyWith => __$QuizBattleSubjectCopyWithImpl<_QuizBattleSubject>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$QuizBattleSubjectToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _QuizBattleSubject&&(identical(other.key, key) || other.key == key)&&(identical(other.name, name) || other.name == name)&&(identical(other.questionCount, questionCount) || other.questionCount == questionCount));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,key,name,questionCount);
}

@override
String toString() {
    return 'QuizBattleSubject(key: $key, name: $name, questionCount: $questionCount)';
}


}

/// @nodoc
abstract mixin class _$QuizBattleSubjectCopyWith<$Res> implements $QuizBattleSubjectCopyWith<$Res> {
  factory _$QuizBattleSubjectCopyWith(_QuizBattleSubject value, $Res Function(_QuizBattleSubject) _then) = __$QuizBattleSubjectCopyWithImpl;
@override @useResult
$Res call({
 String key, String name, int questionCount
});




}
/// @nodoc
class __$QuizBattleSubjectCopyWithImpl<$Res>
    implements _$QuizBattleSubjectCopyWith<$Res> {
  __$QuizBattleSubjectCopyWithImpl(this._self, this._then);

  final _QuizBattleSubject _self;
  final $Res Function(_QuizBattleSubject) _then;

/// Create a copy of QuizBattleSubject
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? key = null,Object? name = null,Object? questionCount = null,}) {
  return _then(_QuizBattleSubject(
key: null == key ? _self.key : key // ignore: cast_nullable_to_non_nullable
as String,name: null == name ? _self.name : name // ignore: cast_nullable_to_non_nullable
as String,questionCount: null == questionCount ? _self.questionCount : questionCount // ignore: cast_nullable_to_non_nullable
as int,
  ));
}


}


/// @nodoc
mixin _$BattleOpponent {

 String get userId; String get displayName;
/// Create a copy of BattleOpponent
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BattleOpponentCopyWith<BattleOpponent> get copyWith => _$BattleOpponentCopyWithImpl<BattleOpponent>(this as BattleOpponent, _$identity);

  /// Serializes this BattleOpponent to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as BattleOpponent;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is BattleOpponent&&(identical(other.userId, _this.userId) || other.userId == _this.userId)&&(identical(other.displayName, _this.displayName) || other.displayName == _this.displayName));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as BattleOpponent;
  return Object.hash(runtimeType,_this.userId,_this.displayName);
}

@override
String toString() {
  final _this = this as BattleOpponent;
  return 'BattleOpponent(userId: ${_this.userId}, displayName: ${_this.displayName})';
}


}

/// @nodoc
abstract mixin class $BattleOpponentCopyWith<$Res>  {
  factory $BattleOpponentCopyWith(BattleOpponent value, $Res Function(BattleOpponent) _then) = _$BattleOpponentCopyWithImpl;
@useResult
$Res call({
 String userId, String displayName
});




}
/// @nodoc
class _$BattleOpponentCopyWithImpl<$Res>
    implements $BattleOpponentCopyWith<$Res> {
  _$BattleOpponentCopyWithImpl(this._self, this._then);

  final BattleOpponent _self;
  final $Res Function(BattleOpponent) _then;

/// Create a copy of BattleOpponent
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? userId = null,Object? displayName = null,}) {
  return _then(BattleOpponent(
userId: null == userId ? _self.userId : userId // ignore: cast_nullable_to_non_nullable
as String,displayName: null == displayName ? _self.displayName : displayName // ignore: cast_nullable_to_non_nullable
as String,
  ));
}

}


/// Adds pattern-matching-related methods to [BattleOpponent].
extension BattleOpponentPatterns on BattleOpponent {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _BattleOpponent value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _BattleOpponent() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _BattleOpponent value)  $default,){
final _that = this;
switch (_that) {
case _BattleOpponent():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _BattleOpponent value)?  $default,){
final _that = this;
switch (_that) {
case _BattleOpponent() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String userId,  String displayName)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _BattleOpponent() when $default != null:
return $default(_that.userId,_that.displayName);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String userId,  String displayName)  $default,) {final _that = this;
switch (_that) {
case _BattleOpponent():
return $default(_that.userId,_that.displayName);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String userId,  String displayName)?  $default,) {final _that = this;
switch (_that) {
case _BattleOpponent() when $default != null:
return $default(_that.userId,_that.displayName);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _BattleOpponent implements BattleOpponent {
  const _BattleOpponent({required this.userId, required this.displayName});
  factory _BattleOpponent.fromJson(Map<String, dynamic> json) => _$BattleOpponentFromJson(json);

@override final  String userId;
@override final  String displayName;

/// Create a copy of BattleOpponent
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BattleOpponentCopyWith<_BattleOpponent> get copyWith => __$BattleOpponentCopyWithImpl<_BattleOpponent>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BattleOpponentToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _BattleOpponent&&(identical(other.userId, userId) || other.userId == userId)&&(identical(other.displayName, displayName) || other.displayName == displayName));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,userId,displayName);
}

@override
String toString() {
    return 'BattleOpponent(userId: $userId, displayName: $displayName)';
}


}

/// @nodoc
abstract mixin class _$BattleOpponentCopyWith<$Res> implements $BattleOpponentCopyWith<$Res> {
  factory _$BattleOpponentCopyWith(_BattleOpponent value, $Res Function(_BattleOpponent) _then) = __$BattleOpponentCopyWithImpl;
@override @useResult
$Res call({
 String userId, String displayName
});




}
/// @nodoc
class __$BattleOpponentCopyWithImpl<$Res>
    implements _$BattleOpponentCopyWith<$Res> {
  __$BattleOpponentCopyWithImpl(this._self, this._then);

  final _BattleOpponent _self;
  final $Res Function(_BattleOpponent) _then;

/// Create a copy of BattleOpponent
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? userId = null,Object? displayName = null,}) {
  return _then(_BattleOpponent(
userId: null == userId ? _self.userId : userId // ignore: cast_nullable_to_non_nullable
as String,displayName: null == displayName ? _self.displayName : displayName // ignore: cast_nullable_to_non_nullable
as String,
  ));
}


}


/// @nodoc
mixin _$MatchTicket {

 String get matchId; String get code; int get questionCount; String get status; bool get isHost; DateTime get createdAt; String? get subjectKey; BattleOpponent? get opponent;
/// Create a copy of MatchTicket
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$MatchTicketCopyWith<MatchTicket> get copyWith => _$MatchTicketCopyWithImpl<MatchTicket>(this as MatchTicket, _$identity);

  /// Serializes this MatchTicket to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as MatchTicket;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is MatchTicket&&(identical(other.matchId, _this.matchId) || other.matchId == _this.matchId)&&(identical(other.code, _this.code) || other.code == _this.code)&&(identical(other.questionCount, _this.questionCount) || other.questionCount == _this.questionCount)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.isHost, _this.isHost) || other.isHost == _this.isHost)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.subjectKey, _this.subjectKey) || other.subjectKey == _this.subjectKey)&&(identical(other.opponent, _this.opponent) || other.opponent == _this.opponent));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as MatchTicket;
  return Object.hash(runtimeType,_this.matchId,_this.code,_this.questionCount,_this.status,_this.isHost,_this.createdAt,_this.subjectKey,_this.opponent);
}

@override
String toString() {
  final _this = this as MatchTicket;
  return 'MatchTicket(matchId: ${_this.matchId}, code: ${_this.code}, questionCount: ${_this.questionCount}, status: ${_this.status}, isHost: ${_this.isHost}, createdAt: ${_this.createdAt}, subjectKey: ${_this.subjectKey}, opponent: ${_this.opponent})';
}


}

/// @nodoc
abstract mixin class $MatchTicketCopyWith<$Res>  {
  factory $MatchTicketCopyWith(MatchTicket value, $Res Function(MatchTicket) _then) = _$MatchTicketCopyWithImpl;
@useResult
$Res call({
 String matchId, String code, int questionCount, String status, bool isHost, DateTime createdAt, String? subjectKey, BattleOpponent? opponent
});


$BattleOpponentCopyWith<$Res>? get opponent;

}
/// @nodoc
class _$MatchTicketCopyWithImpl<$Res>
    implements $MatchTicketCopyWith<$Res> {
  _$MatchTicketCopyWithImpl(this._self, this._then);

  final MatchTicket _self;
  final $Res Function(MatchTicket) _then;

/// Create a copy of MatchTicket
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? matchId = null,Object? code = null,Object? questionCount = null,Object? status = null,Object? isHost = null,Object? createdAt = null,Object? subjectKey = freezed,Object? opponent = freezed,}) {
  return _then(MatchTicket(
matchId: null == matchId ? _self.matchId : matchId // ignore: cast_nullable_to_non_nullable
as String,code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,questionCount: null == questionCount ? _self.questionCount : questionCount // ignore: cast_nullable_to_non_nullable
as int,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as String,isHost: null == isHost ? _self.isHost : isHost // ignore: cast_nullable_to_non_nullable
as bool,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,subjectKey: freezed == subjectKey ? _self.subjectKey : subjectKey // ignore: cast_nullable_to_non_nullable
as String?,opponent: freezed == opponent ? _self.opponent : opponent // ignore: cast_nullable_to_non_nullable
as BattleOpponent?,
  ));
}
/// Create a copy of MatchTicket
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$BattleOpponentCopyWith<$Res>? get opponent {
    if (_self.opponent == null) {
    return null;
  }

  return $BattleOpponentCopyWith<$Res>(_self.opponent!, (value) {
    return _then(_self.copyWith(opponent: value));
  });
}
}


/// Adds pattern-matching-related methods to [MatchTicket].
extension MatchTicketPatterns on MatchTicket {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _MatchTicket value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _MatchTicket() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _MatchTicket value)  $default,){
final _that = this;
switch (_that) {
case _MatchTicket():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _MatchTicket value)?  $default,){
final _that = this;
switch (_that) {
case _MatchTicket() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String matchId,  String code,  int questionCount,  String status,  bool isHost,  DateTime createdAt,  String? subjectKey,  BattleOpponent? opponent)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _MatchTicket() when $default != null:
return $default(_that.matchId,_that.code,_that.questionCount,_that.status,_that.isHost,_that.createdAt,_that.subjectKey,_that.opponent);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String matchId,  String code,  int questionCount,  String status,  bool isHost,  DateTime createdAt,  String? subjectKey,  BattleOpponent? opponent)  $default,) {final _that = this;
switch (_that) {
case _MatchTicket():
return $default(_that.matchId,_that.code,_that.questionCount,_that.status,_that.isHost,_that.createdAt,_that.subjectKey,_that.opponent);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String matchId,  String code,  int questionCount,  String status,  bool isHost,  DateTime createdAt,  String? subjectKey,  BattleOpponent? opponent)?  $default,) {final _that = this;
switch (_that) {
case _MatchTicket() when $default != null:
return $default(_that.matchId,_that.code,_that.questionCount,_that.status,_that.isHost,_that.createdAt,_that.subjectKey,_that.opponent);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _MatchTicket implements MatchTicket {
  const _MatchTicket({required this.matchId, required this.code, required this.questionCount, required this.status, required this.isHost, required this.createdAt, this.subjectKey, this.opponent});
  factory _MatchTicket.fromJson(Map<String, dynamic> json) => _$MatchTicketFromJson(json);

@override final  String matchId;
@override final  String code;
@override final  int questionCount;
@override final  String status;
@override final  bool isHost;
@override final  DateTime createdAt;
@override final  String? subjectKey;
@override final  BattleOpponent? opponent;

/// Create a copy of MatchTicket
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$MatchTicketCopyWith<_MatchTicket> get copyWith => __$MatchTicketCopyWithImpl<_MatchTicket>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$MatchTicketToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _MatchTicket&&(identical(other.matchId, matchId) || other.matchId == matchId)&&(identical(other.code, code) || other.code == code)&&(identical(other.questionCount, questionCount) || other.questionCount == questionCount)&&(identical(other.status, status) || other.status == status)&&(identical(other.isHost, isHost) || other.isHost == isHost)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.subjectKey, subjectKey) || other.subjectKey == subjectKey)&&(identical(other.opponent, opponent) || other.opponent == opponent));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,matchId,code,questionCount,status,isHost,createdAt,subjectKey,opponent);
}

@override
String toString() {
    return 'MatchTicket(matchId: $matchId, code: $code, questionCount: $questionCount, status: $status, isHost: $isHost, createdAt: $createdAt, subjectKey: $subjectKey, opponent: $opponent)';
}


}

/// @nodoc
abstract mixin class _$MatchTicketCopyWith<$Res> implements $MatchTicketCopyWith<$Res> {
  factory _$MatchTicketCopyWith(_MatchTicket value, $Res Function(_MatchTicket) _then) = __$MatchTicketCopyWithImpl;
@override @useResult
$Res call({
 String matchId, String code, int questionCount, String status, bool isHost, DateTime createdAt, String? subjectKey, BattleOpponent? opponent
});


@override $BattleOpponentCopyWith<$Res>? get opponent;

}
/// @nodoc
class __$MatchTicketCopyWithImpl<$Res>
    implements _$MatchTicketCopyWith<$Res> {
  __$MatchTicketCopyWithImpl(this._self, this._then);

  final _MatchTicket _self;
  final $Res Function(_MatchTicket) _then;

/// Create a copy of MatchTicket
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? matchId = null,Object? code = null,Object? questionCount = null,Object? status = null,Object? isHost = null,Object? createdAt = null,Object? subjectKey = freezed,Object? opponent = freezed,}) {
  return _then(_MatchTicket(
matchId: null == matchId ? _self.matchId : matchId // ignore: cast_nullable_to_non_nullable
as String,code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,questionCount: null == questionCount ? _self.questionCount : questionCount // ignore: cast_nullable_to_non_nullable
as int,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as String,isHost: null == isHost ? _self.isHost : isHost // ignore: cast_nullable_to_non_nullable
as bool,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,subjectKey: freezed == subjectKey ? _self.subjectKey : subjectKey // ignore: cast_nullable_to_non_nullable
as String?,opponent: freezed == opponent ? _self.opponent : opponent // ignore: cast_nullable_to_non_nullable
as BattleOpponent?,
  ));
}

/// Create a copy of MatchTicket
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$BattleOpponentCopyWith<$Res>? get opponent {
    if (_self.opponent == null) {
    return null;
  }

  return $BattleOpponentCopyWith<$Res>(_self.opponent!, (value) {
    return _then(_self.copyWith(opponent: value));
  });
}
}


/// @nodoc
mixin _$MyMatch {

 String get matchId; String get code; String get status; DateTime get createdAt; int get myScore; String? get subjectKey; String? get endReason; DateTime? get finishedAt; BattleOpponent? get opponent; int? get opponentScore; String? get outcome;
/// Create a copy of MyMatch
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$MyMatchCopyWith<MyMatch> get copyWith => _$MyMatchCopyWithImpl<MyMatch>(this as MyMatch, _$identity);

  /// Serializes this MyMatch to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as MyMatch;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is MyMatch&&(identical(other.matchId, _this.matchId) || other.matchId == _this.matchId)&&(identical(other.code, _this.code) || other.code == _this.code)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.myScore, _this.myScore) || other.myScore == _this.myScore)&&(identical(other.subjectKey, _this.subjectKey) || other.subjectKey == _this.subjectKey)&&(identical(other.endReason, _this.endReason) || other.endReason == _this.endReason)&&(identical(other.finishedAt, _this.finishedAt) || other.finishedAt == _this.finishedAt)&&(identical(other.opponent, _this.opponent) || other.opponent == _this.opponent)&&(identical(other.opponentScore, _this.opponentScore) || other.opponentScore == _this.opponentScore)&&(identical(other.outcome, _this.outcome) || other.outcome == _this.outcome));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as MyMatch;
  return Object.hash(runtimeType,_this.matchId,_this.code,_this.status,_this.createdAt,_this.myScore,_this.subjectKey,_this.endReason,_this.finishedAt,_this.opponent,_this.opponentScore,_this.outcome);
}

@override
String toString() {
  final _this = this as MyMatch;
  return 'MyMatch(matchId: ${_this.matchId}, code: ${_this.code}, status: ${_this.status}, createdAt: ${_this.createdAt}, myScore: ${_this.myScore}, subjectKey: ${_this.subjectKey}, endReason: ${_this.endReason}, finishedAt: ${_this.finishedAt}, opponent: ${_this.opponent}, opponentScore: ${_this.opponentScore}, outcome: ${_this.outcome})';
}


}

/// @nodoc
abstract mixin class $MyMatchCopyWith<$Res>  {
  factory $MyMatchCopyWith(MyMatch value, $Res Function(MyMatch) _then) = _$MyMatchCopyWithImpl;
@useResult
$Res call({
 String matchId, String code, String status, DateTime createdAt, int myScore, String? subjectKey, String? endReason, DateTime? finishedAt, BattleOpponent? opponent, int? opponentScore, String? outcome
});


$BattleOpponentCopyWith<$Res>? get opponent;

}
/// @nodoc
class _$MyMatchCopyWithImpl<$Res>
    implements $MyMatchCopyWith<$Res> {
  _$MyMatchCopyWithImpl(this._self, this._then);

  final MyMatch _self;
  final $Res Function(MyMatch) _then;

/// Create a copy of MyMatch
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? matchId = null,Object? code = null,Object? status = null,Object? createdAt = null,Object? myScore = null,Object? subjectKey = freezed,Object? endReason = freezed,Object? finishedAt = freezed,Object? opponent = freezed,Object? opponentScore = freezed,Object? outcome = freezed,}) {
  return _then(MyMatch(
matchId: null == matchId ? _self.matchId : matchId // ignore: cast_nullable_to_non_nullable
as String,code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as String,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,myScore: null == myScore ? _self.myScore : myScore // ignore: cast_nullable_to_non_nullable
as int,subjectKey: freezed == subjectKey ? _self.subjectKey : subjectKey // ignore: cast_nullable_to_non_nullable
as String?,endReason: freezed == endReason ? _self.endReason : endReason // ignore: cast_nullable_to_non_nullable
as String?,finishedAt: freezed == finishedAt ? _self.finishedAt : finishedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,opponent: freezed == opponent ? _self.opponent : opponent // ignore: cast_nullable_to_non_nullable
as BattleOpponent?,opponentScore: freezed == opponentScore ? _self.opponentScore : opponentScore // ignore: cast_nullable_to_non_nullable
as int?,outcome: freezed == outcome ? _self.outcome : outcome // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}
/// Create a copy of MyMatch
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$BattleOpponentCopyWith<$Res>? get opponent {
    if (_self.opponent == null) {
    return null;
  }

  return $BattleOpponentCopyWith<$Res>(_self.opponent!, (value) {
    return _then(_self.copyWith(opponent: value));
  });
}
}


/// Adds pattern-matching-related methods to [MyMatch].
extension MyMatchPatterns on MyMatch {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _MyMatch value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _MyMatch() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _MyMatch value)  $default,){
final _that = this;
switch (_that) {
case _MyMatch():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _MyMatch value)?  $default,){
final _that = this;
switch (_that) {
case _MyMatch() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String matchId,  String code,  String status,  DateTime createdAt,  int myScore,  String? subjectKey,  String? endReason,  DateTime? finishedAt,  BattleOpponent? opponent,  int? opponentScore,  String? outcome)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _MyMatch() when $default != null:
return $default(_that.matchId,_that.code,_that.status,_that.createdAt,_that.myScore,_that.subjectKey,_that.endReason,_that.finishedAt,_that.opponent,_that.opponentScore,_that.outcome);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String matchId,  String code,  String status,  DateTime createdAt,  int myScore,  String? subjectKey,  String? endReason,  DateTime? finishedAt,  BattleOpponent? opponent,  int? opponentScore,  String? outcome)  $default,) {final _that = this;
switch (_that) {
case _MyMatch():
return $default(_that.matchId,_that.code,_that.status,_that.createdAt,_that.myScore,_that.subjectKey,_that.endReason,_that.finishedAt,_that.opponent,_that.opponentScore,_that.outcome);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String matchId,  String code,  String status,  DateTime createdAt,  int myScore,  String? subjectKey,  String? endReason,  DateTime? finishedAt,  BattleOpponent? opponent,  int? opponentScore,  String? outcome)?  $default,) {final _that = this;
switch (_that) {
case _MyMatch() when $default != null:
return $default(_that.matchId,_that.code,_that.status,_that.createdAt,_that.myScore,_that.subjectKey,_that.endReason,_that.finishedAt,_that.opponent,_that.opponentScore,_that.outcome);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _MyMatch extends MyMatch {
  const _MyMatch({required this.matchId, required this.code, required this.status, required this.createdAt, required this.myScore, this.subjectKey, this.endReason, this.finishedAt, this.opponent, this.opponentScore, this.outcome}): super._();
  factory _MyMatch.fromJson(Map<String, dynamic> json) => _$MyMatchFromJson(json);

@override final  String matchId;
@override final  String code;
@override final  String status;
@override final  DateTime createdAt;
@override final  int myScore;
@override final  String? subjectKey;
@override final  String? endReason;
@override final  DateTime? finishedAt;
@override final  BattleOpponent? opponent;
@override final  int? opponentScore;
@override final  String? outcome;

/// Create a copy of MyMatch
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$MyMatchCopyWith<_MyMatch> get copyWith => __$MyMatchCopyWithImpl<_MyMatch>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$MyMatchToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _MyMatch&&(identical(other.matchId, matchId) || other.matchId == matchId)&&(identical(other.code, code) || other.code == code)&&(identical(other.status, status) || other.status == status)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.myScore, myScore) || other.myScore == myScore)&&(identical(other.subjectKey, subjectKey) || other.subjectKey == subjectKey)&&(identical(other.endReason, endReason) || other.endReason == endReason)&&(identical(other.finishedAt, finishedAt) || other.finishedAt == finishedAt)&&(identical(other.opponent, opponent) || other.opponent == opponent)&&(identical(other.opponentScore, opponentScore) || other.opponentScore == opponentScore)&&(identical(other.outcome, outcome) || other.outcome == outcome));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,matchId,code,status,createdAt,myScore,subjectKey,endReason,finishedAt,opponent,opponentScore,outcome);
}

@override
String toString() {
    return 'MyMatch(matchId: $matchId, code: $code, status: $status, createdAt: $createdAt, myScore: $myScore, subjectKey: $subjectKey, endReason: $endReason, finishedAt: $finishedAt, opponent: $opponent, opponentScore: $opponentScore, outcome: $outcome)';
}


}

/// @nodoc
abstract mixin class _$MyMatchCopyWith<$Res> implements $MyMatchCopyWith<$Res> {
  factory _$MyMatchCopyWith(_MyMatch value, $Res Function(_MyMatch) _then) = __$MyMatchCopyWithImpl;
@override @useResult
$Res call({
 String matchId, String code, String status, DateTime createdAt, int myScore, String? subjectKey, String? endReason, DateTime? finishedAt, BattleOpponent? opponent, int? opponentScore, String? outcome
});


@override $BattleOpponentCopyWith<$Res>? get opponent;

}
/// @nodoc
class __$MyMatchCopyWithImpl<$Res>
    implements _$MyMatchCopyWith<$Res> {
  __$MyMatchCopyWithImpl(this._self, this._then);

  final _MyMatch _self;
  final $Res Function(_MyMatch) _then;

/// Create a copy of MyMatch
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? matchId = null,Object? code = null,Object? status = null,Object? createdAt = null,Object? myScore = null,Object? subjectKey = freezed,Object? endReason = freezed,Object? finishedAt = freezed,Object? opponent = freezed,Object? opponentScore = freezed,Object? outcome = freezed,}) {
  return _then(_MyMatch(
matchId: null == matchId ? _self.matchId : matchId // ignore: cast_nullable_to_non_nullable
as String,code: null == code ? _self.code : code // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as String,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,myScore: null == myScore ? _self.myScore : myScore // ignore: cast_nullable_to_non_nullable
as int,subjectKey: freezed == subjectKey ? _self.subjectKey : subjectKey // ignore: cast_nullable_to_non_nullable
as String?,endReason: freezed == endReason ? _self.endReason : endReason // ignore: cast_nullable_to_non_nullable
as String?,finishedAt: freezed == finishedAt ? _self.finishedAt : finishedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,opponent: freezed == opponent ? _self.opponent : opponent // ignore: cast_nullable_to_non_nullable
as BattleOpponent?,opponentScore: freezed == opponentScore ? _self.opponentScore : opponentScore // ignore: cast_nullable_to_non_nullable
as int?,outcome: freezed == outcome ? _self.outcome : outcome // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

/// Create a copy of MyMatch
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$BattleOpponentCopyWith<$Res>? get opponent {
    if (_self.opponent == null) {
    return null;
  }

  return $BattleOpponentCopyWith<$Res>(_self.opponent!, (value) {
    return _then(_self.copyWith(opponent: value));
  });
}
}


/// @nodoc
mixin _$LeaderboardEntry {

 int get rank; String get displayName; int get wins; int get matches; int get totalScore; bool get isMe;
/// Create a copy of LeaderboardEntry
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$LeaderboardEntryCopyWith<LeaderboardEntry> get copyWith => _$LeaderboardEntryCopyWithImpl<LeaderboardEntry>(this as LeaderboardEntry, _$identity);

  /// Serializes this LeaderboardEntry to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as LeaderboardEntry;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is LeaderboardEntry&&(identical(other.rank, _this.rank) || other.rank == _this.rank)&&(identical(other.displayName, _this.displayName) || other.displayName == _this.displayName)&&(identical(other.wins, _this.wins) || other.wins == _this.wins)&&(identical(other.matches, _this.matches) || other.matches == _this.matches)&&(identical(other.totalScore, _this.totalScore) || other.totalScore == _this.totalScore)&&(identical(other.isMe, _this.isMe) || other.isMe == _this.isMe));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as LeaderboardEntry;
  return Object.hash(runtimeType,_this.rank,_this.displayName,_this.wins,_this.matches,_this.totalScore,_this.isMe);
}

@override
String toString() {
  final _this = this as LeaderboardEntry;
  return 'LeaderboardEntry(rank: ${_this.rank}, displayName: ${_this.displayName}, wins: ${_this.wins}, matches: ${_this.matches}, totalScore: ${_this.totalScore}, isMe: ${_this.isMe})';
}


}

/// @nodoc
abstract mixin class $LeaderboardEntryCopyWith<$Res>  {
  factory $LeaderboardEntryCopyWith(LeaderboardEntry value, $Res Function(LeaderboardEntry) _then) = _$LeaderboardEntryCopyWithImpl;
@useResult
$Res call({
 int rank, String displayName, int wins, int matches, int totalScore, bool isMe
});




}
/// @nodoc
class _$LeaderboardEntryCopyWithImpl<$Res>
    implements $LeaderboardEntryCopyWith<$Res> {
  _$LeaderboardEntryCopyWithImpl(this._self, this._then);

  final LeaderboardEntry _self;
  final $Res Function(LeaderboardEntry) _then;

/// Create a copy of LeaderboardEntry
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? rank = null,Object? displayName = null,Object? wins = null,Object? matches = null,Object? totalScore = null,Object? isMe = null,}) {
  return _then(LeaderboardEntry(
rank: null == rank ? _self.rank : rank // ignore: cast_nullable_to_non_nullable
as int,displayName: null == displayName ? _self.displayName : displayName // ignore: cast_nullable_to_non_nullable
as String,wins: null == wins ? _self.wins : wins // ignore: cast_nullable_to_non_nullable
as int,matches: null == matches ? _self.matches : matches // ignore: cast_nullable_to_non_nullable
as int,totalScore: null == totalScore ? _self.totalScore : totalScore // ignore: cast_nullable_to_non_nullable
as int,isMe: null == isMe ? _self.isMe : isMe // ignore: cast_nullable_to_non_nullable
as bool,
  ));
}

}


/// Adds pattern-matching-related methods to [LeaderboardEntry].
extension LeaderboardEntryPatterns on LeaderboardEntry {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _LeaderboardEntry value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _LeaderboardEntry() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _LeaderboardEntry value)  $default,){
final _that = this;
switch (_that) {
case _LeaderboardEntry():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _LeaderboardEntry value)?  $default,){
final _that = this;
switch (_that) {
case _LeaderboardEntry() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int rank,  String displayName,  int wins,  int matches,  int totalScore,  bool isMe)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _LeaderboardEntry() when $default != null:
return $default(_that.rank,_that.displayName,_that.wins,_that.matches,_that.totalScore,_that.isMe);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int rank,  String displayName,  int wins,  int matches,  int totalScore,  bool isMe)  $default,) {final _that = this;
switch (_that) {
case _LeaderboardEntry():
return $default(_that.rank,_that.displayName,_that.wins,_that.matches,_that.totalScore,_that.isMe);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int rank,  String displayName,  int wins,  int matches,  int totalScore,  bool isMe)?  $default,) {final _that = this;
switch (_that) {
case _LeaderboardEntry() when $default != null:
return $default(_that.rank,_that.displayName,_that.wins,_that.matches,_that.totalScore,_that.isMe);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _LeaderboardEntry implements LeaderboardEntry {
  const _LeaderboardEntry({required this.rank, required this.displayName, required this.wins, required this.matches, required this.totalScore, this.isMe = false});
  factory _LeaderboardEntry.fromJson(Map<String, dynamic> json) => _$LeaderboardEntryFromJson(json);

@override final  int rank;
@override final  String displayName;
@override final  int wins;
@override final  int matches;
@override final  int totalScore;
@override@JsonKey() final  bool isMe;

/// Create a copy of LeaderboardEntry
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$LeaderboardEntryCopyWith<_LeaderboardEntry> get copyWith => __$LeaderboardEntryCopyWithImpl<_LeaderboardEntry>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$LeaderboardEntryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _LeaderboardEntry&&(identical(other.rank, rank) || other.rank == rank)&&(identical(other.displayName, displayName) || other.displayName == displayName)&&(identical(other.wins, wins) || other.wins == wins)&&(identical(other.matches, matches) || other.matches == matches)&&(identical(other.totalScore, totalScore) || other.totalScore == totalScore)&&(identical(other.isMe, isMe) || other.isMe == isMe));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,rank,displayName,wins,matches,totalScore,isMe);
}

@override
String toString() {
    return 'LeaderboardEntry(rank: $rank, displayName: $displayName, wins: $wins, matches: $matches, totalScore: $totalScore, isMe: $isMe)';
}


}

/// @nodoc
abstract mixin class _$LeaderboardEntryCopyWith<$Res> implements $LeaderboardEntryCopyWith<$Res> {
  factory _$LeaderboardEntryCopyWith(_LeaderboardEntry value, $Res Function(_LeaderboardEntry) _then) = __$LeaderboardEntryCopyWithImpl;
@override @useResult
$Res call({
 int rank, String displayName, int wins, int matches, int totalScore, bool isMe
});




}
/// @nodoc
class __$LeaderboardEntryCopyWithImpl<$Res>
    implements _$LeaderboardEntryCopyWith<$Res> {
  __$LeaderboardEntryCopyWithImpl(this._self, this._then);

  final _LeaderboardEntry _self;
  final $Res Function(_LeaderboardEntry) _then;

/// Create a copy of LeaderboardEntry
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? rank = null,Object? displayName = null,Object? wins = null,Object? matches = null,Object? totalScore = null,Object? isMe = null,}) {
  return _then(_LeaderboardEntry(
rank: null == rank ? _self.rank : rank // ignore: cast_nullable_to_non_nullable
as int,displayName: null == displayName ? _self.displayName : displayName // ignore: cast_nullable_to_non_nullable
as String,wins: null == wins ? _self.wins : wins // ignore: cast_nullable_to_non_nullable
as int,matches: null == matches ? _self.matches : matches // ignore: cast_nullable_to_non_nullable
as int,totalScore: null == totalScore ? _self.totalScore : totalScore // ignore: cast_nullable_to_non_nullable
as int,isMe: null == isMe ? _self.isMe : isMe // ignore: cast_nullable_to_non_nullable
as bool,
  ));
}


}

// dart format on
