// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'payment.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$Payment {

 String get txnRef; String get bookingId;@MoneyConverter() int get amount;@JsonKey(unknownEnumValue: PaymentStatus.unknown) PaymentStatus get status; DateTime get createdAt; DateTime get expiresAt;/// Id hồ sơ gia sư của lịch (nút "Đặt lịch lại"); API cũ không trả ⇒ null.
 String? get tutorId; String? get provider; String? get responseCode; DateTime? get processedAt;/// Chỉ có khi [status] là `succeeded`; API cũ không trả ⇒ null.
@JsonKey(unknownEnumValue: PaymentOutcome.unknown) PaymentOutcome? get outcome;/// Trạng thái hiện tại của lịch (chuỗi `BookingStatus` phía API).
 String? get bookingStatus;/// Giảm giá của mã; [amount] đã là số học viên thực trả.
@MoneyConverter() int get discountAmount; String? get couponCode;
/// Create a copy of Payment
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$PaymentCopyWith<Payment> get copyWith => _$PaymentCopyWithImpl<Payment>(this as Payment, _$identity);

  /// Serializes this Payment to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as Payment;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is Payment&&(identical(other.txnRef, _this.txnRef) || other.txnRef == _this.txnRef)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.amount, _this.amount) || other.amount == _this.amount)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.expiresAt, _this.expiresAt) || other.expiresAt == _this.expiresAt)&&(identical(other.tutorId, _this.tutorId) || other.tutorId == _this.tutorId)&&(identical(other.provider, _this.provider) || other.provider == _this.provider)&&(identical(other.responseCode, _this.responseCode) || other.responseCode == _this.responseCode)&&(identical(other.processedAt, _this.processedAt) || other.processedAt == _this.processedAt)&&(identical(other.outcome, _this.outcome) || other.outcome == _this.outcome)&&(identical(other.bookingStatus, _this.bookingStatus) || other.bookingStatus == _this.bookingStatus)&&(identical(other.discountAmount, _this.discountAmount) || other.discountAmount == _this.discountAmount)&&(identical(other.couponCode, _this.couponCode) || other.couponCode == _this.couponCode));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as Payment;
  return Object.hash(runtimeType,_this.txnRef,_this.bookingId,_this.amount,_this.status,_this.createdAt,_this.expiresAt,_this.tutorId,_this.provider,_this.responseCode,_this.processedAt,_this.outcome,_this.bookingStatus,_this.discountAmount,_this.couponCode);
}

@override
String toString() {
  final _this = this as Payment;
  return 'Payment(txnRef: ${_this.txnRef}, bookingId: ${_this.bookingId}, amount: ${_this.amount}, status: ${_this.status}, createdAt: ${_this.createdAt}, expiresAt: ${_this.expiresAt}, tutorId: ${_this.tutorId}, provider: ${_this.provider}, responseCode: ${_this.responseCode}, processedAt: ${_this.processedAt}, outcome: ${_this.outcome}, bookingStatus: ${_this.bookingStatus}, discountAmount: ${_this.discountAmount}, couponCode: ${_this.couponCode})';
}


}

