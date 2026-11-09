// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'ai_status.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$AiQuota {

 int get chatLimit; int get chatRemaining; int get generateLimit; int get generateRemaining; int get transcribeLimit; int get transcribeRemaining; int get outputTokenLimit; int get outputTokensRemaining; DateTime? get resetsAt;
/// Create a copy of AiQuota
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AiQuotaCopyWith<AiQuota> get copyWith => _$AiQuotaCopyWithImpl<AiQuota>(this as AiQuota, _$identity);

  /// Serializes this AiQuota to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AiQuota;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AiQuota&&(identical(other.chatLimit, _this.chatLimit) || other.chatLimit == _this.chatLimit)&&(identical(other.chatRemaining, _this.chatRemaining) || other.chatRemaining == _this.chatRemaining)&&(identical(other.generateLimit, _this.generateLimit) || other.generateLimit == _this.generateLimit)&&(identical(other.generateRemaining, _this.generateRemaining) || other.generateRemaining == _this.generateRemaining)&&(identical(other.transcribeLimit, _this.transcribeLimit) || other.transcribeLimit == _this.transcribeLimit)&&(identical(other.transcribeRemaining, _this.transcribeRemaining) || other.transcribeRemaining == _this.transcribeRemaining)&&(identical(other.outputTokenLimit, _this.outputTokenLimit) || other.outputTokenLimit == _this.outputTokenLimit)&&(identical(other.outputTokensRemaining, _this.outputTokensRemaining) || other.outputTokensRemaining == _this.outputTokensRemaining)&&(identical(other.resetsAt, _this.resetsAt) || other.resetsAt == _this.resetsAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AiQuota;
  return Object.hash(runtimeType,_this.chatLimit,_this.chatRemaining,_this.generateLimit,_this.generateRemaining,_this.transcribeLimit,_this.transcribeRemaining,_this.outputTokenLimit,_this.outputTokensRemaining,_this.resetsAt);
}

@override
String toString() {
  final _this = this as AiQuota;
  return 'AiQuota(chatLimit: ${_this.chatLimit}, chatRemaining: ${_this.chatRemaining}, generateLimit: ${_this.generateLimit}, generateRemaining: ${_this.generateRemaining}, transcribeLimit: ${_this.transcribeLimit}, transcribeRemaining: ${_this.transcribeRemaining}, outputTokenLimit: ${_this.outputTokenLimit}, outputTokensRemaining: ${_this.outputTokensRemaining}, resetsAt: ${_this.resetsAt})';
}


}

