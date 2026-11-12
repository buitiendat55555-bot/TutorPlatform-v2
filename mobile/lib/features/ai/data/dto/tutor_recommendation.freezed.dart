// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'tutor_recommendation.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$TutorNeedFilters {

 String? get subjectId; String? get subject; String? get gradeLevelId; String? get gradeLevel; TeachingMode? get mode; num? get maxHourlyRate; String? get area;
/// Create a copy of TutorNeedFilters
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorNeedFiltersCopyWith<TutorNeedFilters> get copyWith => _$TutorNeedFiltersCopyWithImpl<TutorNeedFilters>(this as TutorNeedFilters, _$identity);

  /// Serializes this TutorNeedFilters to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as TutorNeedFilters;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorNeedFilters&&(identical(other.subjectId, _this.subjectId) || other.subjectId == _this.subjectId)&&(identical(other.subject, _this.subject) || other.subject == _this.subject)&&(identical(other.gradeLevelId, _this.gradeLevelId) || other.gradeLevelId == _this.gradeLevelId)&&(identical(other.gradeLevel, _this.gradeLevel) || other.gradeLevel == _this.gradeLevel)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&(identical(other.maxHourlyRate, _this.maxHourlyRate) || other.maxHourlyRate == _this.maxHourlyRate)&&(identical(other.area, _this.area) || other.area == _this.area));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as TutorNeedFilters;
  return Object.hash(runtimeType,_this.subjectId,_this.subject,_this.gradeLevelId,_this.gradeLevel,_this.mode,_this.maxHourlyRate,_this.area);
}

@override
String toString() {
  final _this = this as TutorNeedFilters;
  return 'TutorNeedFilters(subjectId: ${_this.subjectId}, subject: ${_this.subject}, gradeLevelId: ${_this.gradeLevelId}, gradeLevel: ${_this.gradeLevel}, mode: ${_this.mode}, maxHourlyRate: ${_this.maxHourlyRate}, area: ${_this.area})';
}


}

