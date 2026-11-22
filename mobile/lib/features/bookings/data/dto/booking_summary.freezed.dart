// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'booking_summary.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$BookingSummary {

 String get id;@JsonKey(unknownEnumValue: BookingType.unknown) BookingType get type;@JsonKey(unknownEnumValue: BookingMode.unknown) BookingMode get mode;@JsonKey(unknownEnumValue: BookingStatus.unknown) BookingStatus get status; String get counterpartName; String get subjectName; String get gradeLevelName;@MoneyConverter() int get totalAmount; DateTime get createdAt; DateTime? get nextSessionStartsAt; int get sessionCount; bool get hasReview; String? get nextSessionId; DateTime? get nextSessionEndsAt; DateTime? get paymentExpiresAt; DateTime? get cancellableUntil;/// Ảnh đại diện của người còn lại (cần token); null khi chưa có.
 String? get counterpartAvatarUrl;/// Giảm giá của mã và số học viên phải trả (API cũ: suy từ totalAmount).
@MoneyConverter() int get discountAmount; String? get couponCode;@JsonKey(name: 'payableAmount')@NullableMoneyConverter() int? get payableAmountRaw;
/// Create a copy of BookingSummary
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BookingSummaryCopyWith<BookingSummary> get copyWith => _$BookingSummaryCopyWithImpl<BookingSummary>(this as BookingSummary, _$identity);

  /// Serializes this BookingSummary to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as BookingSummary;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is BookingSummary&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.type, _this.type) || other.type == _this.type)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.counterpartName, _this.counterpartName) || other.counterpartName == _this.counterpartName)&&(identical(other.subjectName, _this.subjectName) || other.subjectName == _this.subjectName)&&(identical(other.gradeLevelName, _this.gradeLevelName) || other.gradeLevelName == _this.gradeLevelName)&&(identical(other.totalAmount, _this.totalAmount) || other.totalAmount == _this.totalAmount)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.nextSessionStartsAt, _this.nextSessionStartsAt) || other.nextSessionStartsAt == _this.nextSessionStartsAt)&&(identical(other.sessionCount, _this.sessionCount) || other.sessionCount == _this.sessionCount)&&(identical(other.hasReview, _this.hasReview) || other.hasReview == _this.hasReview)&&(identical(other.nextSessionId, _this.nextSessionId) || other.nextSessionId == _this.nextSessionId)&&(identical(other.nextSessionEndsAt, _this.nextSessionEndsAt) || other.nextSessionEndsAt == _this.nextSessionEndsAt)&&(identical(other.paymentExpiresAt, _this.paymentExpiresAt) || other.paymentExpiresAt == _this.paymentExpiresAt)&&(identical(other.cancellableUntil, _this.cancellableUntil) || other.cancellableUntil == _this.cancellableUntil)&&(identical(other.counterpartAvatarUrl, _this.counterpartAvatarUrl) || other.counterpartAvatarUrl == _this.counterpartAvatarUrl)&&(identical(other.discountAmount, _this.discountAmount) || other.discountAmount == _this.discountAmount)&&(identical(other.couponCode, _this.couponCode) || other.couponCode == _this.couponCode)&&(identical(other.payableAmountRaw, _this.payableAmountRaw) || other.payableAmountRaw == _this.payableAmountRaw));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as BookingSummary;
  return Object.hashAll([runtimeType,_this.id,_this.type,_this.mode,_this.status,_this.counterpartName,_this.subjectName,_this.gradeLevelName,_this.totalAmount,_this.createdAt,_this.nextSessionStartsAt,_this.sessionCount,_this.hasReview,_this.nextSessionId,_this.nextSessionEndsAt,_this.paymentExpiresAt,_this.cancellableUntil,_this.counterpartAvatarUrl,_this.discountAmount,_this.couponCode,_this.payableAmountRaw]);
}

@override
String toString() {
  final _this = this as BookingSummary;
  return 'BookingSummary(id: ${_this.id}, type: ${_this.type}, mode: ${_this.mode}, status: ${_this.status}, counterpartName: ${_this.counterpartName}, subjectName: ${_this.subjectName}, gradeLevelName: ${_this.gradeLevelName}, totalAmount: ${_this.totalAmount}, createdAt: ${_this.createdAt}, nextSessionStartsAt: ${_this.nextSessionStartsAt}, sessionCount: ${_this.sessionCount}, hasReview: ${_this.hasReview}, nextSessionId: ${_this.nextSessionId}, nextSessionEndsAt: ${_this.nextSessionEndsAt}, paymentExpiresAt: ${_this.paymentExpiresAt}, cancellableUntil: ${_this.cancellableUntil}, counterpartAvatarUrl: ${_this.counterpartAvatarUrl}, discountAmount: ${_this.discountAmount}, couponCode: ${_this.couponCode}, payableAmountRaw: ${_this.payableAmountRaw})';
}


}