/// @nodoc
abstract mixin class $PaymentCopyWith<$Res>  {
  factory $PaymentCopyWith(Payment value, $Res Function(Payment) _then) = _$PaymentCopyWithImpl;
@useResult
$Res call({
 String txnRef, String bookingId,@MoneyConverter() int amount,@JsonKey(unknownEnumValue: PaymentStatus.unknown) PaymentStatus status, DateTime createdAt, DateTime expiresAt, String? tutorId, String? provider, String? responseCode, DateTime? processedAt,@JsonKey(unknownEnumValue: PaymentOutcome.unknown) PaymentOutcome? outcome, String? bookingStatus,@MoneyConverter() int discountAmount, String? couponCode
});




}
/// @nodoc
class _$PaymentCopyWithImpl<$Res>
    implements $PaymentCopyWith<$Res> {
  _$PaymentCopyWithImpl(this._self, this._then);

  final Payment _self;
  final $Res Function(Payment) _then;

/// Create a copy of Payment
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? txnRef = null,Object? bookingId = null,Object? amount = null,Object? status = null,Object? createdAt = null,Object? expiresAt = null,Object? tutorId = freezed,Object? provider = freezed,Object? responseCode = freezed,Object? processedAt = freezed,Object? outcome = freezed,Object? bookingStatus = freezed,Object? discountAmount = null,Object? couponCode = freezed,}) {
  return _then(Payment(
txnRef: null == txnRef ? _self.txnRef : txnRef // ignore: cast_nullable_to_non_nullable
as String,bookingId: null == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as PaymentStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,expiresAt: null == expiresAt ? _self.expiresAt : expiresAt // ignore: cast_nullable_to_non_nullable
as DateTime,tutorId: freezed == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String?,provider: freezed == provider ? _self.provider : provider // ignore: cast_nullable_to_non_nullable
as String?,responseCode: freezed == responseCode ? _self.responseCode : responseCode // ignore: cast_nullable_to_non_nullable
as String?,processedAt: freezed == processedAt ? _self.processedAt : processedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,outcome: freezed == outcome ? _self.outcome : outcome // ignore: cast_nullable_to_non_nullable
as PaymentOutcome?,bookingStatus: freezed == bookingStatus ? _self.bookingStatus : bookingStatus // ignore: cast_nullable_to_non_nullable
as String?,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [Payment].
extension PaymentPatterns on Payment {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _Payment value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _Payment() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _Payment value)  $default,){
final _that = this;
switch (_that) {
case _Payment():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _Payment value)?  $default,){
final _that = this;
switch (_that) {
case _Payment() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String txnRef,  String bookingId, @MoneyConverter()  int amount, @JsonKey(unknownEnumValue: PaymentStatus.unknown)  PaymentStatus status,  DateTime createdAt,  DateTime expiresAt,  String? tutorId,  String? provider,  String? responseCode,  DateTime? processedAt, @JsonKey(unknownEnumValue: PaymentOutcome.unknown)  PaymentOutcome? outcome,  String? bookingStatus, @MoneyConverter()  int discountAmount,  String? couponCode)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _Payment() when $default != null:
return $default(_that.txnRef,_that.bookingId,_that.amount,_that.status,_that.createdAt,_that.expiresAt,_that.tutorId,_that.provider,_that.responseCode,_that.processedAt,_that.outcome,_that.bookingStatus,_that.discountAmount,_that.couponCode);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String txnRef,  String bookingId, @MoneyConverter()  int amount, @JsonKey(unknownEnumValue: PaymentStatus.unknown)  PaymentStatus status,  DateTime createdAt,  DateTime expiresAt,  String? tutorId,  String? provider,  String? responseCode,  DateTime? processedAt, @JsonKey(unknownEnumValue: PaymentOutcome.unknown)  PaymentOutcome? outcome,  String? bookingStatus, @MoneyConverter()  int discountAmount,  String? couponCode)  $default,) {final _that = this;
switch (_that) {
case _Payment():
return $default(_that.txnRef,_that.bookingId,_that.amount,_that.status,_that.createdAt,_that.expiresAt,_that.tutorId,_that.provider,_that.responseCode,_that.processedAt,_that.outcome,_that.bookingStatus,_that.discountAmount,_that.couponCode);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String txnRef,  String bookingId, @MoneyConverter()  int amount, @JsonKey(unknownEnumValue: PaymentStatus.unknown)  PaymentStatus status,  DateTime createdAt,  DateTime expiresAt,  String? tutorId,  String? provider,  String? responseCode,  DateTime? processedAt, @JsonKey(unknownEnumValue: PaymentOutcome.unknown)  PaymentOutcome? outcome,  String? bookingStatus, @MoneyConverter()  int discountAmount,  String? couponCode)?  $default,) {final _that = this;
switch (_that) {
case _Payment() when $default != null:
return $default(_that.txnRef,_that.bookingId,_that.amount,_that.status,_that.createdAt,_that.expiresAt,_that.tutorId,_that.provider,_that.responseCode,_that.processedAt,_that.outcome,_that.bookingStatus,_that.discountAmount,_that.couponCode);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _Payment extends Payment {
  const _Payment({required this.txnRef, required this.bookingId, @MoneyConverter() required this.amount, @JsonKey(unknownEnumValue: PaymentStatus.unknown) required this.status, required this.createdAt, required this.expiresAt, this.tutorId, this.provider, this.responseCode, this.processedAt, @JsonKey(unknownEnumValue: PaymentOutcome.unknown) this.outcome, this.bookingStatus, @MoneyConverter() this.discountAmount = 0, this.couponCode}): super._();
  factory _Payment.fromJson(Map<String, dynamic> json) => _$PaymentFromJson(json);

@override final  String txnRef;
@override final  String bookingId;
@override@MoneyConverter() final  int amount;
@override@JsonKey(unknownEnumValue: PaymentStatus.unknown) final  PaymentStatus status;
@override final  DateTime createdAt;
@override final  DateTime expiresAt;
/// Id hồ sơ gia sư của lịch (nút "Đặt lịch lại"); API cũ không trả ⇒ null.
@override final  String? tutorId;
@override final  String? provider;
@override final  String? responseCode;
@override final  DateTime? processedAt;
/// Chỉ có khi [status] là `succeeded`; API cũ không trả ⇒ null.
@override@JsonKey(unknownEnumValue: PaymentOutcome.unknown) final  PaymentOutcome? outcome;
/// Trạng thái hiện tại của lịch (chuỗi `BookingStatus` phía API).
@override final  String? bookingStatus;
/// Giảm giá của mã; [amount] đã là số học viên thực trả.
@override@JsonKey()@MoneyConverter() final  int discountAmount;
@override final  String? couponCode;

/// Create a copy of Payment
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$PaymentCopyWith<_Payment> get copyWith => __$PaymentCopyWithImpl<_Payment>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$PaymentToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _Payment&&(identical(other.txnRef, txnRef) || other.txnRef == txnRef)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.amount, amount) || other.amount == amount)&&(identical(other.status, status) || other.status == status)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.expiresAt, expiresAt) || other.expiresAt == expiresAt)&&(identical(other.tutorId, tutorId) || other.tutorId == tutorId)&&(identical(other.provider, provider) || other.provider == provider)&&(identical(other.responseCode, responseCode) || other.responseCode == responseCode)&&(identical(other.processedAt, processedAt) || other.processedAt == processedAt)&&(identical(other.outcome, outcome) || other.outcome == outcome)&&(identical(other.bookingStatus, bookingStatus) || other.bookingStatus == bookingStatus)&&(identical(other.discountAmount, discountAmount) || other.discountAmount == discountAmount)&&(identical(other.couponCode, couponCode) || other.couponCode == couponCode));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,txnRef,bookingId,amount,status,createdAt,expiresAt,tutorId,provider,responseCode,processedAt,outcome,bookingStatus,discountAmount,couponCode);
}

