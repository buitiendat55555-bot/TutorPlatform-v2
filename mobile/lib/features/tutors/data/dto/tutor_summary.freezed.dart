// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'tutor_summary.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$TutorSummary {

 String get id; String get fullName; TeachingMode get teachingMode; int get yearsOfExperience; int get reviewCount;@MoneyConverter() int get hourlyRate; double get ratingAverage; List<TutorSubject> get subjects; String? get bio; String? get area;/// Khung giờ trống gần nhất (backend tính); null khi không có.
 DateTime? get nextAvailableAt;/// Đường dẫn tương đối tới ảnh đại diện; null khi chưa có ảnh.
 String? get avatarUrl;
/// Create a copy of TutorSummary
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$TutorSummaryCopyWith<TutorSummary> get copyWith => _$TutorSummaryCopyWithImpl<TutorSummary>(this as TutorSummary, _$identity);

  /// Serializes this TutorSummary to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as TutorSummary;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is TutorSummary&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.fullName, _this.fullName) || other.fullName == _this.fullName)&&(identical(other.teachingMode, _this.teachingMode) || other.teachingMode == _this.teachingMode)&&(identical(other.yearsOfExperience, _this.yearsOfExperience) || other.yearsOfExperience == _this.yearsOfExperience)&&(identical(other.reviewCount, _this.reviewCount) || other.reviewCount == _this.reviewCount)&&(identical(other.hourlyRate, _this.hourlyRate) || other.hourlyRate == _this.hourlyRate)&&(identical(other.ratingAverage, _this.ratingAverage) || other.ratingAverage == _this.ratingAverage)&&const DeepCollectionEquality().equals(other.subjects, _this.subjects)&&(identical(other.bio, _this.bio) || other.bio == _this.bio)&&(identical(other.area, _this.area) || other.area == _this.area)&&(identical(other.nextAvailableAt, _this.nextAvailableAt) || other.nextAvailableAt == _this.nextAvailableAt)&&(identical(other.avatarUrl, _this.avatarUrl) || other.avatarUrl == _this.avatarUrl));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as TutorSummary;
  return Object.hash(runtimeType,_this.id,_this.fullName,_this.teachingMode,_this.yearsOfExperience,_this.reviewCount,_this.hourlyRate,_this.ratingAverage,const DeepCollectionEquality().hash(_this.subjects),_this.bio,_this.area,_this.nextAvailableAt,_this.avatarUrl);
}

@override
String toString() {
  final _this = this as TutorSummary;
  return 'TutorSummary(id: ${_this.id}, fullName: ${_this.fullName}, teachingMode: ${_this.teachingMode}, yearsOfExperience: ${_this.yearsOfExperience}, reviewCount: ${_this.reviewCount}, hourlyRate: ${_this.hourlyRate}, ratingAverage: ${_this.ratingAverage}, subjects: ${_this.subjects}, bio: ${_this.bio}, area: ${_this.area}, nextAvailableAt: ${_this.nextAvailableAt}, avatarUrl: ${_this.avatarUrl})';
}


}

