// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'booking.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$BookingSession {

 String get id; DateTime get startsAt; DateTime get endsAt; int get durationMinutes;@MoneyConverter() int get amount;@JsonKey(unknownEnumValue: SessionStatus.unknown) SessionStatus get status;@JsonKey(unknownEnumValue: PayoutStatus.unknown) PayoutStatus get payoutStatus; DateTime? get releaseAfter; DateTime? get completedAt; bool get completedAutomatically;/// Phần giảm giá của mã phân bổ cho buổi này (học viên trả `amount - discountAmount`).
@MoneyConverter() int get discountAmount;
/// Create a copy of BookingSession
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BookingSessionCopyWith<BookingSession> get copyWith => _$BookingSessionCopyWithImpl<BookingSession>(this as BookingSession, _$identity);

  /// Serializes this BookingSession to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as BookingSession;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is BookingSession&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.startsAt, _this.startsAt) || other.startsAt == _this.startsAt)&&(identical(other.endsAt, _this.endsAt) || other.endsAt == _this.endsAt)&&(identical(other.durationMinutes, _this.durationMinutes) || other.durationMinutes == _this.durationMinutes)&&(identical(other.amount, _this.amount) || other.amount == _this.amount)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.payoutStatus, _this.payoutStatus) || other.payoutStatus == _this.payoutStatus)&&(identical(other.releaseAfter, _this.releaseAfter) || other.releaseAfter == _this.releaseAfter)&&(identical(other.completedAt, _this.completedAt) || other.completedAt == _this.completedAt)&&(identical(other.completedAutomatically, _this.completedAutomatically) || other.completedAutomatically == _this.completedAutomatically)&&(identical(other.discountAmount, _this.discountAmount) || other.discountAmount == _this.discountAmount));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as BookingSession;
  return Object.hash(runtimeType,_this.id,_this.startsAt,_this.endsAt,_this.durationMinutes,_this.amount,_this.status,_this.payoutStatus,_this.releaseAfter,_this.completedAt,_this.completedAutomatically,_this.discountAmount);
}

@override
String toString() {
  final _this = this as BookingSession;
  return 'BookingSession(id: ${_this.id}, startsAt: ${_this.startsAt}, endsAt: ${_this.endsAt}, durationMinutes: ${_this.durationMinutes}, amount: ${_this.amount}, status: ${_this.status}, payoutStatus: ${_this.payoutStatus}, releaseAfter: ${_this.releaseAfter}, completedAt: ${_this.completedAt}, completedAutomatically: ${_this.completedAutomatically}, discountAmount: ${_this.discountAmount})';
}


}

/// @nodoc
abstract mixin class $BookingSessionCopyWith<$Res>  {
  factory $BookingSessionCopyWith(BookingSession value, $Res Function(BookingSession) _then) = _$BookingSessionCopyWithImpl;
@useResult
$Res call({
 String id, DateTime startsAt, DateTime endsAt, int durationMinutes,@MoneyConverter() int amount,@JsonKey(unknownEnumValue: SessionStatus.unknown) SessionStatus status,@JsonKey(unknownEnumValue: PayoutStatus.unknown) PayoutStatus payoutStatus, DateTime? releaseAfter, DateTime? completedAt, bool completedAutomatically,@MoneyConverter() int discountAmount
});




}
/// @nodoc
class _$BookingSessionCopyWithImpl<$Res>
    implements $BookingSessionCopyWith<$Res> {
  _$BookingSessionCopyWithImpl(this._self, this._then);

  final BookingSession _self;
  final $Res Function(BookingSession) _then;

/// Create a copy of BookingSession
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? startsAt = null,Object? endsAt = null,Object? durationMinutes = null,Object? amount = null,Object? status = null,Object? payoutStatus = null,Object? releaseAfter = freezed,Object? completedAt = freezed,Object? completedAutomatically = null,Object? discountAmount = null,}) {
  return _then(BookingSession(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,startsAt: null == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime,endsAt: null == endsAt ? _self.endsAt : endsAt // ignore: cast_nullable_to_non_nullable
as DateTime,durationMinutes: null == durationMinutes ? _self.durationMinutes : durationMinutes // ignore: cast_nullable_to_non_nullable
as int,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as SessionStatus,payoutStatus: null == payoutStatus ? _self.payoutStatus : payoutStatus // ignore: cast_nullable_to_non_nullable
as PayoutStatus,releaseAfter: freezed == releaseAfter ? _self.releaseAfter : releaseAfter // ignore: cast_nullable_to_non_nullable
as DateTime?,completedAt: freezed == completedAt ? _self.completedAt : completedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,completedAutomatically: null == completedAutomatically ? _self.completedAutomatically : completedAutomatically // ignore: cast_nullable_to_non_nullable
as bool,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,
  ));
}

}