@override
String toString() {
    return 'Payment(txnRef: $txnRef, bookingId: $bookingId, amount: $amount, status: $status, createdAt: $createdAt, expiresAt: $expiresAt, tutorId: $tutorId, provider: $provider, responseCode: $responseCode, processedAt: $processedAt, outcome: $outcome, bookingStatus: $bookingStatus, discountAmount: $discountAmount, couponCode: $couponCode)';
}


}

/// @nodoc
abstract mixin class _$PaymentCopyWith<$Res> implements $PaymentCopyWith<$Res> {
  factory _$PaymentCopyWith(_Payment value, $Res Function(_Payment) _then) = __$PaymentCopyWithImpl;
@override @useResult
$Res call({
 String txnRef, String bookingId,@MoneyConverter() int amount,@JsonKey(unknownEnumValue: PaymentStatus.unknown) PaymentStatus status, DateTime createdAt, DateTime expiresAt, String? tutorId, String? provider, String? responseCode, DateTime? processedAt,@JsonKey(unknownEnumValue: PaymentOutcome.unknown) PaymentOutcome? outcome, String? bookingStatus,@MoneyConverter() int discountAmount, String? couponCode
});




}
/// @nodoc
class __$PaymentCopyWithImpl<$Res>
    implements _$PaymentCopyWith<$Res> {
  __$PaymentCopyWithImpl(this._self, this._then);

  final _Payment _self;
  final $Res Function(_Payment) _then;

/// Create a copy of Payment
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? txnRef = null,Object? bookingId = null,Object? amount = null,Object? status = null,Object? createdAt = null,Object? expiresAt = null,Object? tutorId = freezed,Object? provider = freezed,Object? responseCode = freezed,Object? processedAt = freezed,Object? outcome = freezed,Object? bookingStatus = freezed,Object? discountAmount = null,Object? couponCode = freezed,}) {
  return _then(_Payment(
txnRef: null == txnRef ? _self.txnRef : txnRef // ignore: cast_nullable_to_non_nullable
as String,bookingId: null == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as PaymentStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,expiresAt: null == expiresAt ? _self.expiresAt : expiresAt // ignore: cast_nullable_to_non_nullable
as DateTime,tutorId: freezed == tutorId ? _self.tutorId : tutorId // ignore: cast_nullable_to_non_nullable
as String?,provider: freezed == provider ? _self.provider : provider // ignore: cast_nullable_to_non_nullable
as String?,responseCode: freezed == responseCode ? _self.responseCode : responseCode // ignore: cast_nullable_to_non_nullable
as String?,processedAt: freezed == processedAt ? _self.processedAt : processedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,outcome: freezed == outcome ? _self.outcome : outcome // ignore: cast_nullable_to_non_nullable
as PaymentOutcome?,bookingStatus: freezed == bookingStatus ? _self.bookingStatus : bookingStatus // ignore: cast_nullable_to_non_nullable
as String?,discountAmount: null == discountAmount ? _self.discountAmount : discountAmount // ignore: cast_nullable_to_non_nullable
as int,couponCode: freezed == couponCode ? _self.couponCode : couponCode // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}


/// @nodoc
mixin _$PaymentUrl {

 String get paymentUrl; String get txnRef; DateTime get expiresAt;
/// Create a copy of PaymentUrl
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$PaymentUrlCopyWith<PaymentUrl> get copyWith => _$PaymentUrlCopyWithImpl<PaymentUrl>(this as PaymentUrl, _$identity);

  /// Serializes this PaymentUrl to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as PaymentUrl;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is PaymentUrl&&(identical(other.paymentUrl, _this.paymentUrl) || other.paymentUrl == _this.paymentUrl)&&(identical(other.txnRef, _this.txnRef) || other.txnRef == _this.txnRef)&&(identical(other.expiresAt, _this.expiresAt) || other.expiresAt == _this.expiresAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as PaymentUrl;
  return Object.hash(runtimeType,_this.paymentUrl,_this.txnRef,_this.expiresAt);
}

@override
String toString() {
  final _this = this as PaymentUrl;
  return 'PaymentUrl(paymentUrl: ${_this.paymentUrl}, txnRef: ${_this.txnRef}, expiresAt: ${_this.expiresAt})';
}


}

/// @nodoc
abstract mixin class $PaymentUrlCopyWith<$Res>  {
  factory $PaymentUrlCopyWith(PaymentUrl value, $Res Function(PaymentUrl) _then) = _$PaymentUrlCopyWithImpl;
@useResult
$Res call({
 String paymentUrl, String txnRef, DateTime expiresAt
});




}
/// @nodoc
class _$PaymentUrlCopyWithImpl<$Res>
    implements $PaymentUrlCopyWith<$Res> {
  _$PaymentUrlCopyWithImpl(this._self, this._then);

  final PaymentUrl _self;
  final $Res Function(PaymentUrl) _then;

/// Create a copy of PaymentUrl
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? paymentUrl = null,Object? txnRef = null,Object? expiresAt = null,}) {
  return _then(PaymentUrl(
paymentUrl: null == paymentUrl ? _self.paymentUrl : paymentUrl // ignore: cast_nullable_to_non_nullable
as String,txnRef: null == txnRef ? _self.txnRef : txnRef // ignore: cast_nullable_to_non_nullable
as String,expiresAt: null == expiresAt ? _self.expiresAt : expiresAt // ignore: cast_nullable_to_non_nullable
as DateTime,
  ));
}

}