/// @nodoc
abstract mixin class $TutorSummaryCopyWith<$Res>  {
  factory $TutorSummaryCopyWith(TutorSummary value, $Res Function(TutorSummary) _then) = _$TutorSummaryCopyWithImpl;
@useResult
$Res call({
 String id, String fullName, TeachingMode teachingMode, int yearsOfExperience, int reviewCount,@MoneyConverter() int hourlyRate, double ratingAverage, List<TutorSubject> subjects, String? bio, String? area, DateTime? nextAvailableAt, String? avatarUrl
});




}
/// @nodoc
class _$TutorSummaryCopyWithImpl<$Res>
    implements $TutorSummaryCopyWith<$Res> {
  _$TutorSummaryCopyWithImpl(this._self, this._then);

  final TutorSummary _self;
  final $Res Function(TutorSummary) _then;

/// Create a copy of TutorSummary
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? fullName = null,Object? teachingMode = null,Object? yearsOfExperience = null,Object? reviewCount = null,Object? hourlyRate = null,Object? ratingAverage = null,Object? subjects = null,Object? bio = freezed,Object? area = freezed,Object? nextAvailableAt = freezed,Object? avatarUrl = freezed,}) {
  return _then(TutorSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,fullName: null == fullName ? _self.fullName : fullName // ignore: cast_nullable_to_non_nullable
as String,teachingMode: null == teachingMode ? _self.teachingMode : teachingMode // ignore: cast_nullable_to_non_nullable
as TeachingMode,yearsOfExperience: null == yearsOfExperience ? _self.yearsOfExperience : yearsOfExperience // ignore: cast_nullable_to_non_nullable
as int,reviewCount: null == reviewCount ? _self.reviewCount : reviewCount // ignore: cast_nullable_to_non_nullable
as int,hourlyRate: null == hourlyRate ? _self.hourlyRate : hourlyRate // ignore: cast_nullable_to_non_nullable
as int,ratingAverage: null == ratingAverage ? _self.ratingAverage : ratingAverage // ignore: cast_nullable_to_non_nullable
as double,subjects: null == subjects ? _self.subjects : subjects // ignore: cast_nullable_to_non_nullable
as List<TutorSubject>,bio: freezed == bio ? _self.bio : bio // ignore: cast_nullable_to_non_nullable
as String?,area: freezed == area ? _self.area : area // ignore: cast_nullable_to_non_nullable
as String?,nextAvailableAt: freezed == nextAvailableAt ? _self.nextAvailableAt : nextAvailableAt // ignore: cast_nullable_to_non_nullable
as DateTime?,avatarUrl: freezed == avatarUrl ? _self.avatarUrl : avatarUrl // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [TutorSummary].
extension TutorSummaryPatterns on TutorSummary {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _TutorSummary value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _TutorSummary() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _TutorSummary value)  $default,){
final _that = this;
switch (_that) {
case _TutorSummary():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _TutorSummary value)?  $default,){
final _that = this;
switch (_that) {
case _TutorSummary() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String fullName,  TeachingMode teachingMode,  int yearsOfExperience,  int reviewCount, @MoneyConverter()  int hourlyRate,  double ratingAverage,  List<TutorSubject> subjects,  String? bio,  String? area,  DateTime? nextAvailableAt,  String? avatarUrl)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _TutorSummary() when $default != null:
return $default(_that.id,_that.fullName,_that.teachingMode,_that.yearsOfExperience,_that.reviewCount,_that.hourlyRate,_that.ratingAverage,_that.subjects,_that.bio,_that.area,_that.nextAvailableAt,_that.avatarUrl);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String fullName,  TeachingMode teachingMode,  int yearsOfExperience,  int reviewCount, @MoneyConverter()  int hourlyRate,  double ratingAverage,  List<TutorSubject> subjects,  String? bio,  String? area,  DateTime? nextAvailableAt,  String? avatarUrl)  $default,) {final _that = this;
switch (_that) {
case _TutorSummary():
return $default(_that.id,_that.fullName,_that.teachingMode,_that.yearsOfExperience,_that.reviewCount,_that.hourlyRate,_that.ratingAverage,_that.subjects,_that.bio,_that.area,_that.nextAvailableAt,_that.avatarUrl);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String fullName,  TeachingMode teachingMode,  int yearsOfExperience,  int reviewCount, @MoneyConverter()  int hourlyRate,  double ratingAverage,  List<TutorSubject> subjects,  String? bio,  String? area,  DateTime? nextAvailableAt,  String? avatarUrl)?  $default,) {final _that = this;
switch (_that) {
case _TutorSummary() when $default != null:
return $default(_that.id,_that.fullName,_that.teachingMode,_that.yearsOfExperience,_that.reviewCount,_that.hourlyRate,_that.ratingAverage,_that.subjects,_that.bio,_that.area,_that.nextAvailableAt,_that.avatarUrl);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _TutorSummary implements TutorSummary {
  const _TutorSummary({required this.id, required this.fullName, required this.teachingMode, required this.yearsOfExperience, required this.reviewCount, @MoneyConverter() required this.hourlyRate, this.ratingAverage = 0.0,  List<TutorSubject> subjects = const <TutorSubject>[], this.bio, this.area, this.nextAvailableAt, this.avatarUrl}): _subjects = subjects;
  factory _TutorSummary.fromJson(Map<String, dynamic> json) => _$TutorSummaryFromJson(json);

@override final  String id;
@override final  String fullName;
@override final  TeachingMode teachingMode;
@override final  int yearsOfExperience;
@override final  int reviewCount;
@override@MoneyConverter() final  int hourlyRate;
@override@JsonKey() final  double ratingAverage;
 final  List<TutorSubject> _subjects;
@override@JsonKey() List<TutorSubject> get subjects {
  if (_subjects is EqualUnmodifiableListView) return _subjects;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_subjects);
}

@override final  String? bio;
@override final  String? area;
/// Khung giờ trống gần nhất (backend tính); null khi không có.
@override final  DateTime? nextAvailableAt;
/// Đường dẫn tương đối tới ảnh đại diện; null khi chưa có ảnh.
@override final  String? avatarUrl;

/// Create a copy of TutorSummary
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$TutorSummaryCopyWith<_TutorSummary> get copyWith => __$TutorSummaryCopyWithImpl<_TutorSummary>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$TutorSummaryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _TutorSummary&&(identical(other.id, id) || other.id == id)&&(identical(other.fullName, fullName) || other.fullName == fullName)&&(identical(other.teachingMode, teachingMode) || other.teachingMode == teachingMode)&&(identical(other.yearsOfExperience, yearsOfExperience) || other.yearsOfExperience == yearsOfExperience)&&(identical(other.reviewCount, reviewCount) || other.reviewCount == reviewCount)&&(identical(other.hourlyRate, hourlyRate) || other.hourlyRate == hourlyRate)&&(identical(other.ratingAverage, ratingAverage) || other.ratingAverage == ratingAverage)&&const DeepCollectionEquality().equals(other.subjects, _subjects)&&(identical(other.bio, bio) || other.bio == bio)&&(identical(other.area, area) || other.area == area)&&(identical(other.nextAvailableAt, nextAvailableAt) || other.nextAvailableAt == nextAvailableAt)&&(identical(other.avatarUrl, avatarUrl) || other.avatarUrl == avatarUrl));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,fullName,teachingMode,yearsOfExperience,reviewCount,hourlyRate,ratingAverage,const DeepCollectionEquality().hash(_subjects),bio,area,nextAvailableAt,avatarUrl);
}

