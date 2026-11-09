// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'withdrawal.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$Withdrawal {

 String get id;@MoneyConverter() int get amount; String get bankName; String get maskedBankAccount; String get accountHolder;@JsonKey(unknownEnumValue: WithdrawalStatus.unknown) WithdrawalStatus get status; DateTime get createdAt; String? get rejectionReason; String? get payoutReference; DateTime? get processedAt;
/// Create a copy of Withdrawal
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$WithdrawalCopyWith<Withdrawal> get copyWith => _$WithdrawalCopyWithImpl<Withdrawal>(this as Withdrawal, _$identity);

  /// Serializes this Withdrawal to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as Withdrawal;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is Withdrawal&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.amount, _this.amount) || other.amount == _this.amount)&&(identical(other.bankName, _this.bankName) || other.bankName == _this.bankName)&&(identical(other.maskedBankAccount, _this.maskedBankAccount) || other.maskedBankAccount == _this.maskedBankAccount)&&(identical(other.accountHolder, _this.accountHolder) || other.accountHolder == _this.accountHolder)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.rejectionReason, _this.rejectionReason) || other.rejectionReason == _this.rejectionReason)&&(identical(other.payoutReference, _this.payoutReference) || other.payoutReference == _this.payoutReference)&&(identical(other.processedAt, _this.processedAt) || other.processedAt == _this.processedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as Withdrawal;
  return Object.hash(runtimeType,_this.id,_this.amount,_this.bankName,_this.maskedBankAccount,_this.accountHolder,_this.status,_this.createdAt,_this.rejectionReason,_this.payoutReference,_this.processedAt);
}

@override
String toString() {
  final _this = this as Withdrawal;
  return 'Withdrawal(id: ${_this.id}, amount: ${_this.amount}, bankName: ${_this.bankName}, maskedBankAccount: ${_this.maskedBankAccount}, accountHolder: ${_this.accountHolder}, status: ${_this.status}, createdAt: ${_this.createdAt}, rejectionReason: ${_this.rejectionReason}, payoutReference: ${_this.payoutReference}, processedAt: ${_this.processedAt})';
}


}

