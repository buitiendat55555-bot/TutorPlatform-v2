// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'ai_conversation.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$AiConversation {

 String get id; String get title; DateTime get lastMessageAt; String? get subjectId; String? get bookingId; int get messageCount; DateTime? get createdAt;
/// Create a copy of AiConversation
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AiConversationCopyWith<AiConversation> get copyWith => _$AiConversationCopyWithImpl<AiConversation>(this as AiConversation, _$identity);

  /// Serializes this AiConversation to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AiConversation;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AiConversation&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.lastMessageAt, _this.lastMessageAt) || other.lastMessageAt == _this.lastMessageAt)&&(identical(other.subjectId, _this.subjectId) || other.subjectId == _this.subjectId)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.messageCount, _this.messageCount) || other.messageCount == _this.messageCount)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AiConversation;
  return Object.hash(runtimeType,_this.id,_this.title,_this.lastMessageAt,_this.subjectId,_this.bookingId,_this.messageCount,_this.createdAt);
}

@override
String toString() {
  final _this = this as AiConversation;
  return 'AiConversation(id: ${_this.id}, title: ${_this.title}, lastMessageAt: ${_this.lastMessageAt}, subjectId: ${_this.subjectId}, bookingId: ${_this.bookingId}, messageCount: ${_this.messageCount}, createdAt: ${_this.createdAt})';
}


}

