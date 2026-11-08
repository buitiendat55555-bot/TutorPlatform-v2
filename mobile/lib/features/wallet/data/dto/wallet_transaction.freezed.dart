// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'wallet_transaction.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$WalletTransaction {

 String get id;@JsonKey(unknownEnumValue: JournalType.unknown) JournalType get journalType;@JsonKey(unknownEnumValue: LedgerAccount.unknown) LedgerAccount get account;@MoneyConverter() int get amount;@MoneyConverter() int get balanceAfter; String get description; DateTime get createdAt; String? get journalId; String? get bookingId; String? get withdrawalId;
/// Create a copy of WalletTransaction
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$WalletTransactionCopyWith<WalletTransaction> get copyWith => _$WalletTransactionCopyWithImpl<WalletTransaction>(this as WalletTransaction, _$identity);

  /// Serializes this WalletTransaction to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as WalletTransaction;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is WalletTransaction&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.journalType, _this.journalType) || other.journalType == _this.journalType)&&(identical(other.account, _this.account) || other.account == _this.account)&&(identical(other.amount, _this.amount) || other.amount == _this.amount)&&(identical(other.balanceAfter, _this.balanceAfter) || other.balanceAfter == _this.balanceAfter)&&(identical(other.description, _this.description) || other.description == _this.description)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.journalId, _this.journalId) || other.journalId == _this.journalId)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.withdrawalId, _this.withdrawalId) || other.withdrawalId == _this.withdrawalId));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as WalletTransaction;
  return Object.hash(runtimeType,_this.id,_this.journalType,_this.account,_this.amount,_this.balanceAfter,_this.description,_this.createdAt,_this.journalId,_this.bookingId,_this.withdrawalId);
}

@override
String toString() {
  final _this = this as WalletTransaction;
  return 'WalletTransaction(id: ${_this.id}, journalType: ${_this.journalType}, account: ${_this.account}, amount: ${_this.amount}, balanceAfter: ${_this.balanceAfter}, description: ${_this.description}, createdAt: ${_this.createdAt}, journalId: ${_this.journalId}, bookingId: ${_this.bookingId}, withdrawalId: ${_this.withdrawalId})';
}


}

/// @nodoc
abstract mixin class $WalletTransactionCopyWith<$Res>  {
  factory $WalletTransactionCopyWith(WalletTransaction value, $Res Function(WalletTransaction) _then) = _$WalletTransactionCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: JournalType.unknown) JournalType journalType,@JsonKey(unknownEnumValue: LedgerAccount.unknown) LedgerAccount account,@MoneyConverter() int amount,@MoneyConverter() int balanceAfter, String description, DateTime createdAt, String? journalId, String? bookingId, String? withdrawalId
});




}
/// @nodoc
class _$WalletTransactionCopyWithImpl<$Res>
    implements $WalletTransactionCopyWith<$Res> {
  _$WalletTransactionCopyWithImpl(this._self, this._then);

  final WalletTransaction _self;
  final $Res Function(WalletTransaction) _then;

/// Create a copy of WalletTransaction
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? journalType = null,Object? account = null,Object? amount = null,Object? balanceAfter = null,Object? description = null,Object? createdAt = null,Object? journalId = freezed,Object? bookingId = freezed,Object? withdrawalId = freezed,}) {
  return _then(WalletTransaction(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,journalType: null == journalType ? _self.journalType : journalType // ignore: cast_nullable_to_non_nullable
as JournalType,account: null == account ? _self.account : account // ignore: cast_nullable_to_non_nullable
as LedgerAccount,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,balanceAfter: null == balanceAfter ? _self.balanceAfter : balanceAfter // ignore: cast_nullable_to_non_nullable
as int,description: null == description ? _self.description : description // ignore: cast_nullable_to_non_nullable
as String,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,journalId: freezed == journalId ? _self.journalId : journalId // ignore: cast_nullable_to_non_nullable
as String?,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,withdrawalId: freezed == withdrawalId ? _self.withdrawalId : withdrawalId // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [WalletTransaction].
extension WalletTransactionPatterns on WalletTransaction {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _WalletTransaction value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _WalletTransaction() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _WalletTransaction value)  $default,){
final _that = this;
switch (_that) {
case _WalletTransaction():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _WalletTransaction value)?  $default,){
final _that = this;
switch (_that) {
case _WalletTransaction() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: JournalType.unknown)  JournalType journalType, @JsonKey(unknownEnumValue: LedgerAccount.unknown)  LedgerAccount account, @MoneyConverter()  int amount, @MoneyConverter()  int balanceAfter,  String description,  DateTime createdAt,  String? journalId,  String? bookingId,  String? withdrawalId)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _WalletTransaction() when $default != null:
return $default(_that.id,_that.journalType,_that.account,_that.amount,_that.balanceAfter,_that.description,_that.createdAt,_that.journalId,_that.bookingId,_that.withdrawalId);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: JournalType.unknown)  JournalType journalType, @JsonKey(unknownEnumValue: LedgerAccount.unknown)  LedgerAccount account, @MoneyConverter()  int amount, @MoneyConverter()  int balanceAfter,  String description,  DateTime createdAt,  String? journalId,  String? bookingId,  String? withdrawalId)  $default,) {final _that = this;
switch (_that) {
case _WalletTransaction():
return $default(_that.id,_that.journalType,_that.account,_that.amount,_that.balanceAfter,_that.description,_that.createdAt,_that.journalId,_that.bookingId,_that.withdrawalId);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: JournalType.unknown)  JournalType journalType, @JsonKey(unknownEnumValue: LedgerAccount.unknown)  LedgerAccount account, @MoneyConverter()  int amount, @MoneyConverter()  int balanceAfter,  String description,  DateTime createdAt,  String? journalId,  String? bookingId,  String? withdrawalId)?  $default,) {final _that = this;
switch (_that) {
case _WalletTransaction() when $default != null:
return $default(_that.id,_that.journalType,_that.account,_that.amount,_that.balanceAfter,_that.description,_that.createdAt,_that.journalId,_that.bookingId,_that.withdrawalId);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _WalletTransaction implements WalletTransaction {
  const _WalletTransaction({required this.id, @JsonKey(unknownEnumValue: JournalType.unknown) required this.journalType, @JsonKey(unknownEnumValue: LedgerAccount.unknown) required this.account, @MoneyConverter() required this.amount, @MoneyConverter() required this.balanceAfter, required this.description, required this.createdAt, this.journalId, this.bookingId, this.withdrawalId});
  factory _WalletTransaction.fromJson(Map<String, dynamic> json) => _$WalletTransactionFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: JournalType.unknown) final  JournalType journalType;
@override@JsonKey(unknownEnumValue: LedgerAccount.unknown) final  LedgerAccount account;
@override@MoneyConverter() final  int amount;
@override@MoneyConverter() final  int balanceAfter;
@override final  String description;
@override final  DateTime createdAt;
@override final  String? journalId;
@override final  String? bookingId;
@override final  String? withdrawalId;

/// Create a copy of WalletTransaction
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$WalletTransactionCopyWith<_WalletTransaction> get copyWith => __$WalletTransactionCopyWithImpl<_WalletTransaction>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$WalletTransactionToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _WalletTransaction&&(identical(other.id, id) || other.id == id)&&(identical(other.journalType, journalType) || other.journalType == journalType)&&(identical(other.account, account) || other.account == account)&&(identical(other.amount, amount) || other.amount == amount)&&(identical(other.balanceAfter, balanceAfter) || other.balanceAfter == balanceAfter)&&(identical(other.description, description) || other.description == description)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.journalId, journalId) || other.journalId == journalId)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.withdrawalId, withdrawalId) || other.withdrawalId == withdrawalId));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,journalType,account,amount,balanceAfter,description,createdAt,journalId,bookingId,withdrawalId);
}