/// @nodoc
abstract mixin class $WithdrawalCopyWith<$Res>  {
  factory $WithdrawalCopyWith(Withdrawal value, $Res Function(Withdrawal) _then) = _$WithdrawalCopyWithImpl;
@useResult
$Res call({
 String id,@MoneyConverter() int amount, String bankName, String maskedBankAccount, String accountHolder,@JsonKey(unknownEnumValue: WithdrawalStatus.unknown) WithdrawalStatus status, DateTime createdAt, String? rejectionReason, String? payoutReference, DateTime? processedAt
});




}
/// @nodoc
class _$WithdrawalCopyWithImpl<$Res>
    implements $WithdrawalCopyWith<$Res> {
  _$WithdrawalCopyWithImpl(this._self, this._then);

  final Withdrawal _self;
  final $Res Function(Withdrawal) _then;

/// Create a copy of Withdrawal
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? amount = null,Object? bankName = null,Object? maskedBankAccount = null,Object? accountHolder = null,Object? status = null,Object? createdAt = null,Object? rejectionReason = freezed,Object? payoutReference = freezed,Object? processedAt = freezed,}) {
  return _then(Withdrawal(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,bankName: null == bankName ? _self.bankName : bankName // ignore: cast_nullable_to_non_nullable
as String,maskedBankAccount: null == maskedBankAccount ? _self.maskedBankAccount : maskedBankAccount // ignore: cast_nullable_to_non_nullable
as String,accountHolder: null == accountHolder ? _self.accountHolder : accountHolder // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as WithdrawalStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,rejectionReason: freezed == rejectionReason ? _self.rejectionReason : rejectionReason // ignore: cast_nullable_to_non_nullable
as String?,payoutReference: freezed == payoutReference ? _self.payoutReference : payoutReference // ignore: cast_nullable_to_non_nullable
as String?,processedAt: freezed == processedAt ? _self.processedAt : processedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [Withdrawal].
extension WithdrawalPatterns on Withdrawal {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _Withdrawal value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _Withdrawal() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _Withdrawal value)  $default,){
final _that = this;
switch (_that) {
case _Withdrawal():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _Withdrawal value)?  $default,){
final _that = this;
switch (_that) {
case _Withdrawal() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @MoneyConverter()  int amount,  String bankName,  String maskedBankAccount,  String accountHolder, @JsonKey(unknownEnumValue: WithdrawalStatus.unknown)  WithdrawalStatus status,  DateTime createdAt,  String? rejectionReason,  String? payoutReference,  DateTime? processedAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _Withdrawal() when $default != null:
return $default(_that.id,_that.amount,_that.bankName,_that.maskedBankAccount,_that.accountHolder,_that.status,_that.createdAt,_that.rejectionReason,_that.payoutReference,_that.processedAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @MoneyConverter()  int amount,  String bankName,  String maskedBankAccount,  String accountHolder, @JsonKey(unknownEnumValue: WithdrawalStatus.unknown)  WithdrawalStatus status,  DateTime createdAt,  String? rejectionReason,  String? payoutReference,  DateTime? processedAt)  $default,) {final _that = this;
switch (_that) {
case _Withdrawal():
return $default(_that.id,_that.amount,_that.bankName,_that.maskedBankAccount,_that.accountHolder,_that.status,_that.createdAt,_that.rejectionReason,_that.payoutReference,_that.processedAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @MoneyConverter()  int amount,  String bankName,  String maskedBankAccount,  String accountHolder, @JsonKey(unknownEnumValue: WithdrawalStatus.unknown)  WithdrawalStatus status,  DateTime createdAt,  String? rejectionReason,  String? payoutReference,  DateTime? processedAt)?  $default,) {final _that = this;
switch (_that) {
case _Withdrawal() when $default != null:
return $default(_that.id,_that.amount,_that.bankName,_that.maskedBankAccount,_that.accountHolder,_that.status,_that.createdAt,_that.rejectionReason,_that.payoutReference,_that.processedAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _Withdrawal implements Withdrawal {
  const _Withdrawal({required this.id, @MoneyConverter() required this.amount, required this.bankName, required this.maskedBankAccount, required this.accountHolder, @JsonKey(unknownEnumValue: WithdrawalStatus.unknown) required this.status, required this.createdAt, this.rejectionReason, this.payoutReference, this.processedAt});
  factory _Withdrawal.fromJson(Map<String, dynamic> json) => _$WithdrawalFromJson(json);

@override final  String id;
@override@MoneyConverter() final  int amount;
@override final  String bankName;
@override final  String maskedBankAccount;
@override final  String accountHolder;
@override@JsonKey(unknownEnumValue: WithdrawalStatus.unknown) final  WithdrawalStatus status;
@override final  DateTime createdAt;
@override final  String? rejectionReason;
@override final  String? payoutReference;
@override final  DateTime? processedAt;

/// Create a copy of Withdrawal
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$WithdrawalCopyWith<_Withdrawal> get copyWith => __$WithdrawalCopyWithImpl<_Withdrawal>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$WithdrawalToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _Withdrawal&&(identical(other.id, id) || other.id == id)&&(identical(other.amount, amount) || other.amount == amount)&&(identical(other.bankName, bankName) || other.bankName == bankName)&&(identical(other.maskedBankAccount, maskedBankAccount) || other.maskedBankAccount == maskedBankAccount)&&(identical(other.accountHolder, accountHolder) || other.accountHolder == accountHolder)&&(identical(other.status, status) || other.status == status)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.rejectionReason, rejectionReason) || other.rejectionReason == rejectionReason)&&(identical(other.payoutReference, payoutReference) || other.payoutReference == payoutReference)&&(identical(other.processedAt, processedAt) || other.processedAt == processedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,amount,bankName,maskedBankAccount,accountHolder,status,createdAt,rejectionReason,payoutReference,processedAt);
}

@override
String toString() {
    return 'Withdrawal(id: $id, amount: $amount, bankName: $bankName, maskedBankAccount: $maskedBankAccount, accountHolder: $accountHolder, status: $status, createdAt: $createdAt, rejectionReason: $rejectionReason, payoutReference: $payoutReference, processedAt: $processedAt)';
}


}

/// @nodoc
abstract mixin class _$WithdrawalCopyWith<$Res> implements $WithdrawalCopyWith<$Res> {
  factory _$WithdrawalCopyWith(_Withdrawal value, $Res Function(_Withdrawal) _then) = __$WithdrawalCopyWithImpl;
@override @useResult
$Res call({
 String id,@MoneyConverter() int amount, String bankName, String maskedBankAccount, String accountHolder,@JsonKey(unknownEnumValue: WithdrawalStatus.unknown) WithdrawalStatus status, DateTime createdAt, String? rejectionReason, String? payoutReference, DateTime? processedAt
});




}
/// @nodoc
class __$WithdrawalCopyWithImpl<$Res>
    implements _$WithdrawalCopyWith<$Res> {
  __$WithdrawalCopyWithImpl(this._self, this._then);

  final _Withdrawal _self;
  final $Res Function(_Withdrawal) _then;

/// Create a copy of Withdrawal
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? amount = null,Object? bankName = null,Object? maskedBankAccount = null,Object? accountHolder = null,Object? status = null,Object? createdAt = null,Object? rejectionReason = freezed,Object? payoutReference = freezed,Object? processedAt = freezed,}) {
  return _then(_Withdrawal(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,bankName: null == bankName ? _self.bankName : bankName // ignore: cast_nullable_to_non_nullable
as String,maskedBankAccount: null == maskedBankAccount ? _self.maskedBankAccount : maskedBankAccount // ignore: cast_nullable_to_non_nullable
as String,accountHolder: null == accountHolder ? _self.accountHolder : accountHolder // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as WithdrawalStatus,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,rejectionReason: freezed == rejectionReason ? _self.rejectionReason : rejectionReason // ignore: cast_nullable_to_non_nullable
as String?,payoutReference: freezed == payoutReference ? _self.payoutReference : payoutReference // ignore: cast_nullable_to_non_nullable
as String?,processedAt: freezed == processedAt ? _self.processedAt : processedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}

// dart format on