/// @nodoc
abstract mixin class $TutorNeedFiltersCopyWith<$Res>  {
  factory $TutorNeedFiltersCopyWith(TutorNeedFilters value, $Res Function(TutorNeedFilters) _then) = _$TutorNeedFiltersCopyWithImpl;
@useResult
$Res call({
 String? subjectId, String? subject, String? gradeLevelId, String? gradeLevel, TeachingMode? mode, num? maxHourlyRate, String? area
});




}
/// @nodoc
class _$TutorNeedFiltersCopyWithImpl<$Res>
    implements $TutorNeedFiltersCopyWith<$Res> {
  _$TutorNeedFiltersCopyWithImpl(this._self, this._then);

  final TutorNeedFilters _self;
  final $Res Function(TutorNeedFilters) _then;

/// Create a copy of TutorNeedFilters
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? subjectId = freezed,Object? subject = freezed,Object? gradeLevelId = freezed,Object? gradeLevel = freezed,Object? mode = freezed,Object? maxHourlyRate = freezed,Object? area = freezed,}) {
  return _then(TutorNeedFilters(
subjectId: freezed == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String?,subject: freezed == subject ? _self.subject : subject // ignore: cast_nullable_to_non_nullable
as String?,gradeLevelId: freezed == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String?,gradeLevel: freezed == gradeLevel ? _self.gradeLevel : gradeLevel // ignore: cast_nullable_to_non_nullable
as String?,mode: freezed == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as TeachingMode?,maxHourlyRate: freezed == maxHourlyRate ? _self.maxHourlyRate : maxHourlyRate // ignore: cast_nullable_to_non_nullable
as num?,area: freezed == area ? _self.area : area // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [TutorNeedFilters].
extension TutorNeedFiltersPatterns on TutorNeedFilters {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorNeedFilters value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorNeedFilters() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorNeedFilters value)  $default,){
final _that = this;
switch (_that) {
case _TutorNeedFilters():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorNeedFilters value)?  $default,){
final _that = this;
switch (_that) {
case _TutorNeedFilters() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String? subjectId,  String? subject,  String? gradeLevelId,  String? gradeLevel,  TeachingMode? mode,  num? maxHourlyRate,  String? area)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorNeedFilters() when $default != null:
return $default(_that.subjectId,_that.subject,_that.gradeLevelId,_that.gradeLevel,_that.mode,_that.maxHourlyRate,_that.area);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String? subjectId,  String? subject,  String? gradeLevelId,  String? gradeLevel,  TeachingMode? mode,  num? maxHourlyRate,  String? area)  $default,) {final _that = this;
switch (_that) {
case _TutorNeedFilters():
return $default(_that.subjectId,_that.subject,_that.gradeLevelId,_that.gradeLevel,_that.mode,_that.maxHourlyRate,_that.area);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String? subjectId,  String? subject,  String? gradeLevelId,  String? gradeLevel,  TeachingMode? mode,  num? maxHourlyRate,  String? area)?  $default,) {final _that = this;
switch (_that) {
case _TutorNeedFilters() when $default != null:
return $default(_that.subjectId,_that.subject,_that.gradeLevelId,_that.gradeLevel,_that.mode,_that.maxHourlyRate,_that.area);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _TutorNeedFilters implements TutorNeedFilters {
  const _TutorNeedFilters({this.subjectId, this.subject, this.gradeLevelId, this.gradeLevel, this.mode, this.maxHourlyRate, this.area});
  factory _TutorNeedFilters.fromJson(Map<String, dynamic> json) => _$TutorNeedFiltersFromJson(json);

@override final  String? subjectId;
@override final  String? subject;
@override final  String? gradeLevelId;
@override final  String? gradeLevel;
@override final  TeachingMode? mode;
@override final  num? maxHourlyRate;
@override final  String? area;

/// Create a copy of TutorNeedFilters
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorNeedFiltersCopyWith<_TutorNeedFilters> get copyWith => __$TutorNeedFiltersCopyWithImpl<_TutorNeedFilters>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$TutorNeedFiltersToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorNeedFilters&&(identical(other.subjectId, subjectId) || other.subjectId == subjectId)&&(identical(other.subject, subject) || other.subject == subject)&&(identical(other.gradeLevelId, gradeLevelId) || other.gradeLevelId == gradeLevelId)&&(identical(other.gradeLevel, gradeLevel) || other.gradeLevel == gradeLevel)&&(identical(other.mode, mode) || other.mode == mode)&&(identical(other.maxHourlyRate, maxHourlyRate) || other.maxHourlyRate == maxHourlyRate)&&(identical(other.area, area) || other.area == area));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,subjectId,subject,gradeLevelId,gradeLevel,mode,maxHourlyRate,area);
}

@override
String toString() {
    return 'TutorNeedFilters(subjectId: $subjectId, subject: $subject, gradeLevelId: $gradeLevelId, gradeLevel: $gradeLevel, mode: $mode, maxHourlyRate: $maxHourlyRate, area: $area)';
}


}