@override
String toString() {
    return 'WalletTransaction(id: $id, journalType: $journalType, account: $account, amount: $amount, balanceAfter: $balanceAfter, description: $description, createdAt: $createdAt, journalId: $journalId, bookingId: $bookingId, withdrawalId: $withdrawalId)';
}


}

/// @nodoc
abstract mixin class _$WalletTransactionCopyWith<$Res> implements $WalletTransactionCopyWith<$Res> {
  factory _$WalletTransactionCopyWith(_WalletTransaction value, $Res Function(_WalletTransaction) _then) = __$WalletTransactionCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: JournalType.unknown) JournalType journalType,@JsonKey(unknownEnumValue: LedgerAccount.unknown) LedgerAccount account,@MoneyConverter() int amount,@MoneyConverter() int balanceAfter, String description, DateTime createdAt, String? journalId, String? bookingId, String? withdrawalId
});




}
/// @nodoc
class __$WalletTransactionCopyWithImpl<$Res>
    implements _$WalletTransactionCopyWith<$Res> {
  __$WalletTransactionCopyWithImpl(this._self, this._then);

  final _WalletTransaction _self;
  final $Res Function(_WalletTransaction) _then;

/// Create a copy of WalletTransaction
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? journalType = null,Object? account = null,Object? amount = null,Object? balanceAfter = null,Object? description = null,Object? createdAt = null,Object? journalId = freezed,Object? bookingId = freezed,Object? withdrawalId = freezed,}) {
  return _then(_WalletTransaction(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,journalType: null == journalType ? _self.journalType : journalType // ignore: cast_nullable_to_non_nullable
as JournalType,account: null == account ? _self.account : account // ignore: cast_nullable_to_non_nullable
as LedgerAccount,amount: null == amount ? _self.amount : amount // ignore: cast_nullable_to_non_nullable
as int,balanceAfter: null == balanceAfter ? _self.balanceAfter : balanceAfter // ignore: cast_nullable_to_non_nullable
as int,description: null == description ? _self.description : description // ignore: cast_nullable_to_non_nullable
as String,createdAt: null == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime,journalId: freezed == journalId ? _self.journalId : journalId // ignore: cast_nullable_to_non_nullable
as String?,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,withdrawalId: freezed == withdrawalId ? _self.withdrawalId : withdrawalId // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