/// Adds pattern-matching-related methods to [BookingSession].
extension BookingSessionPatterns on BookingSession {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _BookingSession value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _BookingSession() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _BookingSession value)  $default,){
final _that = this;
switch (_that) {
case _BookingSession():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _BookingSession value)?  $default,){
final _that = this;
switch (_that) {
case _BookingSession() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  DateTime startsAt,  DateTime endsAt,  int durationMinutes, @MoneyConverter()  int amount, @JsonKey(unknownEnumValue: SessionStatus.unknown)  SessionStatus status, @JsonKey(unknownEnumValue: PayoutStatus.unknown)  PayoutStatus payoutStatus,  DateTime? releaseAfter,  DateTime? completedAt,  bool completedAutomatically, @MoneyConverter()  int discountAmount)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _BookingSession() when $default != null:
return $default(_that.id,_that.startsAt,_that.endsAt,_that.durationMinutes,_that.amount,_that.status,_that.payoutStatus,_that.releaseAfter,_that.completedAt,_that.completedAutomatically,_that.discountAmount);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  DateTime startsAt,  DateTime endsAt,  int durationMinutes, @MoneyConverter()  int amount, @JsonKey(unknownEnumValue: SessionStatus.unknown)  SessionStatus status, @JsonKey(unknownEnumValue: PayoutStatus.unknown)  PayoutStatus payoutStatus,  DateTime? releaseAfter,  DateTime? completedAt,  bool completedAutomatically, @MoneyConverter()  int discountAmount)  $default,) {final _that = this;
switch (_that) {
case _BookingSession():
return $default(_that.id,_that.startsAt,_that.endsAt,_that.durationMinutes,_that.amount,_that.status,_that.payoutStatus,_that.releaseAfter,_that.completedAt,_that.completedAutomatically,_that.discountAmount);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  DateTime startsAt,  DateTime endsAt,  int durationMinutes, @MoneyConverter()  int amount, @JsonKey(unknownEnumValue: SessionStatus.unknown)  SessionStatus status, @JsonKey(unknownEnumValue: PayoutStatus.unknown)  PayoutStatus payoutStatus,  DateTime? releaseAfter,  DateTime? completedAt,  bool completedAutomatically, @MoneyConverter()  int discountAmount)?  $default,) {final _that = this;
switch (_that) {
case _BookingSession() when $default != null:
return $default(_that.id,_that.startsAt,_that.endsAt,_that.durationMinutes,_that.amount,_that.status,_that.payoutStatus,_that.releaseAfter,_that.completedAt,_that.completedAutomatically,_that.discountAmount);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _BookingSession implements BookingSession {
  const _BookingSession({required this.id, required this.startsAt, required this.endsAt, required this.durationMinutes, @MoneyConverter() required this.amount, @JsonKey(unknownEnumValue: SessionStatus.unknown) required this.status, @JsonKey(unknownEnumValue: PayoutStatus.unknown) required this.payoutStatus, this.releaseAfter, this.completedAt, this.completedAutomatically = false, @MoneyConverter() this.discountAmount = 0});
  factory _BookingSession.fromJson(Map<String, dynamic> json) => _$BookingSessionFromJson(json);

@override final  String id;
@override final  DateTime startsAt;
@override final  DateTime endsAt;
@override final  int durationMinutes;
@override@MoneyConverter() final  int amount;
@override@JsonKey(unknownEnumValue: SessionStatus.unknown) final  SessionStatus status;
@override@JsonKey(unknownEnumValue: PayoutStatus.unknown) final  PayoutStatus payoutStatus;
@override final  DateTime? releaseAfter;
@override final  DateTime? completedAt;
@override@JsonKey() final  bool completedAutomatically;
/// Phần giảm giá của mã phân bổ cho buổi này (học viên trả `amount - discountAmount`).
@override@JsonKey()@MoneyConverter() final  int discountAmount;

/// Create a copy of BookingSession
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BookingSessionCopyWith<_BookingSession> get copyWith => __$BookingSessionCopyWithImpl<_BookingSession>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BookingSessionToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _BookingSession&&(identical(other.id, id) || other.id == id)&&(identical(other.startsAt, startsAt) || other.startsAt == startsAt)&&(identical(other.endsAt, endsAt) || other.endsAt == endsAt)&&(identical(other.durationMinutes, durationMinutes) || other.durationMinutes == durationMinutes)&&(identical(other.amount, amount) || other.amount == amount)&&(identical(other.status, status) || other.status == status)&&(identical(other.payoutStatus, payoutStatus) || other.payoutStatus == payoutStatus)&&(identical(other.releaseAfter, releaseAfter) || other.releaseAfter == releaseAfter)&&(identical(other.completedAt, completedAt) || other.completedAt == completedAt)&&(identical(other.completedAutomatically, completedAutomatically) || other.completedAutomatically == completedAutomatically)&&(identical(other.discountAmount, discountAmount) || other.discountAmount == discountAmount));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,startsAt,endsAt,durationMinutes,amount,status,payoutStatus,releaseAfter,completedAt,completedAutomatically,discountAmount);
}

@override
String toString() {
    return 'BookingSession(id: $id, startsAt: $startsAt, endsAt: $endsAt, durationMinutes: $durationMinutes, amount: $amount, status: $status, payoutStatus: $payoutStatus, releaseAfter: $releaseAfter, completedAt: $completedAt, completedAutomatically: $completedAutomatically, discountAmount: $discountAmount)';
}


}