@override
String toString() {
    return 'TutorSummary(id: $id, fullName: $fullName, teachingMode: $teachingMode, yearsOfExperience: $yearsOfExperience, reviewCount: $reviewCount, hourlyRate: $hourlyRate, ratingAverage: $ratingAverage, subjects: $subjects, bio: $bio, area: $area, nextAvailableAt: $nextAvailableAt, avatarUrl: $avatarUrl)';
}


}

/// @nodoc
abstract mixin class _$TutorSummaryCopyWith<$Res> implements $TutorSummaryCopyWith<$Res> {
  factory _$TutorSummaryCopyWith(_TutorSummary value, $Res Function(_TutorSummary) _then) = __$TutorSummaryCopyWithImpl;
@override @useResult
$Res call({
 String id, String fullName, TeachingMode teachingMode, int yearsOfExperience, int reviewCount,@MoneyConverter() int hourlyRate, double ratingAverage, List<TutorSubject> subjects, String? bio, String? area, DateTime? nextAvailableAt, String? avatarUrl
});




}
/// @nodoc
class __$TutorSummaryCopyWithImpl<$Res>
    implements _$TutorSummaryCopyWith<$Res> {
  __$TutorSummaryCopyWithImpl(this._self, this._then);

  final _TutorSummary _self;
  final $Res Function(_TutorSummary) _then;

/// Create a copy of TutorSummary
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? fullName = null,Object? teachingMode = null,Object? yearsOfExperience = null,Object? reviewCount = null,Object? hourlyRate = null,Object? ratingAverage = null,Object? subjects = null,Object? bio = freezed,Object? area = freezed,Object? nextAvailableAt = freezed,Object? avatarUrl = freezed,}) {
  return _then(_TutorSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,fullName: null == fullName ? _self.fullName : fullName // ignore: cast_nullable_to_non_nullable
as String,teachingMode: null == teachingMode ? _self.teachingMode : teachingMode // ignore: cast_nullable_to_non_nullable
as TeachingMode,yearsOfExperience: null == yearsOfExperience ? _self.yearsOfExperience : yearsOfExperience // ignore: cast_nullable_to_non_nullable
as int,reviewCount: null == reviewCount ? _self.reviewCount : reviewCount // ignore: cast_nullable_to_non_nullable
as int,hourlyRate: null == hourlyRate ? _self.hourlyRate : hourlyRate // ignore: cast_nullable_to_non_nullable
as int,ratingAverage: null == ratingAverage ? _self.ratingAverage : ratingAverage // ignore: cast_nullable_to_non_nullable
as double,subjects: null == subjects ? _self._subjects : subjects // ignore: cast_nullable_to_non_nullable
as List<TutorSubject>,bio: freezed == bio ? _self.bio : bio // ignore: cast_nullable_to_non_nullable
as String?,area: freezed == area ? _self.area : area // ignore: cast_nullable_to_non_nullable
as String?,nextAvailableAt: freezed == nextAvailableAt ? _self.nextAvailableAt : nextAvailableAt // ignore: cast_nullable_to_non_nullable
as DateTime?,avatarUrl: freezed == avatarUrl ? _self.avatarUrl : avatarUrl // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