/// @nodoc
abstract mixin class $BookingSummaryCopyWith<$Res>  {
  factory $BookingSummaryCopyWith(BookingSummary value, $Res Function(BookingSummary) _then) = _$BookingSummaryCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: BookingType.unknown) BookingType type,@JsonKey(unknownEnumValue: BookingMode.unknown) BookingMode mode,@JsonKey(unknownEnumValue: BookingStatus.unknown) BookingStatus status, String counterpartName, String subjectName, String gradeLevelName,@MoneyConverter() int totalAmount, DateTime createdAt, DateTime? nextSessionStartsAt, int sessionCount, bool hasReview, String? nextSessionId, DateTime? nextSessionEndsAt, DateTime? paymentExpiresAt, DateTime? cancellableUntil, String? counterpartAvatarUrl,@MoneyConverter() int discountAmount, String? couponCode,@JsonKey(name: 'payableAmount')@NullableMoneyConverter() int? payableAmountRaw
});




}
/// @nodoc
class _$BookingSummaryCopyWithImpl<$Res>
    implements $BookingSummaryCopyWith<$Res> {
  _$BookingSummaryCopyWithImpl(this._self, this._then);

  final BookingSummary _self;
  final $Res Function(BookingSummary) _then;

/// Create a copy of BookingSummary
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? type = null,Object? mode = null,Object? status = null,Object? counterpartName = null,Object? subjectName = null,Object? gradeLevelName = null,Object? totalAmount = null,Object? createdAt = null,Object? nextSessionStartsAt = freezed,Object? sessionCount = null,Object? hasReview = null,Object? nextSessionId = freezed,Object? nextSessionEndsAt = freezed,Object? paymentExpiresAt = freezed,Object? cancellableUntil = freezed,Object? counterpartAvatarUrl = freezed,Object? discountAmount = null,Object? couponCode = freezed,Object? payableAmountRaw = freezed,}) {
  return _then(BookingSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,type: null == type ? _self.type : type // ignore: cast_nullable_to_non_nullable
as BookingType,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as BookingMode,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as BookingStatus,counterpartName: null == counterpartName ? _self.counterpartName : counterpartName // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,gradeLevelName: null == gradeLevelName ? _self.gradeLevelName : gradeLevelName // ignore: cast_nullable_to_non_nullable
as String,totalAmount: null == totalAmount ? _self.totalAmount : totalAmount // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,nextSessionStartsAt: freezed == nextSessionStartsAt ? _self.nextSessionStartsAt : nextSessionStartsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,sessionCount: null == sessionCount ? _self.sessionCount : sessionCount // ignore: cast_nullable_to_non_nullable
as int,hasReview: null == hasReview ? _self.hasReview : hasReview // ignore: cast_nullable_to_non_nullable
as bool,nextSessionId: freezed == nextSessionId ? _self.nextSessionId : nextSessionId // ignore: cast_nullable_to_non_nullable
as String?,nextSessionEndsAt: freezed == nextSessionEndsAt ? _self.nextSessionEndsAt : nextSessionEndsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,paymentExpiresAt: freezed == paymentExpiresAt ? _self.paymentExpiresAt : paymentExpiresAt // ignore: cast_nullable_to_non_nullable
as DateTime?,cancellableUntil: freezed == cancellableUntil ? _self.cancellableUntil : cancellableUntil // ignore: cast_nullable_to_non_nullable
as DateTime?,counterpartAvatarUrl: freezed == counterpartAvatarUrl ? _self.counterpartAvatarUrl : counterpartAvatarUrl // ignore: cast_nullable_to_non_nullable
as String?,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,payableAmountRaw: freezed == payableAmountRaw ? _self.payableAmountRaw : payableAmountRaw // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}

}


/// Adds pattern-matching-related methods to [BookingSummary].
extension BookingSummaryPatterns on BookingSummary {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _BookingSummary value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _BookingSummary() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _BookingSummary value)  $default,){
final _that = this;
switch (_that) {
case _BookingSummary():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _BookingSummary value)?  $default,){
final _that = this;
switch (_that) {
case _BookingSummary() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: BookingType.unknown)  BookingType type, @JsonKey(unknownEnumValue: BookingMode.unknown)  BookingMode mode, @JsonKey(unknownEnumValue: BookingStatus.unknown)  BookingStatus status,  String counterpartName,  String subjectName,  String gradeLevelName, @MoneyConverter()  int totalAmount,  DateTime createdAt,  DateTime? nextSessionStartsAt,  int sessionCount,  bool hasReview,  String? nextSessionId,  DateTime? nextSessionEndsAt,  DateTime? paymentExpiresAt,  DateTime? cancellableUntil,  String? counterpartAvatarUrl, @MoneyConverter()  int discountAmount,  String? couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter()  int? payableAmountRaw)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _BookingSummary() when $default != null:
return $default(_that.id,_that.type,_that.mode,_that.status,_that.counterpartName,_that.subjectName,_that.gradeLevelName,_that.totalAmount,_that.createdAt,_that.nextSessionStartsAt,_that.sessionCount,_that.hasReview,_that.nextSessionId,_that.nextSessionEndsAt,_that.paymentExpiresAt,_that.cancellableUntil,_that.counterpartAvatarUrl,_that.discountAmount,_that.couponCode,_that.payableAmountRaw);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: BookingType.unknown)  BookingType type, @JsonKey(unknownEnumValue: BookingMode.unknown)  BookingMode mode, @JsonKey(unknownEnumValue: BookingStatus.unknown)  BookingStatus status,  String counterpartName,  String subjectName,  String gradeLevelName, @MoneyConverter()  int totalAmount,  DateTime createdAt,  DateTime? nextSessionStartsAt,  int sessionCount,  bool hasReview,  String? nextSessionId,  DateTime? nextSessionEndsAt,  DateTime? paymentExpiresAt,  DateTime? cancellableUntil,  String? counterpartAvatarUrl, @MoneyConverter()  int discountAmount,  String? couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter()  int? payableAmountRaw)  $default,) {final _that = this;
switch (_that) {
case _BookingSummary():
return $default(_that.id,_that.type,_that.mode,_that.status,_that.counterpartName,_that.subjectName,_that.gradeLevelName,_that.totalAmount,_that.createdAt,_that.nextSessionStartsAt,_that.sessionCount,_that.hasReview,_that.nextSessionId,_that.nextSessionEndsAt,_that.paymentExpiresAt,_that.cancellableUntil,_that.counterpartAvatarUrl,_that.discountAmount,_that.couponCode,_that.payableAmountRaw);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: BookingType.unknown)  BookingType type, @JsonKey(unknownEnumValue: BookingMode.unknown)  BookingMode mode, @JsonKey(unknownEnumValue: BookingStatus.unknown)  BookingStatus status,  String counterpartName,  String subjectName,  String gradeLevelName, @MoneyConverter()  int totalAmount,  DateTime createdAt,  DateTime? nextSessionStartsAt,  int sessionCount,  bool hasReview,  String? nextSessionId,  DateTime? nextSessionEndsAt,  DateTime? paymentExpiresAt,  DateTime? cancellableUntil,  String? counterpartAvatarUrl, @MoneyConverter()  int discountAmount,  String? couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter()  int? payableAmountRaw)?  $default,) {final _that = this;
switch (_that) {
case _BookingSummary() when $default != null:
return $default(_that.id,_that.type,_that.mode,_that.status,_that.counterpartName,_that.subjectName,_that.gradeLevelName,_that.totalAmount,_that.createdAt,_that.nextSessionStartsAt,_that.sessionCount,_that.hasReview,_that.nextSessionId,_that.nextSessionEndsAt,_that.paymentExpiresAt,_that.cancellableUntil,_that.counterpartAvatarUrl,_that.discountAmount,_that.couponCode,_that.payableAmountRaw);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _BookingSummary extends BookingSummary {
  const _BookingSummary({required this.id, @JsonKey(unknownEnumValue: BookingType.unknown) required this.type, @JsonKey(unknownEnumValue: BookingMode.unknown) required this.mode, @JsonKey(unknownEnumValue: BookingStatus.unknown) required this.status, required this.counterpartName, required this.subjectName, required this.gradeLevelName, @MoneyConverter() required this.totalAmount, required this.createdAt, this.nextSessionStartsAt, this.sessionCount = 0, this.hasReview = false, this.nextSessionId, this.nextSessionEndsAt, this.paymentExpiresAt, this.cancellableUntil, this.counterpartAvatarUrl, @MoneyConverter() this.discountAmount = 0, this.couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter() this.payableAmountRaw}): super._();
  factory _BookingSummary.fromJson(Map<String, dynamic> json) => _$BookingSummaryFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: BookingType.unknown) final  BookingType type;
@override@JsonKey(unknownEnumValue: BookingMode.unknown) final  BookingMode mode;
@override@JsonKey(unknownEnumValue: BookingStatus.unknown) final  BookingStatus status;
@override final  String counterpartName;
@override final  String subjectName;
@override final  String gradeLevelName;
@override@MoneyConverter() final  int totalAmount;
@override final  DateTime createdAt;
@override final  DateTime? nextSessionStartsAt;
@override@JsonKey() final  int sessionCount;
@override@JsonKey() final  bool hasReview;
@override final  String? nextSessionId;
@override final  DateTime? nextSessionEndsAt;
@override final  DateTime? paymentExpiresAt;
@override final  DateTime? cancellableUntil;
/// Ảnh đại diện của người còn lại (cần token); null khi chưa có.
@override final  String? counterpartAvatarUrl;
/// Giảm giá của mã và số học viên phải trả (API cũ: suy từ totalAmount).
@override@JsonKey()@MoneyConverter() final  int discountAmount;
@override final  String? couponCode;
@override@JsonKey(name: 'payableAmount')@NullableMoneyConverter() final  int? payableAmountRaw;

/// Create a copy of BookingSummary
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BookingSummaryCopyWith<_BookingSummary> get copyWith => __$BookingSummaryCopyWithImpl<_BookingSummary>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BookingSummaryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _BookingSummary&&(identical(other.id, id) || other.id == id)&&(identical(other.type, type) || other.type == type)&&(identical(other.mode, mode) || other.mode == mode)&&(identical(other.status, status) || other.status == status)&&(identical(other.counterpartName, counterpartName) || other.counterpartName == counterpartName)&&(identical(other.subjectName, subjectName) || other.subjectName == subjectName)&&(identical(other.gradeLevelName, gradeLevelName) || other.gradeLevelName == gradeLevelName)&&(identical(other.totalAmount, totalAmount) || other.totalAmount == totalAmount)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.nextSessionStartsAt, nextSessionStartsAt) || other.nextSessionStartsAt == nextSessionStartsAt)&&(identical(other.sessionCount, sessionCount) || other.sessionCount == sessionCount)&&(identical(other.hasReview, hasReview) || other.hasReview == hasReview)&&(identical(other.nextSessionId, nextSessionId) || other.nextSessionId == nextSessionId)&&(identical(other.nextSessionEndsAt, nextSessionEndsAt) || other.nextSessionEndsAt == nextSessionEndsAt)&&(identical(other.paymentExpiresAt, paymentExpiresAt) || other.paymentExpiresAt == paymentExpiresAt)&&(identical(other.cancellableUntil, cancellableUntil) || other.cancellableUntil == cancellableUntil)&&(identical(other.counterpartAvatarUrl, counterpartAvatarUrl) || other.counterpartAvatarUrl == counterpartAvatarUrl)&&(identical(other.discountAmount, discountAmount) || other.discountAmount == discountAmount)&&(identical(other.couponCode, couponCode) || other.couponCode == couponCode)&&(identical(other.payableAmountRaw, payableAmountRaw) || other.payableAmountRaw == payableAmountRaw));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hashAll([runtimeType,id,type,mode,status,counterpartName,subjectName,gradeLevelName,totalAmount,createdAt,nextSessionStartsAt,sessionCount,hasReview,nextSessionId,nextSessionEndsAt,paymentExpiresAt,cancellableUntil,counterpartAvatarUrl,discountAmount,couponCode,payableAmountRaw]);
}