/// @nodoc
abstract mixin class $AiConversationCopyWith<$Res>  {
  factory $AiConversationCopyWith(AiConversation value, $Res Function(AiConversation) _then) = _$AiConversationCopyWithImpl;
@useResult
$Res call({
 String id, String title, DateTime lastMessageAt, String? subjectId, String? bookingId, int messageCount, DateTime? createdAt
});




}
/// @nodoc
class _$AiConversationCopyWithImpl<$Res>
    implements $AiConversationCopyWith<$Res> {
  _$AiConversationCopyWithImpl(this._self, this._then);

  final AiConversation _self;
  final $Res Function(AiConversation) _then;

/// Create a copy of AiConversation
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? title = null,Object? lastMessageAt = null,Object? subjectId = freezed,Object? bookingId = freezed,Object? messageCount = null,Object? createdAt = freezed,}) {
  return _then(AiConversation(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,lastMessageAt: null == lastMessageAt ? _self.lastMessageAt : lastMessageAt // ignore: cast_nullable_to_non_nullable
as DateTime,subjectId: freezed == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String?,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,messageCount: null == messageCount ? _self.messageCount : messageCount // ignore: cast_nullable_to_non_nullable
as int,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [AiConversation].
extension AiConversationPatterns on AiConversation {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AiConversation value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AiConversation() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AiConversation value)  $default,){
final _that = this;
switch (_that) {
case _AiConversation():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AiConversation value)?  $default,){
final _that = this;
switch (_that) {
case _AiConversation() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String title,  DateTime lastMessageAt,  String? subjectId,  String? bookingId,  int messageCount,  DateTime? createdAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AiConversation() when $default != null:
return $default(_that.id,_that.title,_that.lastMessageAt,_that.subjectId,_that.bookingId,_that.messageCount,_that.createdAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String title,  DateTime lastMessageAt,  String? subjectId,  String? bookingId,  int messageCount,  DateTime? createdAt)  $default,) {final _that = this;
switch (_that) {
case _AiConversation():
return $default(_that.id,_that.title,_that.lastMessageAt,_that.subjectId,_that.bookingId,_that.messageCount,_that.createdAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String title,  DateTime lastMessageAt,  String? subjectId,  String? bookingId,  int messageCount,  DateTime? createdAt)?  $default,) {final _that = this;
switch (_that) {
case _AiConversation() when $default != null:
return $default(_that.id,_that.title,_that.lastMessageAt,_that.subjectId,_that.bookingId,_that.messageCount,_that.createdAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AiConversation implements AiConversation {
  const _AiConversation({required this.id, required this.title, required this.lastMessageAt, this.subjectId, this.bookingId, this.messageCount = 0, this.createdAt});
  factory _AiConversation.fromJson(Map<String, dynamic> json) => _$AiConversationFromJson(json);

@override final  String id;
@override final  String title;
@override final  DateTime lastMessageAt;
@override final  String? subjectId;
@override final  String? bookingId;
@override@JsonKey() final  int messageCount;
@override final  DateTime? createdAt;

/// Create a copy of AiConversation
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AiConversationCopyWith<_AiConversation> get copyWith => __$AiConversationCopyWithImpl<_AiConversation>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AiConversationToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AiConversation&&(identical(other.id, id) || other.id == id)&&(identical(other.title, title) || other.title == title)&&(identical(other.lastMessageAt, lastMessageAt) || other.lastMessageAt == lastMessageAt)&&(identical(other.subjectId, subjectId) || other.subjectId == subjectId)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.messageCount, messageCount) || other.messageCount == messageCount)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,title,lastMessageAt,subjectId,bookingId,messageCount,createdAt);
}

@override
String toString() {
    return 'AiConversation(id: $id, title: $title, lastMessageAt: $lastMessageAt, subjectId: $subjectId, bookingId: $bookingId, messageCount: $messageCount, createdAt: $createdAt)';
}


}

/// @nodoc
abstract mixin class _$AiConversationCopyWith<$Res> implements $AiConversationCopyWith<$Res> {
  factory _$AiConversationCopyWith(_AiConversation value, $Res Function(_AiConversation) _then) = __$AiConversationCopyWithImpl;
@override @useResult
$Res call({
 String id, String title, DateTime lastMessageAt, String? subjectId, String? bookingId, int messageCount, DateTime? createdAt
});




}
/// @nodoc
class __$AiConversationCopyWithImpl<$Res>
    implements _$AiConversationCopyWith<$Res> {
  __$AiConversationCopyWithImpl(this._self, this._then);

  final _AiConversation _self;
  final $Res Function(_AiConversation) _then;

/// Create a copy of AiConversation
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? title = null,Object? lastMessageAt = null,Object? subjectId = freezed,Object? bookingId = freezed,Object? messageCount = null,Object? createdAt = freezed,}) {
  return _then(_AiConversation(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,lastMessageAt: null == lastMessageAt ? _self.lastMessageAt : lastMessageAt // ignore: cast_nullable_to_non_nullable
as DateTime,subjectId: freezed == subjectId ? _self.subjectId : subjectId // ignore: cast_nullable_to_non_nullable
as String?,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,messageCount: null == messageCount ? _self.messageCount : messageCount // ignore: cast_nullable_to_non_nullable
as int,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$AiStoredCitation {

 int get index; String get documentId; String get chunkId; String get title; int? get page;
/// Create a copy of AiStoredCitation
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AiStoredCitationCopyWith<AiStoredCitation> get copyWith => _$AiStoredCitationCopyWithImpl<AiStoredCitation>(this as AiStoredCitation, _$identity);

  /// Serializes this AiStoredCitation to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AiStoredCitation;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AiStoredCitation&&(identical(other.index, _this.index) || other.index == _this.index)&&(identical(other.documentId, _this.documentId) || other.documentId == _this.documentId)&&(identical(other.chunkId, _this.chunkId) || other.chunkId == _this.chunkId)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.page, _this.page) || other.page == _this.page));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AiStoredCitation;
  return Object.hash(runtimeType,_this.index,_this.documentId,_this.chunkId,_this.title,_this.page);
}

@override
String toString() {
  final _this = this as AiStoredCitation;
  return 'AiStoredCitation(index: ${_this.index}, documentId: ${_this.documentId}, chunkId: ${_this.chunkId}, title: ${_this.title}, page: ${_this.page})';
}


}

/// @nodoc
abstract mixin class $AiStoredCitationCopyWith<$Res>  {
  factory $AiStoredCitationCopyWith(AiStoredCitation value, $Res Function(AiStoredCitation) _then) = _$AiStoredCitationCopyWithImpl;
@useResult
$Res call({
 int index, String documentId, String chunkId, String title, int? page
});




}
/// @nodoc
class _$AiStoredCitationCopyWithImpl<$Res>
    implements $AiStoredCitationCopyWith<$Res> {
  _$AiStoredCitationCopyWithImpl(this._self, this._then);

  final AiStoredCitation _self;
  final $Res Function(AiStoredCitation) _then;

/// Create a copy of AiStoredCitation
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? index = null,Object? documentId = null,Object? chunkId = null,Object? title = null,Object? page = freezed,}) {
  return _then(AiStoredCitation(
index: null == index ? _self.index : index // ignore: cast_nullable_to_non_nullable
as int,documentId: null == documentId ? _self.documentId : documentId // ignore: cast_nullable_to_non_nullable
as String,chunkId: null == chunkId ? _self.chunkId : chunkId // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,page: freezed == page ? _self.page : page // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}

}


/// Adds pattern-matching-related methods to [AiStoredCitation].
extension AiStoredCitationPatterns on AiStoredCitation {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AiStoredCitation value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AiStoredCitation() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AiStoredCitation value)  $default,){
final _that = this;
switch (_that) {
case _AiStoredCitation():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AiStoredCitation value)?  $default,){
final _that = this;
switch (_that) {
case _AiStoredCitation() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( int index,  String documentId,  String chunkId,  String title,  int? page)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AiStoredCitation() when $default != null:
return $default(_that.index,_that.documentId,_that.chunkId,_that.title,_that.page);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( int index,  String documentId,  String chunkId,  String title,  int? page)  $default,) {final _that = this;
switch (_that) {
case _AiStoredCitation():
return $default(_that.index,_that.documentId,_that.chunkId,_that.title,_that.page);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( int index,  String documentId,  String chunkId,  String title,  int? page)?  $default,) {final _that = this;
switch (_that) {
case _AiStoredCitation() when $default != null:
return $default(_that.index,_that.documentId,_that.chunkId,_that.title,_that.page);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AiStoredCitation implements AiStoredCitation {
  const _AiStoredCitation({required this.index, required this.documentId, required this.chunkId, required this.title, this.page});
  factory _AiStoredCitation.fromJson(Map<String, dynamic> json) => _$AiStoredCitationFromJson(json);

@override final  int index;
@override final  String documentId;
@override final  String chunkId;
@override final  String title;
@override final  int? page;

/// Create a copy of AiStoredCitation
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AiStoredCitationCopyWith<_AiStoredCitation> get copyWith => __$AiStoredCitationCopyWithImpl<_AiStoredCitation>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AiStoredCitationToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AiStoredCitation&&(identical(other.index, index) || other.index == index)&&(identical(other.documentId, documentId) || other.documentId == documentId)&&(identical(other.chunkId, chunkId) || other.chunkId == chunkId)&&(identical(other.title, title) || other.title == title)&&(identical(other.page, page) || other.page == page));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,index,documentId,chunkId,title,page);
}

@override
String toString() {
    return 'AiStoredCitation(index: $index, documentId: $documentId, chunkId: $chunkId, title: $title, page: $page)';
}


}

/// @nodoc
abstract mixin class _$AiStoredCitationCopyWith<$Res> implements $AiStoredCitationCopyWith<$Res> {
  factory _$AiStoredCitationCopyWith(_AiStoredCitation value, $Res Function(_AiStoredCitation) _then) = __$AiStoredCitationCopyWithImpl;
@override @useResult
$Res call({
 int index, String documentId, String chunkId, String title, int? page
});




}
/// @nodoc
class __$AiStoredCitationCopyWithImpl<$Res>
    implements _$AiStoredCitationCopyWith<$Res> {
  __$AiStoredCitationCopyWithImpl(this._self, this._then);

  final _AiStoredCitation _self;
  final $Res Function(_AiStoredCitation) _then;

/// Create a copy of AiStoredCitation
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? index = null,Object? documentId = null,Object? chunkId = null,Object? title = null,Object? page = freezed,}) {
  return _then(_AiStoredCitation(
index: null == index ? _self.index : index // ignore: cast_nullable_to_non_nullable
as int,documentId: null == documentId ? _self.documentId : documentId // ignore: cast_nullable_to_non_nullable
as String,chunkId: null == chunkId ? _self.chunkId : chunkId // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,page: freezed == page ? _self.page : page // ignore: cast_nullable_to_non_nullable
as int?,
  ));
}


}


/// @nodoc
mixin _$AiMessage {

 String get id;@JsonKey(unknownEnumValue: AiMessageRole.unknown) AiMessageRole get role; String get content;@JsonKey(unknownEnumValue: AiMessageStatus.unknown) AiMessageStatus get status;@JsonKey(unknownEnumValue: AiWireMode.unknown) AiWireMode get mode; List<AiStoredCitation> get citations; String? get promptVersion; String? get model; int? get ttftMs; DateTime? get createdAt;
/// Create a copy of AiMessage
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AiMessageCopyWith<AiMessage> get copyWith => _$AiMessageCopyWithImpl<AiMessage>(this as AiMessage, _$identity);

  /// Serializes this AiMessage to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AiMessage;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AiMessage&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.role, _this.role) || other.role == _this.role)&&(identical(other.content, _this.content) || other.content == _this.content)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.mode, _this.mode) || other.mode == _this.mode)&&const DeepCollectionEquality().equals(other.citations, _this.citations)&&(identical(other.promptVersion, _this.promptVersion) || other.promptVersion == _this.promptVersion)&&(identical(other.model, _this.model) || other.model == _this.model)&&(identical(other.ttftMs, _this.ttftMs) || other.ttftMs == _this.ttftMs)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AiMessage;
  return Object.hash(runtimeType,_this.id,_this.role,_this.content,_this.status,_this.mode,const DeepCollectionEquality().hash(_this.citations),_this.promptVersion,_this.model,_this.ttftMs,_this.createdAt);
}

@override
String toString() {
  final _this = this as AiMessage;
  return 'AiMessage(id: ${_this.id}, role: ${_this.role}, content: ${_this.content}, status: ${_this.status}, mode: ${_this.mode}, citations: ${_this.citations}, promptVersion: ${_this.promptVersion}, model: ${_this.model}, ttftMs: ${_this.ttftMs}, createdAt: ${_this.createdAt})';
}


}

/// @nodoc
abstract mixin class $AiMessageCopyWith<$Res>  {
  factory $AiMessageCopyWith(AiMessage value, $Res Function(AiMessage) _then) = _$AiMessageCopyWithImpl;
@useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: AiMessageRole.unknown) AiMessageRole role, String content,@JsonKey(unknownEnumValue: AiMessageStatus.unknown) AiMessageStatus status,@JsonKey(unknownEnumValue: AiWireMode.unknown) AiWireMode mode, List<AiStoredCitation> citations, String? promptVersion, String? model, int? ttftMs, DateTime? createdAt
});




}
/// @nodoc
class _$AiMessageCopyWithImpl<$Res>
    implements $AiMessageCopyWith<$Res> {
  _$AiMessageCopyWithImpl(this._self, this._then);

  final AiMessage _self;
  final $Res Function(AiMessage) _then;

/// Create a copy of AiMessage
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? role = null,Object? content = null,Object? status = null,Object? mode = null,Object? citations = null,Object? promptVersion = freezed,Object? model = freezed,Object? ttftMs = freezed,Object? createdAt = freezed,}) {
  return _then(AiMessage(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,role: null == role ? _self.role : role // ignore: cast_nullable_to_non_nullable
as AiMessageRole,content: null == content ? _self.content : content // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as AiMessageStatus,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as AiWireMode,citations: null == citations ? _self.citations : citations // ignore: cast_nullable_to_non_nullable
as List<AiStoredCitation>,promptVersion: freezed == promptVersion ? _self.promptVersion : promptVersion // ignore: cast_nullable_to_non_nullable
as String?,model: freezed == model ? _self.model : model // ignore: cast_nullable_to_non_nullable
as String?,ttftMs: freezed == ttftMs ? _self.ttftMs : ttftMs // ignore: cast_nullable_to_non_nullable
as int?,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [AiMessage].
extension AiMessagePatterns on AiMessage {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AiMessage value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AiMessage() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AiMessage value)  $default,){
final _that = this;
switch (_that) {
case _AiMessage():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AiMessage value)?  $default,){
final _that = this;
switch (_that) {
case _AiMessage() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: AiMessageRole.unknown)  AiMessageRole role,  String content, @JsonKey(unknownEnumValue: AiMessageStatus.unknown)  AiMessageStatus status, @JsonKey(unknownEnumValue: AiWireMode.unknown)  AiWireMode mode,  List<AiStoredCitation> citations,  String? promptVersion,  String? model,  int? ttftMs,  DateTime? createdAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AiMessage() when $default != null:
return $default(_that.id,_that.role,_that.content,_that.status,_that.mode,_that.citations,_that.promptVersion,_that.model,_that.ttftMs,_that.createdAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id, @JsonKey(unknownEnumValue: AiMessageRole.unknown)  AiMessageRole role,  String content, @JsonKey(unknownEnumValue: AiMessageStatus.unknown)  AiMessageStatus status, @JsonKey(unknownEnumValue: AiWireMode.unknown)  AiWireMode mode,  List<AiStoredCitation> citations,  String? promptVersion,  String? model,  int? ttftMs,  DateTime? createdAt)  $default,) {final _that = this;
switch (_that) {
case _AiMessage():
return $default(_that.id,_that.role,_that.content,_that.status,_that.mode,_that.citations,_that.promptVersion,_that.model,_that.ttftMs,_that.createdAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id, @JsonKey(unknownEnumValue: AiMessageRole.unknown)  AiMessageRole role,  String content, @JsonKey(unknownEnumValue: AiMessageStatus.unknown)  AiMessageStatus status, @JsonKey(unknownEnumValue: AiWireMode.unknown)  AiWireMode mode,  List<AiStoredCitation> citations,  String? promptVersion,  String? model,  int? ttftMs,  DateTime? createdAt)?  $default,) {final _that = this;
switch (_that) {
case _AiMessage() when $default != null:
return $default(_that.id,_that.role,_that.content,_that.status,_that.mode,_that.citations,_that.promptVersion,_that.model,_that.ttftMs,_that.createdAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AiMessage implements AiMessage {
  const _AiMessage({required this.id, @JsonKey(unknownEnumValue: AiMessageRole.unknown) required this.role, required this.content, @JsonKey(unknownEnumValue: AiMessageStatus.unknown) required this.status, @JsonKey(unknownEnumValue: AiWireMode.unknown) this.mode = AiWireMode.hint,  List<AiStoredCitation> citations = const <AiStoredCitation>[], this.promptVersion, this.model, this.ttftMs, this.createdAt}): _citations = citations;
  factory _AiMessage.fromJson(Map<String, dynamic> json) => _$AiMessageFromJson(json);

@override final  String id;
@override@JsonKey(unknownEnumValue: AiMessageRole.unknown) final  AiMessageRole role;
@override final  String content;
@override@JsonKey(unknownEnumValue: AiMessageStatus.unknown) final  AiMessageStatus status;
@override@JsonKey(unknownEnumValue: AiWireMode.unknown) final  AiWireMode mode;
 final  List<AiStoredCitation> _citations;
@override@JsonKey() List<AiStoredCitation> get citations {
  if (_citations is EqualUnmodifiableListView) return _citations;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_citations);
}

@override final  String? promptVersion;
@override final  String? model;
@override final  int? ttftMs;
@override final  DateTime? createdAt;

/// Create a copy of AiMessage
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AiMessageCopyWith<_AiMessage> get copyWith => __$AiMessageCopyWithImpl<_AiMessage>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AiMessageToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AiMessage&&(identical(other.id, id) || other.id == id)&&(identical(other.role, role) || other.role == role)&&(identical(other.content, content) || other.content == content)&&(identical(other.status, status) || other.status == status)&&(identical(other.mode, mode) || other.mode == mode)&&const DeepCollectionEquality().equals(other.citations, _citations)&&(identical(other.promptVersion, promptVersion) || other.promptVersion == promptVersion)&&(identical(other.model, model) || other.model == model)&&(identical(other.ttftMs, ttftMs) || other.ttftMs == ttftMs)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,role,content,status,mode,const DeepCollectionEquality().hash(_citations),promptVersion,model,ttftMs,createdAt);
}

@override
String toString() {
    return 'AiMessage(id: $id, role: $role, content: $content, status: $status, mode: $mode, citations: $citations, promptVersion: $promptVersion, model: $model, ttftMs: $ttftMs, createdAt: $createdAt)';
}


}

/// @nodoc
abstract mixin class _$AiMessageCopyWith<$Res> implements $AiMessageCopyWith<$Res> {
  factory _$AiMessageCopyWith(_AiMessage value, $Res Function(_AiMessage) _then) = __$AiMessageCopyWithImpl;
@override @useResult
$Res call({
 String id,@JsonKey(unknownEnumValue: AiMessageRole.unknown) AiMessageRole role, String content,@JsonKey(unknownEnumValue: AiMessageStatus.unknown) AiMessageStatus status,@JsonKey(unknownEnumValue: AiWireMode.unknown) AiWireMode mode, List<AiStoredCitation> citations, String? promptVersion, String? model, int? ttftMs, DateTime? createdAt
});




}
/// @nodoc
class __$AiMessageCopyWithImpl<$Res>
    implements _$AiMessageCopyWith<$Res> {
  __$AiMessageCopyWithImpl(this._self, this._then);

  final _AiMessage _self;
  final $Res Function(_AiMessage) _then;

/// Create a copy of AiMessage
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? role = null,Object? content = null,Object? status = null,Object? mode = null,Object? citations = null,Object? promptVersion = freezed,Object? model = freezed,Object? ttftMs = freezed,Object? createdAt = freezed,}) {
  return _then(_AiMessage(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,role: null == role ? _self.role : role // ignore: cast_nullable_to_non_nullable
as AiMessageRole,content: null == content ? _self.content : content // ignore: cast_nullable_to_non_nullable
as String,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as AiMessageStatus,mode: null == mode ? _self.mode : mode // ignore: cast_nullable_to_non_nullable
as AiWireMode,citations: null == citations ? _self._citations : citations // ignore: cast_nullable_to_non_nullable
as List<AiStoredCitation>,promptVersion: freezed == promptVersion ? _self.promptVersion : promptVersion // ignore: cast_nullable_to_non_nullable
as String?,model: freezed == model ? _self.model : model // ignore: cast_nullable_to_non_nullable
as String?,ttftMs: freezed == ttftMs ? _self.ttftMs : ttftMs // ignore: cast_nullable_to_non_nullable
as int?,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$AiMessagePage {

 List<AiMessage> get items; String? get nextBefore;
/// Create a copy of AiMessagePage
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$AiMessagePageCopyWith<AiMessagePage> get copyWith => _$AiMessagePageCopyWithImpl<AiMessagePage>(this as AiMessagePage, _$identity);

  /// Serializes this AiMessagePage to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as AiMessagePage;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is AiMessagePage&&const DeepCollectionEquality().equals(other.items, _this.items)&&(identical(other.nextBefore, _this.nextBefore) || other.nextBefore == _this.nextBefore));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as AiMessagePage;
  return Object.hash(runtimeType,const DeepCollectionEquality().hash(_this.items),_this.nextBefore);
}

@override
String toString() {
  final _this = this as AiMessagePage;
  return 'AiMessagePage(items: ${_this.items}, nextBefore: ${_this.nextBefore})';
}


}

/// @nodoc
abstract mixin class $AiMessagePageCopyWith<$Res>  {
  factory $AiMessagePageCopyWith(AiMessagePage value, $Res Function(AiMessagePage) _then) = _$AiMessagePageCopyWithImpl;
@useResult
$Res call({
 List<AiMessage> items, String? nextBefore
});




}
/// @nodoc
class _$AiMessagePageCopyWithImpl<$Res>
    implements $AiMessagePageCopyWith<$Res> {
  _$AiMessagePageCopyWithImpl(this._self, this._then);

  final AiMessagePage _self;
  final $Res Function(AiMessagePage) _then;

/// Create a copy of AiMessagePage
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? items = null,Object? nextBefore = freezed,}) {
  return _then(AiMessagePage(
items: null == items ? _self.items : items // ignore: cast_nullable_to_non_nullable
as List<AiMessage>,nextBefore: freezed == nextBefore ? _self.nextBefore : nextBefore // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [AiMessagePage].
extension AiMessagePagePatterns on AiMessagePage {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _AiMessagePage value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _AiMessagePage() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _AiMessagePage value)  $default,){
final _that = this;
switch (_that) {
case _AiMessagePage():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _AiMessagePage value)?  $default,){
final _that = this;
switch (_that) {
case _AiMessagePage() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( List<AiMessage> items,  String? nextBefore)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _AiMessagePage() when $default != null:
return $default(_that.items,_that.nextBefore);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( List<AiMessage> items,  String? nextBefore)  $default,) {final _that = this;
switch (_that) {
case _AiMessagePage():
return $default(_that.items,_that.nextBefore);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( List<AiMessage> items,  String? nextBefore)?  $default,) {final _that = this;
switch (_that) {
case _AiMessagePage() when $default != null:
return $default(_that.items,_that.nextBefore);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _AiMessagePage implements AiMessagePage {
  const _AiMessagePage({required  List<AiMessage> items, this.nextBefore}): _items = items;
  factory _AiMessagePage.fromJson(Map<String, dynamic> json) => _$AiMessagePageFromJson(json);

 final  List<AiMessage> _items;
@override List<AiMessage> get items {
  if (_items is EqualUnmodifiableListView) return _items;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_items);
}

@override final  String? nextBefore;

/// Create a copy of AiMessagePage
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$AiMessagePageCopyWith<_AiMessagePage> get copyWith => __$AiMessagePageCopyWithImpl<_AiMessagePage>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$AiMessagePageToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _AiMessagePage&&const DeepCollectionEquality().equals(other.items, _items)&&(identical(other.nextBefore, nextBefore) || other.nextBefore == nextBefore));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,const DeepCollectionEquality().hash(_items),nextBefore);
}

@override
String toString() {
    return 'AiMessagePage(items: $items, nextBefore: $nextBefore)';
}


}

/// @nodoc
abstract mixin class _$AiMessagePageCopyWith<$Res> implements $AiMessagePageCopyWith<$Res> {
  factory _$AiMessagePageCopyWith(_AiMessagePage value, $Res Function(_AiMessagePage) _then) = __$AiMessagePageCopyWithImpl;
@override @useResult
$Res call({
 List<AiMessage> items, String? nextBefore
});




}
/// @nodoc
class __$AiMessagePageCopyWithImpl<$Res>
    implements _$AiMessagePageCopyWith<$Res> {
  __$AiMessagePageCopyWithImpl(this._self, this._then);

  final _AiMessagePage _self;
  final $Res Function(_AiMessagePage) _then;

/// Create a copy of AiMessagePage
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? items = null,Object? nextBefore = freezed,}) {
  return _then(_AiMessagePage(
items: null == items ? _self._items : items // ignore: cast_nullable_to_non_nullable
as List<AiMessage>,nextBefore: freezed == nextBefore ? _self.nextBefore : nextBefore // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