/// Adds pattern-matching-related methods to [PaymentUrl].
extension PaymentUrlPatterns on PaymentUrl {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _PaymentUrl value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _PaymentUrl() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _PaymentUrl value)  $default,){
final _that = this;
switch (_that) {
case _PaymentUrl():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _PaymentUrl value)?  $default,){
final _that = this;
switch (_that) {
case _PaymentUrl() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String paymentUrl,  String txnRef,  DateTime expiresAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _PaymentUrl() when $default != null:
return $default(_that.paymentUrl,_that.txnRef,_that.expiresAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String paymentUrl,  String txnRef,  DateTime expiresAt)  $default,) {final _that = this;
switch (_that) {
case _PaymentUrl():
return $default(_that.paymentUrl,_that.txnRef,_that.expiresAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String paymentUrl,  String txnRef,  DateTime expiresAt)?  $default,) {final _that = this;
switch (_that) {
case _PaymentUrl() when $default != null:
return $default(_that.paymentUrl,_that.txnRef,_that.expiresAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _PaymentUrl implements PaymentUrl {
  const _PaymentUrl({required this.paymentUrl, required this.txnRef, required this.expiresAt});
  factory _PaymentUrl.fromJson(Map<String, dynamic> json) => _$PaymentUrlFromJson(json);

@override final  String paymentUrl;
@override final  String txnRef;
@override final  DateTime expiresAt;

/// Create a copy of PaymentUrl
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$PaymentUrlCopyWith<_PaymentUrl> get copyWith => __$PaymentUrlCopyWithImpl<_PaymentUrl>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$PaymentUrlToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _PaymentUrl&&(identical(other.paymentUrl, paymentUrl) || other.paymentUrl == paymentUrl)&&(identical(other.txnRef, txnRef) || other.txnRef == txnRef)&&(identical(other.expiresAt, expiresAt) || other.expiresAt == expiresAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,paymentUrl,txnRef,expiresAt);
}

@override
String toString() {
    return 'PaymentUrl(paymentUrl: $paymentUrl, txnRef: $txnRef, expiresAt: $expiresAt)';
}


}

/// @nodoc
abstract mixin class _$PaymentUrlCopyWith<$Res> implements $PaymentUrlCopyWith<$Res> {
  factory _$PaymentUrlCopyWith(_PaymentUrl value, $Res Function(_PaymentUrl) _then) = __$PaymentUrlCopyWithImpl;
@override @useResult
$Res call({
 String paymentUrl, String txnRef, DateTime expiresAt
});




}
/// @nodoc
class __$PaymentUrlCopyWithImpl<$Res>
    implements _$PaymentUrlCopyWith<$Res> {
  __$PaymentUrlCopyWithImpl(this._self, this._then);

  final _PaymentUrl _self;
  final $Res Function(_PaymentUrl) _then;

/// Create a copy of PaymentUrl
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? paymentUrl = null,Object? txnRef = null,Object? expiresAt = null,}) {
  return _then(_PaymentUrl(
paymentUrl: null == paymentUrl ? _self.paymentUrl : paymentUrl // ignore: cast_nullable_to_non_nullable
as String,txnRef: null == txnRef ? _self.txnRef : txnRef // ignore: cast_nullable_to_non_nullable
as String,expiresAt: null == expiresAt ? _self.expiresAt : expiresAt // ignore: cast_nullable_to_non_nullable
as DateTime,
  ));
}


}

// dart format on