/// @nodoc
abstract mixin class _$TutorNeedFiltersCopyWith<$Res> implements $TutorNeedFiltersCopyWith<$Res> {
  factory _$TutorNeedFiltersCopyWith(_TutorNeedFilters value, $Res Function(_TutorNeedFilters) _then) = __$TutorNeedFiltersCopyWithImpl;
@override @useResult
$Res call({
 String? subjectId, String? subject, String? gradeLevelId, String? gradeLevel, TeachingMode? mode, num? maxHourlyRate, String? area
});




}
/// @nodoc
class __$TutorNeedFiltersCopyWithImpl<$Res>
    implements _$TutorNeedFiltersCopyWith<$Res> {
  __$TutorNeedFiltersCopyWithImpl(this._self, this._then);

  final _TutorNeedFilters _self;
  final $Res Function(_TutorNeedFilters) _then;

/// Create a copy of TutorNeedFilters
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? subjectId = freezed,Object? subject = freezed,Object? gradeLevelId = freezed,Object? gradeLevel = freezed,Object? mode = freezed,Object? maxHourlyRate = freezed,Object? area = freezed,}) {
  return _then(_TutorNeedFilters(
subjectId: freezed == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String?,subject: freezed == subject ? _self.subject : subject // ignore: cast_nullable_to_non_nullable
as String?,gradeLevelId: freezed == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String?,gradeLevel: freezed == gradeLevel ? _self.gradeLevel : gradeLevel // ignore: cast_nullable_to_non_nullable
as String?,mode: freezed == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as TeachingMode?,maxHourlyRate: freezed == maxHourlyRate ? _self.maxHourlyRate : maxHourlyRate // ignore: cast_nullable_to_non_nullable
as num?,area: freezed == area ? _self.area : area // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}


/// @nodoc
mixin _$TutorRecommendation {

 TutorSummary get tutor; List<String> get matchReasons;
/// Create a copy of TutorRecommendation
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorRecommendationCopyWith<TutorRecommendation> get copyWith => _$TutorRecommendationCopyWithImpl<TutorRecommendation>(this as TutorRecommendation, _$identity);

  /// Serializes this TutorRecommendation to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as TutorRecommendation;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorRecommendation&&(identical(other.tutor, _this.tutor) || other.tutor == _this.tutor)&&const DeepCollectionEquality().equals(other.matchReasons, _this.matchReasons));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as TutorRecommendation;
  return Object.hash(runtimeType,_this.tutor,const DeepCollectionEquality().hash(_this.matchReasons));
}

@override
String toString() {
  final _this = this as TutorRecommendation;
  return 'TutorRecommendation(tutor: ${_this.tutor}, matchReasons: ${_this.matchReasons})';
}


}

/// @nodoc
abstract mixin class $TutorRecommendationCopyWith<$Res>  {
  factory $TutorRecommendationCopyWith(TutorRecommendation value, $Res Function(TutorRecommendation) _then) = _$TutorRecommendationCopyWithImpl;
@useResult
$Res call({
 TutorSummary tutor, List<String> matchReasons
});


$TutorSummaryCopyWith<$Res> get tutor;

}
/// @nodoc
class _$TutorRecommendationCopyWithImpl<$Res>
    implements $TutorRecommendationCopyWith<$Res> {
  _$TutorRecommendationCopyWithImpl(this._self, this._then);

  final TutorRecommendation _self;
  final $Res Function(TutorRecommendation) _then;

/// Create a copy of TutorRecommendation
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? tutor = null,Object? matchReasons = null,}) {
  return _then(TutorRecommendation(
tutor: null == tutor ? _self.tutor : tutor // ignore: cast_nullable_to_non_nullable
as TutorSummary,matchReasons: null == matchReasons ? _self.matchReasons : matchReasons // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}
/// Create a copy of TutorRecommendation
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$TutorSummaryCopyWith<$Res> get tutor {
  
  return $TutorSummaryCopyWith<$Res>(_self.tutor, (value) {
    return _then(_self.copyWith(tutor: value));
  });
}
}


/// Adds pattern-matching-related methods to [TutorRecommendation].
extension TutorRecommendationPatterns on TutorRecommendation {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorRecommendation value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorRecommendation() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorRecommendation value)  $default,){
final _that = this;
switch (_that) {
case _TutorRecommendation():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorRecommendation value)?  $default,){
final _that = this;
switch (_that) {
case _TutorRecommendation() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( TutorSummary tutor,  List<String> matchReasons)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorRecommendation() when $default != null:
return $default(_that.tutor,_that.matchReasons);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( TutorSummary tutor,  List<String> matchReasons)  $default,) {final _that = this;
switch (_that) {
case _TutorRecommendation():
return $default(_that.tutor,_that.matchReasons);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( TutorSummary tutor,  List<String> matchReasons)?  $default,) {final _that = this;
switch (_that) {
case _TutorRecommendation() when $default != null:
return $default(_that.tutor,_that.matchReasons);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _TutorRecommendation implements TutorRecommendation {
  const _TutorRecommendation({required this.tutor,  List<String> matchReasons = const <String>[]}): _matchReasons = matchReasons;
  factory _TutorRecommendation.fromJson(Map<String, dynamic> json) => _$TutorRecommendationFromJson(json);

@override final  TutorSummary tutor;
 final  List<String> _matchReasons;
@override@JsonKey() List<String> get matchReasons {
  if (_matchReasons is EqualUnmodifiableListView) return _matchReasons;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_matchReasons);
}


/// Create a copy of TutorRecommendation
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorRecommendationCopyWith<_TutorRecommendation> get copyWith => __$TutorRecommendationCopyWithImpl<_TutorRecommendation>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$TutorRecommendationToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorRecommendation&&(identical(other.tutor, tutor) || other.tutor == tutor)&&const DeepCollectionEquality().equals(other.matchReasons, _matchReasons));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,tutor,const DeepCollectionEquality().hash(_matchReasons));
}

@override
String toString() {
    return 'TutorRecommendation(tutor: $tutor, matchReasons: $matchReasons)';
}


}

/// @nodoc
abstract mixin class _$TutorRecommendationCopyWith<$Res> implements $TutorRecommendationCopyWith<$Res> {
  factory _$TutorRecommendationCopyWith(_TutorRecommendation value, $Res Function(_TutorRecommendation) _then) = __$TutorRecommendationCopyWithImpl;
@override @useResult
$Res call({
 TutorSummary tutor, List<String> matchReasons
});


@override $TutorSummaryCopyWith<$Res> get tutor;

}
/// @nodoc
class __$TutorRecommendationCopyWithImpl<$Res>
    implements _$TutorRecommendationCopyWith<$Res> {
  __$TutorRecommendationCopyWithImpl(this._self, this._then);

  final _TutorRecommendation _self;
  final $Res Function(_TutorRecommendation) _then;

/// Create a copy of TutorRecommendation
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? tutor = null,Object? matchReasons = null,}) {
  return _then(_TutorRecommendation(
tutor: null == tutor ? _self.tutor : tutor // ignore: cast_nullable_to_non_nullable
as TutorSummary,matchReasons: null == matchReasons ? _self._matchReasons : matchReasons // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}

/// Create a copy of TutorRecommendation
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$TutorSummaryCopyWith<$Res> get tutor {
  
  return $TutorSummaryCopyWith<$Res>(_self.tutor, (value) {
    return _then(_self.copyWith(tutor: value));
  });
}
}


/// @nodoc
mixin _$TutorRecommendations {

 TutorNeedFilters get filters; List<TutorRecommendation> get items;
/// Create a copy of TutorRecommendations
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorRecommendationsCopyWith<TutorRecommendations> get copyWith => _$TutorRecommendationsCopyWithImpl<TutorRecommendations>(this as TutorRecommendations, _$identity);

  /// Serializes this TutorRecommendations to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as TutorRecommendations;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorRecommendations&&(identical(other.filters, _this.filters) || other.filters == _this.filters)&&const DeepCollectionEquality().equals(other.items, _this.items));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as TutorRecommendations;
  return Object.hash(runtimeType,_this.filters,const DeepCollectionEquality().hash(_this.items));
}

@override
String toString() {
  final _this = this as TutorRecommendations;
  return 'TutorRecommendations(filters: ${_this.filters}, items: ${_this.items})';
}


}

/// @nodoc
abstract mixin class $TutorRecommendationsCopyWith<$Res>  {
  factory $TutorRecommendationsCopyWith(TutorRecommendations value, $Res Function(TutorRecommendations) _then) = _$TutorRecommendationsCopyWithImpl;
@useResult
$Res call({
 TutorNeedFilters filters, List<TutorRecommendation> items
});


$TutorNeedFiltersCopyWith<$Res> get filters;

}
/// @nodoc
class _$TutorRecommendationsCopyWithImpl<$Res>
    implements $TutorRecommendationsCopyWith<$Res> {
  _$TutorRecommendationsCopyWithImpl(this._self, this._then);

  final TutorRecommendations _self;
  final $Res Function(TutorRecommendations) _then;

/// Create a copy of TutorRecommendations
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? filters = null,Object? items = null,}) {
  return _then(TutorRecommendations(
filters: null == filters ? _self.filters : filters // ignore: cast_nullable_to_non_nullable
as TutorNeedFilters,items: null == items ? _self.items : items // ignore: cast_nullable_to_non_nullable
as List<TutorRecommendation>,
  ));
}
/// Create a copy of TutorRecommendations
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$TutorNeedFiltersCopyWith<$Res> get filters {
  
  return $TutorNeedFiltersCopyWith<$Res>(_self.filters, (value) {
    return _then(_self.copyWith(filters: value));
  });
}
}