/// @nodoc
abstract mixin class _$BookingSessionCopyWith<$Res> implements $BookingSessionCopyWith<$Res> {
  factory _$BookingSessionCopyWith(_BookingSession value, $Res Function(_BookingSession) _then) = __$BookingSessionCopyWithImpl;
@override @useResult
$Res call({
 String id, DateTime startsAt, DateTime endsAt, int durationMinutes,@MoneyConverter() int amount,@JsonKey(unknownEnumValue: SessionStatus.unknown) SessionStatus status,@JsonKey(unknownEnumValue: PayoutStatus.unknown) PayoutStatus payoutStatus, DateTime? releaseAfter, DateTime? completedAt, bool completedAutomatically,@MoneyConverter() int discountAmount
});




}
/// @nodoc
class __$BookingSessionCopyWithImpl<$Res>
    implements _$BookingSessionCopyWith<$Res> {
  __$BookingSessionCopyWithImpl(this._self, this._then);

  final _BookingSession _self;
  final $Res Function(_BookingSession) _then;

/// Create a copy of BookingSession
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? startsAt = null,Object? endsAt = null,Object? durationMinutes = null,Object? amount = null,Object? status = null,Object? payoutStatus = null,Object? releaseAfter = freezed,Object? completedAt = freezed,Object? completedAutomatically = null,Object? discountAmount = null,}) {
  return _then(_BookingSession(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,startsAt: null == startsAt ? _self.startsAt : startsAt // ignore: cast_nullable_to_non_nullable
as DateTime,endsAt: null == endsAt ? _self.endsAt : endsAt // ignore: cast_nullable_to_non_nullable
as DateTime,durationMinutes: null == durationMinutes ? _self.durationMinutes : durationMinutes // ignore: cast_nullable_to_non_nullable
as int,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as SessionStatus,payoutStatus: null == payoutStatus ? _self.payoutStatus : payoutStatus // ignore: cast_nullable_to_non_nullable
as PayoutStatus,releaseAfter: freezed == releaseAfter ? _self.releaseAfter : releaseAfter // ignore: cast_nullable_to_non_nullable
as DateTime?,completedAt: freezed == completedAt ? _self.completedAt : completedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,completedAutomatically: null == completedAutomatically ? _self.completedAutomatically : completedAutomatically // ignore: cast_nullable_to_non_nullable
as bool,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,
  ));
}


}


/// @nodoc
mixin _$Booking {

 String get id;@JsonKey(unknownEnumValue: BookingType.unknown) BookingType get type;@JsonKey(unknownEnumValue: BookingMode.unknown) BookingMode get mode;@JsonKey(unknownEnumValue: BookingStatus.unknown) BookingStatus get status; String get studentId; String get studentName; String get tutorId; String get tutorName; String get subjectId; String get subjectName; String get gradeLevelId; String get gradeLevelName;@MoneyConverter() int get hourlyRate;@MoneyConverter() int get totalAmount; DateTime get createdAt; List<BookingSession> get sessions; bool get hasReview; String? get rejectionReason; String? get cancelReason; String? get cancelledBy; DateTime? get cancelledAt;/// Mốc hết hạn giữ chỗ khi `awaitingPayment`; null nếu không.
 DateTime? get paymentExpiresAt;/// Mốc muộn nhất học viên huỷ miễn phí (lịch đã xác nhận); null nếu không.
 DateTime? get cancellableUntil;/// Ảnh đại diện (cần token); null khi chưa có.
 String? get studentAvatarUrl; String? get tutorAvatarUrl;/// Giảm giá của mã (đã trừ vào số học viên trả); 0 khi không có mã.
@MoneyConverter() int get discountAmount; String? get couponCode;/// Số học viên phải trả; API cũ không trả thì tính từ [totalAmount].
@JsonKey(name: 'payableAmount')@NullableMoneyConverter() int? get payableAmountRaw;
/// Create a copy of Booking
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BookingCopyWith<Booking> get copyWith => _$BookingCopyWithImpl<Booking>(this as Booking, _$identity);

  /// Serializes this Booking to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as Booking;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is Booking&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.type, _this.type) || other.type == _this.type)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.studentId, _this.studentId) || other.studentId == _this.studentId)&&(identical(other.studentName, _this.studentName) || other.studentName == _this.studentName)&&(identical(other.tutorId, _this.tutorId) || other.tutorId == _this.tutorId)&&(identical(other.tutorName, _this.tutorName) || other.tutorName == _this.tutorName)&&(identical(other.subjectId, _this.subjectId) || other.subjectId == _this.subjectId)&&(identical(other.subjectName, _this.subjectName) || other.subjectName == _this.subjectName)&&(identical(other.gradeLevelId, _this.gradeLevelId) || other.gradeLevelId == _this.gradeLevelId)&&(identical(other.gradeLevelName, _this.gradeLevelName) || other.gradeLevelName == _this.gradeLevelName)&&(identical(other.hourlyRate, _this.hourlyRate) || other.hourlyRate == _this.hourlyRate)&&(identical(other.totalAmount, _this.totalAmount) || other.totalAmount == _this.totalAmount)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&const DeepCollectionEquality().equals(other.sessions, _this.sessions)&&(identical(other.hasReview, _this.hasReview) || other.hasReview == _this.hasReview)&&(identical(other.rejectionReason, _this.rejectionReason) || other.rejectionReason == _this.rejectionReason)&&(identical(other.cancelReason, _this.cancelReason) || other.cancelReason == _this.cancelReason)&&(identical(other.cancelledBy, _this.cancelledBy) || other.cancelledBy == _this.cancelledBy)&&(identical(other.cancelledAt, _this.cancelledAt) || other.cancelledAt == _this.cancelledAt)&&(identical(other.paymentExpiresAt, _this.paymentExpiresAt) || other.paymentExpiresAt == _this.paymentExpiresAt)&&(identical(other.cancellableUntil, _this.cancellableUntil) || other.cancellableUntil == _this.cancellableUntil)&&(identical(other.studentAvatarUrl, _this.studentAvatarUrl) || other.studentAvatarUrl == _this.studentAvatarUrl)&&(identical(other.tutorAvatarUrl, _this.tutorAvatarUrl) || other.tutorAvatarUrl == _this.tutorAvatarUrl)&&(identical(other.discountAmount, _this.discountAmount) || other.discountAmount == _this.discountAmount)&&(identical(other.couponCode, _this.couponCode) || other.couponCode == _this.couponCode)&&(identical(other.payableAmountRaw, _this.payableAmountRaw) || other.payableAmountRaw == _this.payableAmountRaw));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as Booking;
  return Object.hashAll([runtimeType,_this.id,_this.type,_this.mode,_this.status,_this.studentId,_this.studentName,_this.tutorId,_this.tutorName,_this.subjectId,_this.subjectName,_this.gradeLevelId,_this.gradeLevelName,_this.hourlyRate,_this.totalAmount,_this.createdAt,const DeepCollectionEquality().hash(_this.sessions),_this.hasReview,_this.rejectionReason,_this.cancelReason,_this.cancelledBy,_this.cancelledAt,_this.paymentExpiresAt,_this.cancellableUntil,_this.studentAvatarUrl,_this.tutorAvatarUrl,_this.discountAmount,_this.couponCode,_this.payableAmountRaw]);
}