@override
String toString() {
    return 'BookingSummary(id: $id, type: $type, mode: $mode, status: $status, counterpartName: $counterpartName, subjectName: $subjectName, gradeLevelName: $gradeLevelName, totalAmount: $totalAmount, createdAt: $createdAt, nextSessionStartsAt: $nextSessionStartsAt, sessionCount: $sessionCount, hasReview: $hasReview, nextSessionId: $nextSessionId, nextSessionEndsAt: $nextSessionEndsAt, paymentExpiresAt: $paymentExpiresAt, cancellableUntil: $cancellableUntil, counterpartAvatarUrl: $counterpartAvatarUrl, discountAmount: $discountAmount, couponCode: $couponCode, payableAmountRaw: $payableAmountRaw)';
}


}

/// @nodoc
abstract mixin class _$BookingSummaryCopyWith<$Res> implements $BookingSummaryCopyWith<$Res> {
  factory _$BookingSummaryCopyWith(_BookingSummary value, $Res Function(_BookingSummary) _then) = __$BookingSummaryCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: BookingType.unknown) BookingType type,@JsonKey(unknownEnumValue: BookingMode.unknown) BookingMode mode,@JsonKey(unknownEnumValue: BookingStatus.unknown) BookingStatus status, String counterpartName, String subjectName, String gradeLevelName,@MoneyConverter() int totalAmount, DateTime createdAt, DateTime? nextSessionStartsAt, int sessionCount, bool hasReview, String? nextSessionId, DateTime? nextSessionEndsAt, DateTime? paymentExpiresAt, DateTime? cancellableUntil, String? counterpartAvatarUrl,@MoneyConverter() int discountAmount, String? couponCode,@JsonKey(name: 'payableAmount')@NullableMoneyConverter() int? payableAmountRaw
});




}
/// @nodoc
class __$BookingSummaryCopyWithImpl<$Res>
    implements _$BookingSummaryCopyWith<$Res> {
  __$BookingSummaryCopyWithImpl(this._self, this._then);

  final _BookingSummary _self;
  final $Res Function(_BookingSummary) _then;

/// Create a copy of BookingSummary
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? type = null,Object? mode = null,Object? status = null,Object? counterpartName = null,Object? subjectName = null,Object? gradeLevelName = null,Object? totalAmount = null,Object? createdAt = null,Object? nextSessionStartsAt = freezed,Object? sessionCount = null,Object? hasReview = null,Object? nextSessionId = freezed,Object? nextSessionEndsAt = freezed,Object? paymentExpiresAt = freezed,Object? cancellableUntil = freezed,Object? counterpartAvatarUrl = freezed,Object? discountAmount = null,Object? couponCode = freezed,Object? payableAmountRaw = freezed,}) {
  return _then(_BookingSummary(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,type: null == type ? _self.type : type // ignore: cast_nullable_to_non_nullable
as BookingType,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as BookingMode,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as BookingStatus,counterpartName: null == counterpartName ? _self.counterpartName : counterpartName // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,gradeLevelName: null == gradeLevelName ? _self.gradeLevelName : gradeLevelName // ignore: cast_nullable_to_non_nullable
as String,totalAmount: null == totalAmount ? _self.totalAmount : totalAmount // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,nextSessionStartsAt: freezed == nextSessionStartsAt ? _self.nextSessionStartsAt : nextSessionStartsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,sessionCount: null == sessionCount ? _self.sessionCount : sessionCount // ignore: cast_nullable_to_non_nullable
as int,hasReview: null == hasReview ? _self.hasReview : hasReview // ignore: cast_nullable_to_non_nullable
as bool,nextSessionId: freezed == nextSessionId ? _self.nextSessionId : nextSessionId // ignore: cast_nullable_to_non_nullable
as String?,nextSessionEndsAt: freezed == nextSessionEndsAt ? _self.nextSessionEndsAt : nextSessionEndsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,paymentExpiresAt: freezed == paymentExpiresAt ? _self.paymentExpiresAt : paymentExpiresAt // ignore: cast_nullable_to_non_nullable
as DateTime?,cancellableUntil: freezed == cancellableUntil ? _self.cancellableUntil : cancellableUntil // ignore: cast_nullable_to_non_nullable
as DateTime?,counterpartAvatarUrl: freezed == counterpartAvatarUrl ? _self.counterpartAvatarUrl : counterpartAvatarUrl // ignore: cast_nullable_to_non_nullable
as String?,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,payableAmountRaw: freezed == payableAmountRaw ? _self.payableAmountRaw : payableAmountRaw // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}


}

// dart format on