/// Adds pattern-matching-related methods to [TutorRecommendations].
extension TutorRecommendationsPatterns on TutorRecommendations {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorRecommendations value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorRecommendations() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorRecommendations value)  $default,){
final _that = this;
switch (_that) {
case _TutorRecommendations():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorRecommendations value)?  $default,){
final _that = this;
switch (_that) {
case _TutorRecommendations() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( TutorNeedFilters filters,  List<TutorRecommendation> items)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorRecommendations() when $default != null:
return $default(_that.filters,_that.items);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( TutorNeedFilters filters,  List<TutorRecommendation> items)  $default,) {final _that = this;
switch (_that) {
case _TutorRecommendations():
return $default(_that.filters,_that.items);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( TutorNeedFilters filters,  List<TutorRecommendation> items)?  $default,) {final _that = this;
switch (_that) {
case _TutorRecommendations() when $default != null:
return $default(_that.filters,_that.items);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _TutorRecommendations implements TutorRecommendations {
  const _TutorRecommendations({this.filters = const TutorNeedFilters(),  List<TutorRecommendation> items = const <TutorRecommendation>[]}): _items = items;
  factory _TutorRecommendations.fromJson(Map<String, dynamic> json) => _$TutorRecommendationsFromJson(json);

@override@JsonKey() final  TutorNeedFilters filters;
 final  List<TutorRecommendation> _items;
@override@JsonKey() List<TutorRecommendation> get items {
  if (_items is EqualUnmodifiableListView) return _items;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_items);
}


/// Create a copy of TutorRecommendations
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorRecommendationsCopyWith<_TutorRecommendations> get copyWith => __$TutorRecommendationsCopyWithImpl<_TutorRecommendations>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$TutorRecommendationsToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorRecommendations&&(identical(other.filters, filters) || other.filters == filters)&&const DeepCollectionEquality().equals(other.items, _items));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,filters,const DeepCollectionEquality().hash(_items));
}

@override
String toString() {
    return 'TutorRecommendations(filters: $filters, items: $items)';
}


}