@override
String toString() {
  final _this = this as Booking;
  return 'Booking(id: ${_this.id}, type: ${_this.type}, mode: ${_this.mode}, status: ${_this.status}, studentId: ${_this.studentId}, studentName: ${_this.studentName}, tutorId: ${_this.tutorId}, tutorName: ${_this.tutorName}, subjectId: ${_this.subjectId}, subjectName: ${_this.subjectName}, gradeLevelId: ${_this.gradeLevelId}, gradeLevelName: ${_this.gradeLevelName}, hourlyRate: ${_this.hourlyRate}, totalAmount: ${_this.totalAmount}, createdAt: ${_this.createdAt}, sessions: ${_this.sessions}, hasReview: ${_this.hasReview}, rejectionReason: ${_this.rejectionReason}, cancelReason: ${_this.cancelReason}, cancelledBy: ${_this.cancelledBy}, cancelledAt: ${_this.cancelledAt}, paymentExpiresAt: ${_this.paymentExpiresAt}, cancellableUntil: ${_this.cancellableUntil}, studentAvatarUrl: ${_this.studentAvatarUrl}, tutorAvatarUrl: ${_this.tutorAvatarUrl}, discountAmount: ${_this.discountAmount}, couponCode: ${_this.couponCode}, payableAmountRaw: ${_this.payableAmountRaw})';
}


}