/// @nodoc
abstract mixin class $AiQuotaCopyWith<$Res>  {
  factory $AiQuotaCopyWith(AiQuota value, $Res Function(AiQuota) _then) = _$AiQuotaCopyWithImpl;
@useResult
$Res call({
 int chatLimit, int chatRemaining, int generateLimit, int generateRemaining, int transcribeLimit, int transcribeRemaining, int outputTokenLimit, int outputTokensRemaining, DateTime? resetsAt
});




}
/// @nodoc
class _$AiQuotaCopyWithImpl<$Res>
    implements $AiQuotaCopyWith<$Res> {
  _$AiQuotaCopyWithImpl(this._self, this._then);

  final AiQuota _self;
  final $Res Function(AiQuota) _then;

/// Create a copy of AiQuota
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? chatLimit = null,Object? chatRemaining = null,Object? generateLimit = null,Object? generateRemaining = null,Object? transcribeLimit = null,Object? transcribeRemaining = null,Object? outputTokenLimit = null,Object? outputTokensRemaining = null,Object? resetsAt = freezed,}) {
  return _then(AiQuota(
chatLimit: null == chatLimit ? _self.chatLimit : chatLimit // ignore: cast_nullable_to_non_nullable
as int,chatRemaining: null == chatRemaining ? _self.chatRemaining : chatRemaining // ignore: cast_nullable_to_non_nullable
as int,generateLimit: null == generateLimit ? _self.generateLimit : generateLimit // ignore: cast_nullable_to_non_nullable
as int,generateRemaining: null == generateRemaining ? _self.generateRemaining : generateRemaining // ignore: cast_nullable_to_non_nullable
as int,transcribeLimit: null == transcribeLimit ? _self.transcribeLimit : transcribeLimit // ignore: cast_nullable_to_non_nullable
as int,transcribeRemaining: null == transcribeRemaining ? _self.transcribeRemaining : transcribeRemaining // ignore: cast_nullable_to_non_nullable
as int,outputTokenLimit: null == outputTokenLimit ? _self.outputTokenLimit : outputTokenLimit // ignore: cast_nullable_to_non_nullable
as int,outputTokensRemaining: null == outputTokensRemaining ? _self.outputTokensRemaining : outputTokensRemaining // ignore: cast_nullable_to_non_nullable
as int,resetsAt: freezed == resetsAt ? _self.resetsAt : resetsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [AiQuota].
extension AiQuotaPatterns on AiQuota {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AiQuota value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AiQuota() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AiQuota value)  $default,){
final _that = this;
switch (_that) {
case _AiQuota():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AiQuota value)?  $default,){
final _that = this;
switch (_that) {
case _AiQuota() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int chatLimit,  int chatRemaining,  int generateLimit,  int generateRemaining,  int transcribeLimit,  int transcribeRemaining,  int outputTokenLimit,  int outputTokensRemaining,  DateTime? resetsAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AiQuota() when $default != null:
return $default(_that.chatLimit,_that.chatRemaining,_that.generateLimit,_that.generateRemaining,_that.transcribeLimit,_that.transcribeRemaining,_that.outputTokenLimit,_that.outputTokensRemaining,_that.resetsAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int chatLimit,  int chatRemaining,  int generateLimit,  int generateRemaining,  int transcribeLimit,  int transcribeRemaining,  int outputTokenLimit,  int outputTokensRemaining,  DateTime? resetsAt)  $default,) {final _that = this;
switch (_that) {
case _AiQuota():
return $default(_that.chatLimit,_that.chatRemaining,_that.generateLimit,_that.generateRemaining,_that.transcribeLimit,_that.transcribeRemaining,_that.outputTokenLimit,_that.outputTokensRemaining,_that.resetsAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int chatLimit,  int chatRemaining,  int generateLimit,  int generateRemaining,  int transcribeLimit,  int transcribeRemaining,  int outputTokenLimit,  int outputTokensRemaining,  DateTime? resetsAt)?  $default,) {final _that = this;
switch (_that) {
case _AiQuota() when $default != null:
return $default(_that.chatLimit,_that.chatRemaining,_that.generateLimit,_that.generateRemaining,_that.transcribeLimit,_that.transcribeRemaining,_that.outputTokenLimit,_that.outputTokensRemaining,_that.resetsAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AiQuota implements AiQuota {
  const _AiQuota({this.chatLimit = 0, this.chatRemaining = 0, this.generateLimit = 0, this.generateRemaining = 0, this.transcribeLimit = 0, this.transcribeRemaining = 0, this.outputTokenLimit = 0, this.outputTokensRemaining = 0, this.resetsAt});
  factory _AiQuota.fromJson(Map<String, dynamic> json) => _$AiQuotaFromJson(json);

@override@JsonKey() final  int chatLimit;
@override@JsonKey() final  int chatRemaining;
@override@JsonKey() final  int generateLimit;
@override@JsonKey() final  int generateRemaining;
@override@JsonKey() final  int transcribeLimit;
@override@JsonKey() final  int transcribeRemaining;
@override@JsonKey() final  int outputTokenLimit;
@override@JsonKey() final  int outputTokensRemaining;
@override final  DateTime? resetsAt;

/// Create a copy of AiQuota
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AiQuotaCopyWith<_AiQuota> get copyWith => __$AiQuotaCopyWithImpl<_AiQuota>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AiQuotaToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AiQuota&&(identical(other.chatLimit, chatLimit) || other.chatLimit == chatLimit)&&(identical(other.chatRemaining, chatRemaining) || other.chatRemaining == chatRemaining)&&(identical(other.generateLimit, generateLimit) || other.generateLimit == generateLimit)&&(identical(other.generateRemaining, generateRemaining) || other.generateRemaining == generateRemaining)&&(identical(other.transcribeLimit, transcribeLimit) || other.transcribeLimit == transcribeLimit)&&(identical(other.transcribeRemaining, transcribeRemaining) || other.transcribeRemaining == transcribeRemaining)&&(identical(other.outputTokenLimit, outputTokenLimit) || other.outputTokenLimit == outputTokenLimit)&&(identical(other.outputTokensRemaining, outputTokensRemaining) || other.outputTokensRemaining == outputTokensRemaining)&&(identical(other.resetsAt, resetsAt) || other.resetsAt == resetsAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,chatLimit,chatRemaining,generateLimit,generateRemaining,transcribeLimit,transcribeRemaining,outputTokenLimit,outputTokensRemaining,resetsAt);
}

@override
String toString() {
    return 'AiQuota(chatLimit: $chatLimit, chatRemaining: $chatRemaining, generateLimit: $generateLimit, generateRemaining: $generateRemaining, transcribeLimit: $transcribeLimit, transcribeRemaining: $transcribeRemaining, outputTokenLimit: $outputTokenLimit, outputTokensRemaining: $outputTokensRemaining, resetsAt: $resetsAt)';
}


}

/// @nodoc
abstract mixin class _$AiQuotaCopyWith<$Res> implements $AiQuotaCopyWith<$Res> {
  factory _$AiQuotaCopyWith(_AiQuota value, $Res Function(_AiQuota) _then) = __$AiQuotaCopyWithImpl;
@override @useResult
$Res call({
 int chatLimit, int chatRemaining, int generateLimit, int generateRemaining, int transcribeLimit, int transcribeRemaining, int outputTokenLimit, int outputTokensRemaining, DateTime? resetsAt
});




}
/// @nodoc
class __$AiQuotaCopyWithImpl<$Res>
    implements _$AiQuotaCopyWith<$Res> {
  __$AiQuotaCopyWithImpl(this._self, this._then);

  final _AiQuota _self;
  final $Res Function(_AiQuota) _then;

/// Create a copy of AiQuota
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? chatLimit = null,Object? chatRemaining = null,Object? generateLimit = null,Object? generateRemaining = null,Object? transcribeLimit = null,Object? transcribeRemaining = null,Object? outputTokenLimit = null,Object? outputTokensRemaining = null,Object? resetsAt = freezed,}) {
  return _then(_AiQuota(
chatLimit: null == chatLimit ? _self.chatLimit : chatLimit // ignore: cast_nullable_to_non_nullable
as int,chatRemaining: null == chatRemaining ? _self.chatRemaining : chatRemaining // ignore: cast_nullable_to_non_nullable
as int,generateLimit: null == generateLimit ? _self.generateLimit : generateLimit // ignore: cast_nullable_to_non_nullable
as int,generateRemaining: null == generateRemaining ? _self.generateRemaining : generateRemaining // ignore: cast_nullable_to_non_nullable
as int,transcribeLimit: null == transcribeLimit ? _self.transcribeLimit : transcribeLimit // ignore: cast_nullable_to_non_nullable
as int,transcribeRemaining: null == transcribeRemaining ? _self.transcribeRemaining : transcribeRemaining // ignore: cast_nullable_to_non_nullable
as int,outputTokenLimit: null == outputTokenLimit ? _self.outputTokenLimit : outputTokenLimit // ignore: cast_nullable_to_non_nullable
as int,outputTokensRemaining: null == outputTokensRemaining ? _self.outputTokensRemaining : outputTokensRemaining // ignore: cast_nullable_to_non_nullable
as int,resetsAt: freezed == resetsAt ? _self.resetsAt : resetsAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$AiStatus {

 bool get available; bool get enabled; bool get chat; bool get embeddings; bool get speech; String get model; bool get local; AiQuota get quota;
/// Create a copy of AiStatus
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AiStatusCopyWith<AiStatus> get copyWith => _$AiStatusCopyWithImpl<AiStatus>(this as AiStatus, _$identity);

  /// Serializes this AiStatus to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AiStatus;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AiStatus&&(identical(other.available, _this.available) || other.available == _this.available)&&(identical(other.enabled, _this.enabled) || other.enabled == _this.enabled)&&(identical(other.chat, _this.chat) || other.chat == _this.chat)&&(identical(other.embeddings, _this.embeddings) || other.embeddings == _this.embeddings)&&(identical(other.speech, _this.speech) || other.speech == _this.speech)&&(identical(other.model, _this.model) || other.model == _this.model)&&(identical(other.local, _this.local) || other.local == _this.local)&&(identical(other.quota, _this.quota) || other.quota == _this.quota));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AiStatus;
  return Object.hash(runtimeType,_this.available,_this.enabled,_this.chat,_this.embeddings,_this.speech,_this.model,_this.local,_this.quota);
}

@override
String toString() {
  final _this = this as AiStatus;
  return 'AiStatus(available: ${_this.available}, enabled: ${_this.enabled}, chat: ${_this.chat}, embeddings: ${_this.embeddings}, speech: ${_this.speech}, model: ${_this.model}, local: ${_this.local}, quota: ${_this.quota})';
}


}

/// @nodoc
abstract mixin class $AiStatusCopyWith<$Res>  {
  factory $AiStatusCopyWith(AiStatus value, $Res Function(AiStatus) _then) = _$AiStatusCopyWithImpl;
@useResult
$Res call({
 bool available, bool enabled, bool chat, bool embeddings, bool speech, String model, bool local, AiQuota quota
});


$AiQuotaCopyWith<$Res> get quota;

}
/// @nodoc
class _$AiStatusCopyWithImpl<$Res>
    implements $AiStatusCopyWith<$Res> {
  _$AiStatusCopyWithImpl(this._self, this._then);

  final AiStatus _self;
  final $Res Function(AiStatus) _then;

/// Create a copy of AiStatus
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? available = null,Object? enabled = null,Object? chat = null,Object? embeddings = null,Object? speech = null,Object? model = null,Object? local = null,Object? quota = null,}) {
  return _then(AiStatus(
available: null == available ? _self.available : available // ignore: cast_nullable_to_non_nullable
as bool,enabled: null == enabled ? _self.enabled : enabled // ignore: cast_nullable_to_non_nullable
as bool,chat: null == chat ? _self.chat : chat // ignore: cast_nullable_to_non_nullable
as bool,embeddings: null == embeddings ? _self.embeddings : embeddings // ignore: cast_nullable_to_non_nullable
as bool,speech: null == speech ? _self.speech : speech // ignore: cast_nullable_to_non_nullable
as bool,model: null == model ? _self.model : model // ignore: cast_nullable_to_non_nullable
as String,local: null == local ? _self.local : local // ignore: cast_nullable_to_non_nullable
as bool,quota: null == quota ? _self.quota : quota // ignore: cast_nullable_to_non_nullable
as AiQuota,
  ));
}
/// Create a copy of AiStatus
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$AiQuotaCopyWith<$Res> get quota {
  
  return $AiQuotaCopyWith<$Res>(_self.quota, (value) {
    return _then(_self.copyWith(quota: value));
  });
}
}


/// Adds pattern-matching-related methods to [AiStatus].
extension AiStatusPatterns on AiStatus {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AiStatus value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AiStatus() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AiStatus value)  $default,){
final _that = this;
switch (_that) {
case _AiStatus():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AiStatus value)?  $default,){
final _that = this;
switch (_that) {
case _AiStatus() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( bool available,  bool enabled,  bool chat,  bool embeddings,  bool speech,  String model,  bool local,  AiQuota quota)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AiStatus() when $default != null:
return $default(_that.available,_that.enabled,_that.chat,_that.embeddings,_that.speech,_that.model,_that.local,_that.quota);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( bool available,  bool enabled,  bool chat,  bool embeddings,  bool speech,  String model,  bool local,  AiQuota quota)  $default,) {final _that = this;
switch (_that) {
case _AiStatus():
return $default(_that.available,_that.enabled,_that.chat,_that.embeddings,_that.speech,_that.model,_that.local,_that.quota);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( bool available,  bool enabled,  bool chat,  bool embeddings,  bool speech,  String model,  bool local,  AiQuota quota)?  $default,) {final _that = this;
switch (_that) {
case _AiStatus() when $default != null:
return $default(_that.available,_that.enabled,_that.chat,_that.embeddings,_that.speech,_that.model,_that.local,_that.quota);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AiStatus implements AiStatus {
  const _AiStatus({this.available = false, this.enabled = true, this.chat = false, this.embeddings = false, this.speech = false, this.model = '', this.local = true, this.quota = const AiQuota()});
  factory _AiStatus.fromJson(Map<String, dynamic> json) => _$AiStatusFromJson(json);

@override@JsonKey() final  bool available;
@override@JsonKey() final  bool enabled;
@override@JsonKey() final  bool chat;
@override@JsonKey() final  bool embeddings;
@override@JsonKey() final  bool speech;
@override@JsonKey() final  String model;
@override@JsonKey() final  bool local;
@override@JsonKey() final  AiQuota quota;

/// Create a copy of AiStatus
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AiStatusCopyWith<_AiStatus> get copyWith => __$AiStatusCopyWithImpl<_AiStatus>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AiStatusToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AiStatus&&(identical(other.available, available) || other.available == available)&&(identical(other.enabled, enabled) || other.enabled == enabled)&&(identical(other.chat, chat) || other.chat == chat)&&(identical(other.embeddings, embeddings) || other.embeddings == embeddings)&&(identical(other.speech, speech) || other.speech == speech)&&(identical(other.model, model) || other.model == model)&&(identical(other.local, local) || other.local == local)&&(identical(other.quota, quota) || other.quota == quota));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,available,enabled,chat,embeddings,speech,model,local,quota);
}

@override
String toString() {
    return 'AiStatus(available: $available, enabled: $enabled, chat: $chat, embeddings: $embeddings, speech: $speech, model: $model, local: $local, quota: $quota)';
}


}

/// @nodoc
abstract mixin class _$AiStatusCopyWith<$Res> implements $AiStatusCopyWith<$Res> {
  factory _$AiStatusCopyWith(_AiStatus value, $Res Function(_AiStatus) _then) = __$AiStatusCopyWithImpl;
@override @useResult
$Res call({
 bool available, bool enabled, bool chat, bool embeddings, bool speech, String model, bool local, AiQuota quota
});


@override $AiQuotaCopyWith<$Res> get quota;

}
/// @nodoc
class __$AiStatusCopyWithImpl<$Res>
    implements _$AiStatusCopyWith<$Res> {
  __$AiStatusCopyWithImpl(this._self, this._then);

  final _AiStatus _self;
  final $Res Function(_AiStatus) _then;

/// Create a copy of AiStatus
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? available = null,Object? enabled = null,Object? chat = null,Object? embeddings = null,Object? speech = null,Object? model = null,Object? local = null,Object? quota = null,}) {
  return _then(_AiStatus(
available: null == available ? _self.available : available // ignore: cast_nullable_to_non_nullable
as bool,enabled: null == enabled ? _self.enabled : enabled // ignore: cast_nullable_to_non_nullable
as bool,chat: null == chat ? _self.chat : chat // ignore: cast_nullable_to_non_nullable
as bool,embeddings: null == embeddings ? _self.embeddings : embeddings // ignore: cast_nullable_to_non_nullable
as bool,speech: null == speech ? _self.speech : speech // ignore: cast_nullable_to_non_nullable
as bool,model: null == model ? _self.model : model // ignore: cast_nullable_to_non_nullable
as String,local: null == local ? _self.local : local // ignore: cast_nullable_to_non_nullable
as bool,quota: null == quota ? _self.quota : quota // ignore: cast_nullable_to_non_nullable
as AiQuota,
  ));
}

/// Create a copy of AiStatus
/// with the given fields replaced by the non-null parameter values.
@override
@pragma('vm:prefer-inline')
$AiQuotaCopyWith<$Res> get quota {
  
  return $AiQuotaCopyWith<$Res>(_self.quota, (value) {
    return _then(_self.copyWith(quota: value));
  });
}
}

// dart format on