/// @nodoc
abstract mixin class _$TutorRecommendationsCopyWith<$Res> implements $TutorRecommendationsCopyWith<$Res> {
  factory _$TutorRecommendationsCopyWith(_TutorRecommendations value, $Res Function(_TutorRecommendations) _then) = __$TutorRecommendationsCopyWithImpl;
@override @useResult
$Res call({
 TutorNeedFilters filters, List<TutorRecommendation> items
});


@override $TutorNeedFiltersCopyWith<$Res> get filters;

}
/// @nodoc
class __$TutorRecommendationsCopyWithImpl<$Res>
    implements _$TutorRecommendationsCopyWith<$Res> {
  __$TutorRecommendationsCopyWithImpl(this._self, this._then);

  final _TutorRecommendations _self;
  final $Res Function(_TutorRecommendations) _then;

/// Create a copy of TutorRecommendations
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? filters = null,Object? items = null,}) {
  return _then(_TutorRecommendations(
filters: null == filters ? _self.filters : filters // ignore: cast_nullable_to_non_nullable
as TutorNeedFilters,items: null == items ? _self._items : items // ignore: cast_nullable_to_non_nullable
as List<TutorRecommendation>,
  ));
}

/// Create a copy of TutorRecommendations
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$TutorNeedFiltersCopyWith<$Res> get filters {
  
  return $TutorNeedFiltersCopyWith<$Res>(_self.filters, (value) {
    return _then(_self.copyWith(filters: value));
  });
}
}

// dart format on