/// @nodoc
abstract mixin class $BookingCopyWith<$Res>  {
  factory $BookingCopyWith(Booking value, $Res Function(Booking) _then) = _$BookingCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: BookingType.unknown) BookingType type,@JsonKey(unknownEnumValue: BookingMode.unknown) BookingMode mode,@JsonKey(unknownEnumValue: BookingStatus.unknown) BookingStatus status, String studentId, String studentName, String tutorId, String tutorName, String subjectId, String subjectName, String gradeLevelId, String gradeLevelName,@MoneyConverter() int hourlyRate,@MoneyConverter() int totalAmount, DateTime createdAt, List<BookingSession> sessions, bool hasReview, String? rejectionReason, String? cancelReason, String? cancelledBy, DateTime? cancelledAt, DateTime? paymentExpiresAt, DateTime? cancellableUntil, String? studentAvatarUrl, String? tutorAvatarUrl,@MoneyConverter() int discountAmount, String? couponCode,@JsonKey(name: 'payableAmount')@NullableMoneyConverter() int? payableAmountRaw
});




}
/// @nodoc
class _$BookingCopyWithImpl<$Res>
    implements $BookingCopyWith<$Res> {
  _$BookingCopyWithImpl(this._self, this._then);

  final Booking _self;
  final $Res Function(Booking) _then;

/// Create a copy of Booking
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? type = null,Object? mode = null,Object? status = null,Object? studentId = null,Object? studentName = null,Object? tutorId = null,Object? tutorName = null,Object? subjectId = null,Object? subjectName = null,Object? gradeLevelId = null,Object? gradeLevelName = null,Object? hourlyRate = null,Object? totalAmount = null,Object? createdAt = null,Object? sessions = null,Object? hasReview = null,Object? rejectionReason = freezed,Object? cancelReason = freezed,Object? cancelledBy = freezed,Object? cancelledAt = freezed,Object? paymentExpiresAt = freezed,Object? cancellableUntil = freezed,Object? studentAvatarUrl = freezed,Object? tutorAvatarUrl = freezed,Object? discountAmount = null,Object? couponCode = freezed,Object? payableAmountRaw = freezed,}) {
  return _then(Booking(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,type: null == type ? _self.type : type // ignore: cast_nullable_to_non_nullable
as BookingType,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as BookingMode,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as BookingStatus,studentId: null == studentId ? _self.studentId : studentId // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,tutorId: null == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String,tutorName: null == tutorName ? _self.tutorName : tutorName // ignore: cast_nullable_to_non_nullable
as String,subjectId: null == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,gradeLevelId: null == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String,gradeLevelName: null == gradeLevelName ? _self.gradeLevelName : gradeLevelName // ignore: cast_nullable_to_non_nullable
as String,hourlyRate: null == hourlyRate ? _self.hourlyRate : hourlyRate // ignore: cast_nullable_to_non_nullable
as int,totalAmount: null == totalAmount ? _self.totalAmount : totalAmount // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,sessions: null == sessions ? _self.sessions : sessions // ignore: cast_nullable_to_non_nullable
as List<BookingSession>,hasReview: null == hasReview ? _self.hasReview : hasReview // ignore: cast_nullable_to_non_nullable
as bool,rejectionReason: freezed == rejectionReason ? _self.rejectionReason : rejectionReason // ignore: cast_nullable_to_non_nullable
as String?,cancelReason: freezed == cancelReason ? _self.cancelReason : cancelReason // ignore: cast_nullable_to_non_nullable
as String?,cancelledBy: freezed == cancelledBy ? _self.cancelledBy : cancelledBy // ignore: cast_nullable_to_non_nullable
as String?,cancelledAt: freezed == cancelledAt ? _self.cancelledAt : cancelledAt // ignore: cast_nullable_to_non_nullable
as DateTime?,paymentExpiresAt: freezed == paymentExpiresAt ? _self.paymentExpiresAt : paymentExpiresAt // ignore: cast_nullable_to_non_nullable
as DateTime?,cancellableUntil: freezed == cancellableUntil ? _self.cancellableUntil : cancellableUntil // ignore: cast_nullable_to_non_nullable
as DateTime?,studentAvatarUrl: freezed == studentAvatarUrl ? _self.studentAvatarUrl : studentAvatarUrl // ignore: cast_nullable_to_non_nullable
as String?,tutorAvatarUrl: freezed == tutorAvatarUrl ? _self.tutorAvatarUrl : tutorAvatarUrl // ignore: cast_nullable_to_non_nullable
as String?,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,payableAmountRaw: freezed == payableAmountRaw ? _self.payableAmountRaw : payableAmountRaw // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}

}


/// Adds pattern-matching-related methods to [Booking].
extension BookingPatterns on Booking {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _Booking value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _Booking() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _Booking value)  $default,){
final _that = this;
switch (_that) {
case _Booking():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _Booking value)?  $default,){
final _that = this;
switch (_that) {
case _Booking() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: BookingType.unknown)  BookingType type, @JsonKey(unknownEnumValue: BookingMode.unknown)  BookingMode mode, @JsonKey(unknownEnumValue: BookingStatus.unknown)  BookingStatus status,  String studentId,  String studentName,  String tutorId,  String tutorName,  String subjectId,  String subjectName,  String gradeLevelId,  String gradeLevelName, @MoneyConverter()  int hourlyRate, @MoneyConverter()  int totalAmount,  DateTime createdAt,  List<BookingSession> sessions,  bool hasReview,  String? rejectionReason,  String? cancelReason,  String? cancelledBy,  DateTime? cancelledAt,  DateTime? paymentExpiresAt,  DateTime? cancellableUntil,  String? studentAvatarUrl,  String? tutorAvatarUrl, @MoneyConverter()  int discountAmount,  String? couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter()  int? payableAmountRaw)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _Booking() when $default != null:
return $default(_that.id,_that.type,_that.mode,_that.status,_that.studentId,_that.studentName,_that.tutorId,_that.tutorName,_that.subjectId,_that.subjectName,_that.gradeLevelId,_that.gradeLevelName,_that.hourlyRate,_that.totalAmount,_that.createdAt,_that.sessions,_that.hasReview,_that.rejectionReason,_that.cancelReason,_that.cancelledBy,_that.cancelledAt,_that.paymentExpiresAt,_that.cancellableUntil,_that.studentAvatarUrl,_that.tutorAvatarUrl,_that.discountAmount,_that.couponCode,_that.payableAmountRaw);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: BookingType.unknown)  BookingType type, @JsonKey(unknownEnumValue: BookingMode.unknown)  BookingMode mode, @JsonKey(unknownEnumValue: BookingStatus.unknown)  BookingStatus status,  String studentId,  String studentName,  String tutorId,  String tutorName,  String subjectId,  String subjectName,  String gradeLevelId,  String gradeLevelName, @MoneyConverter()  int hourlyRate, @MoneyConverter()  int totalAmount,  DateTime createdAt,  List<BookingSession> sessions,  bool hasReview,  String? rejectionReason,  String? cancelReason,  String? cancelledBy,  DateTime? cancelledAt,  DateTime? paymentExpiresAt,  DateTime? cancellableUntil,  String? studentAvatarUrl,  String? tutorAvatarUrl, @MoneyConverter()  int discountAmount,  String? couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter()  int? payableAmountRaw)  $default,) {final _that = this;
switch (_that) {
case _Booking():
return $default(_that.id,_that.type,_that.mode,_that.status,_that.studentId,_that.studentName,_that.tutorId,_that.tutorName,_that.subjectId,_that.subjectName,_that.gradeLevelId,_that.gradeLevelName,_that.hourlyRate,_that.totalAmount,_that.createdAt,_that.sessions,_that.hasReview,_that.rejectionReason,_that.cancelReason,_that.cancelledBy,_that.cancelledAt,_that.paymentExpiresAt,_that.cancellableUntil,_that.studentAvatarUrl,_that.tutorAvatarUrl,_that.discountAmount,_that.couponCode,_that.payableAmountRaw);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: BookingType.unknown)  BookingType type, @JsonKey(unknownEnumValue: BookingMode.unknown)  BookingMode mode, @JsonKey(unknownEnumValue: BookingStatus.unknown)  BookingStatus status,  String studentId,  String studentName,  String tutorId,  String tutorName,  String subjectId,  String subjectName,  String gradeLevelId,  String gradeLevelName, @MoneyConverter()  int hourlyRate, @MoneyConverter()  int totalAmount,  DateTime createdAt,  List<BookingSession> sessions,  bool hasReview,  String? rejectionReason,  String? cancelReason,  String? cancelledBy,  DateTime? cancelledAt,  DateTime? paymentExpiresAt,  DateTime? cancellableUntil,  String? studentAvatarUrl,  String? tutorAvatarUrl, @MoneyConverter()  int discountAmount,  String? couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter()  int? payableAmountRaw)?  $default,) {final _that = this;
switch (_that) {
case _Booking() when $default != null:
return $default(_that.id,_that.type,_that.mode,_that.status,_that.studentId,_that.studentName,_that.tutorId,_that.tutorName,_that.subjectId,_that.subjectName,_that.gradeLevelId,_that.gradeLevelName,_that.hourlyRate,_that.totalAmount,_that.createdAt,_that.sessions,_that.hasReview,_that.rejectionReason,_that.cancelReason,_that.cancelledBy,_that.cancelledAt,_that.paymentExpiresAt,_that.cancellableUntil,_that.studentAvatarUrl,_that.tutorAvatarUrl,_that.discountAmount,_that.couponCode,_that.payableAmountRaw);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _Booking extends Booking {
  const _Booking({required this.id, @JsonKey(unknownEnumValue: BookingType.unknown) required this.type, @JsonKey(unknownEnumValue: BookingMode.unknown) required this.mode, @JsonKey(unknownEnumValue: BookingStatus.unknown) required this.status, required this.studentId, required this.studentName, required this.tutorId, required this.tutorName, required this.subjectId, required this.subjectName, required this.gradeLevelId, required this.gradeLevelName, @MoneyConverter() required this.hourlyRate, @MoneyConverter() required this.totalAmount, required this.createdAt,  List<BookingSession> sessions = const <BookingSession>[], this.hasReview = false, this.rejectionReason, this.cancelReason, this.cancelledBy, this.cancelledAt, this.paymentExpiresAt, this.cancellableUntil, this.studentAvatarUrl, this.tutorAvatarUrl, @MoneyConverter() this.discountAmount = 0, this.couponCode, @JsonKey(name: 'payableAmount')@NullableMoneyConverter() this.payableAmountRaw}): _sessions = sessions,super._();
  factory _Booking.fromJson(Map<String, dynamic> json) => _$BookingFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: BookingType.unknown) final  BookingType type;
@override@JsonKey(unknownEnumValue: BookingMode.unknown) final  BookingMode mode;
@override@JsonKey(unknownEnumValue: BookingStatus.unknown) final  BookingStatus status;
@override final  String studentId;
@override final  String studentName;
@override final  String tutorId;
@override final  String tutorName;
@override final  String subjectId;
@override final  String subjectName;
@override final  String gradeLevelId;
@override final  String gradeLevelName;
@override@MoneyConverter() final  int hourlyRate;
@override@MoneyConverter() final  int totalAmount;
@override final  DateTime createdAt;
 final  List<BookingSession> _sessions;
@override@JsonKey() List<BookingSession> get sessions {
  if (_sessions is EqualUnmodifiableListView) return _sessions;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_sessions);
}

@override@JsonKey() final  bool hasReview;
@override final  String? rejectionReason;
@override final  String? cancelReason;
@override final  String? cancelledBy;
@override final  DateTime? cancelledAt;
/// Mốc hết hạn giữ chỗ khi `awaitingPayment`; null nếu không.
@override final  DateTime? paymentExpiresAt;
/// Mốc muộn nhất học viên huỷ miễn phí (lịch đã xác nhận); null nếu không.
@override final  DateTime? cancellableUntil;
/// Ảnh đại diện (cần token); null khi chưa có.
@override final  String? studentAvatarUrl;
@override final  String? tutorAvatarUrl;
/// Giảm giá của mã (đã trừ vào số học viên trả); 0 khi không có mã.
@override@JsonKey()@MoneyConverter() final  int discountAmount;
@override final  String? couponCode;
/// Số học viên phải trả; API cũ không trả thì tính từ [totalAmount].
@override@JsonKey(name: 'payableAmount')@NullableMoneyConverter() final  int? payableAmountRaw;

/// Create a copy of Booking
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BookingCopyWith<_Booking> get copyWith => __$BookingCopyWithImpl<_Booking>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BookingToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _Booking&&(identical(other.id, id) || other.id == id)&&(identical(other.type, type) || other.type == type)&&(identical(other.mode, mode) || other.mode == mode)&&(identical(other.status, status) || other.status == status)&&(identical(other.studentId, studentId) || other.studentId == studentId)&&(identical(other.studentName, studentName) || other.studentName == studentName)&&(identical(other.tutorId, tutorId) || other.tutorId == tutorId)&&(identical(other.tutorName, tutorName) || other.tutorName == tutorName)&&(identical(other.subjectId, subjectId) || other.subjectId == subjectId)&&(identical(other.subjectName, subjectName) || other.subjectName == subjectName)&&(identical(other.gradeLevelId, gradeLevelId) || other.gradeLevelId == gradeLevelId)&&(identical(other.gradeLevelName, gradeLevelName) || other.gradeLevelName == gradeLevelName)&&(identical(other.hourlyRate, hourlyRate) || other.hourlyRate == hourlyRate)&&(identical(other.totalAmount, totalAmount) || other.totalAmount == totalAmount)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&const DeepCollectionEquality().equals(other.sessions, _sessions)&&(identical(other.hasReview, hasReview) || other.hasReview == hasReview)&&(identical(other.rejectionReason, rejectionReason) || other.rejectionReason == rejectionReason)&&(identical(other.cancelReason, cancelReason) || other.cancelReason == cancelReason)&&(identical(other.cancelledBy, cancelledBy) || other.cancelledBy == cancelledBy)&&(identical(other.cancelledAt, cancelledAt) || other.cancelledAt == cancelledAt)&&(identical(other.paymentExpiresAt, paymentExpiresAt) || other.paymentExpiresAt == paymentExpiresAt)&&(identical(other.cancellableUntil, cancellableUntil) || other.cancellableUntil == cancellableUntil)&&(identical(other.studentAvatarUrl, studentAvatarUrl) || other.studentAvatarUrl == studentAvatarUrl)&&(identical(other.tutorAvatarUrl, tutorAvatarUrl) || other.tutorAvatarUrl == tutorAvatarUrl)&&(identical(other.discountAmount, discountAmount) || other.discountAmount == discountAmount)&&(identical(other.couponCode, couponCode) || other.couponCode == couponCode)&&(identical(other.payableAmountRaw, payableAmountRaw) || other.payableAmountRaw == payableAmountRaw));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hashAll([runtimeType,id,type,mode,status,studentId,studentName,tutorId,tutorName,subjectId,subjectName,gradeLevelId,gradeLevelName,hourlyRate,totalAmount,createdAt,const DeepCollectionEquality().hash(_sessions),hasReview,rejectionReason,cancelReason,cancelledBy,cancelledAt,paymentExpiresAt,cancellableUntil,studentAvatarUrl,tutorAvatarUrl,discountAmount,couponCode,payableAmountRaw]);
}

@override
String toString() {
    return 'Booking(id: $id, type: $type, mode: $mode, status: $status, studentId: $studentId, studentName: $studentName, tutorId: $tutorId, tutorName: $tutorName, subjectId: $subjectId, subjectName: $subjectName, gradeLevelId: $gradeLevelId, gradeLevelName: $gradeLevelName, hourlyRate: $hourlyRate, totalAmount: $totalAmount, createdAt: $createdAt, sessions: $sessions, hasReview: $hasReview, rejectionReason: $rejectionReason, cancelReason: $cancelReason, cancelledBy: $cancelledBy, cancelledAt: $cancelledAt, paymentExpiresAt: $paymentExpiresAt, cancellableUntil: $cancellableUntil, studentAvatarUrl: $studentAvatarUrl, tutorAvatarUrl: $tutorAvatarUrl, discountAmount: $discountAmount, couponCode: $couponCode, payableAmountRaw: $payableAmountRaw)';
}


}

/// @nodoc
abstract mixin class _$BookingCopyWith<$Res> implements $BookingCopyWith<$Res> {
  factory _$BookingCopyWith(_Booking value, $Res Function(_Booking) _then) = __$BookingCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: BookingType.unknown) BookingType type,@JsonKey(unknownEnumValue: BookingMode.unknown) BookingMode mode,@JsonKey(unknownEnumValue: BookingStatus.unknown) BookingStatus status, String studentId, String studentName, String tutorId, String tutorName, String subjectId, String subjectName, String gradeLevelId, String gradeLevelName,@MoneyConverter() int hourlyRate,@MoneyConverter() int totalAmount, DateTime createdAt, List<BookingSession> sessions, bool hasReview, String? rejectionReason, String? cancelReason, String? cancelledBy, DateTime? cancelledAt, DateTime? paymentExpiresAt, DateTime? cancellableUntil, String? studentAvatarUrl, String? tutorAvatarUrl,@MoneyConverter() int discountAmount, String? couponCode,@JsonKey(name: 'payableAmount')@NullableMoneyConverter() int? payableAmountRaw
});




}
/// @nodoc
class __$BookingCopyWithImpl<$Res>
    implements _$BookingCopyWith<$Res> {
  __$BookingCopyWithImpl(this._self, this._then);

  final _Booking _self;
  final $Res Function(_Booking) _then;

/// Create a copy of Booking
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? type = null,Object? mode = null,Object? status = null,Object? studentId = null,Object? studentName = null,Object? tutorId = null,Object? tutorName = null,Object? subjectId = null,Object? subjectName = null,Object? gradeLevelId = null,Object? gradeLevelName = null,Object? hourlyRate = null,Object? totalAmount = null,Object? createdAt = null,Object? sessions = null,Object? hasReview = null,Object? rejectionReason = freezed,Object? cancelReason = freezed,Object? cancelledBy = freezed,Object? cancelledAt = freezed,Object? paymentExpiresAt = freezed,Object? cancellableUntil = freezed,Object? studentAvatarUrl = freezed,Object? tutorAvatarUrl = freezed,Object? discountAmount = null,Object? couponCode = freezed,Object? payableAmountRaw = freezed,}) {
  return _then(_Booking(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,type: null == type ? _self.type : type // ignore: cast_nullable_to_non_nullable
as BookingType,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as BookingMode,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as BookingStatus,studentId: null == studentId ? _self.studentId : studentId // ignore: cast_nullable_to_non_nullable
as String,studentName: null == studentName ? _self.studentName : studentName // ignore: cast_nullable_to_non_nullable
as String,tutorId: null == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String,tutorName: null == tutorName ? _self.tutorName : tutorName // ignore: cast_nullable_to_non_nullable
as String,subjectId: null == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String,subjectName: null == subjectName ? _self.subjectName : subjectName // ignore: cast_nullable_to_non_nullable
as String,gradeLevelId: null == gradeLevelId ? _self.gradeLevelId : gradeLevelId // ignore: cast_nullable_to_non_nullable
as String,gradeLevelName: null == gradeLevelName ? _self.gradeLevelName : gradeLevelName // ignore: cast_nullable_to_non_nullable
as String,hourlyRate: null == hourlyRate ? _self.hourlyRate : hourlyRate // ignore: cast_nullable_to_non_nullable
as int,totalAmount: null == totalAmount ? _self.totalAmount : totalAmount // ignore: cast_nullable_to_non_nullable
as int,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,sessions: null == sessions ? _self._sessions : sessions // ignore: cast_nullable_to_non_nullable
as List<BookingSession>,hasReview: null == hasReview ? _self.hasReview : hasReview // ignore: cast_nullable_to_non_nullable
as bool,rejectionReason: freezed == rejectionReason ? _self.rejectionReason : rejectionReason // ignore: cast_nullable_to_non_nullable
as String?,cancelReason: freezed == cancelReason ? _self.cancelReason : cancelReason // ignore: cast_nullable_to_non_nullable
as String?,cancelledBy: freezed == cancelledBy ? _self.cancelledBy : cancelledBy // ignore: cast_nullable_to_non_nullable
as String?,cancelledAt: freezed == cancelledAt ? _self.cancelledAt : cancelledAt // ignore: cast_nullable_to_non_nullable
as DateTime?,paymentExpiresAt: freezed == paymentExpiresAt ? _self.paymentExpiresAt : paymentExpiresAt // ignore: cast_nullable_to_non_nullable
as DateTime?,cancellableUntil: freezed == cancellableUntil ? _self.cancellableUntil : cancellableUntil // ignore: cast_nullable_to_non_nullable
as DateTime?,studentAvatarUrl: freezed == studentAvatarUrl ? _self.studentAvatarUrl : studentAvatarUrl // ignore: cast_nullable_to_non_nullable
as String?,tutorAvatarUrl: freezed == tutorAvatarUrl ? _self.tutorAvatarUrl : tutorAvatarUrl // ignore: cast_nullable_to_non_nullable
as String?,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,payableAmountRaw: freezed == payableAmountRaw ? _self.payableAmountRaw : payableAmountRaw // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}


}

// dart format on
