// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'ai_document.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$LearningDocument {

 String get id; String get title;@JsonKey(unknownEnumValue: DocumentKind.unknown) DocumentKind get kind;@JsonKey(unknownEnumValue: DocumentStatus.unknown) DocumentStatus get status; String? get errorCode; String? get fileName; int get sizeBytes; int get pageCount; int get chunkCount; String? get bookingId; bool get isMine; bool get canDelete; DateTime? get createdAt; DateTime? get processedAt;
/// Create a copy of LearningDocument
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$LearningDocumentCopyWith<LearningDocument> get copyWith => _$LearningDocumentCopyWithImpl<LearningDocument>(this as LearningDocument, _$identity);

  /// Serializes this LearningDocument to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as LearningDocument;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is LearningDocument&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.kind, _this.kind) || other.kind == _this.kind)&&(identical(other.status, _this.status) || other.status == _this.status)&&(identical(other.errorCode, _this.errorCode) || other.errorCode == _this.errorCode)&&(identical(other.fileName, _this.fileName) || other.fileName == _this.fileName)&&(identical(other.sizeBytes, _this.sizeBytes) || other.sizeBytes == _this.sizeBytes)&&(identical(other.pageCount, _this.pageCount) || other.pageCount == _this.pageCount)&&(identical(other.chunkCount, _this.chunkCount) || other.chunkCount == _this.chunkCount)&&(identical(other.bookingId, _this.bookingId) || other.bookingId == _this.bookingId)&&(identical(other.isMine, _this.isMine) || other.isMine == _this.isMine)&&(identical(other.canDelete, _this.canDelete) || other.canDelete == _this.canDelete)&&(identical(other.createdAt, _this.createdAt) || other.createdAt == _this.createdAt)&&(identical(other.processedAt, _this.processedAt) || other.processedAt == _this.processedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as LearningDocument;
  return Object.hash(runtimeType,_this.id,_this.title,_this.kind,_this.status,_this.errorCode,_this.fileName,_this.sizeBytes,_this.pageCount,_this.chunkCount,_this.bookingId,_this.isMine,_this.canDelete,_this.createdAt,_this.processedAt);
}

@override
String toString() {
  final _this = this as LearningDocument;
  return 'LearningDocument(id: ${_this.id}, title: ${_this.title}, kind: ${_this.kind}, status: ${_this.status}, errorCode: ${_this.errorCode}, fileName: ${_this.fileName}, sizeBytes: ${_this.sizeBytes}, pageCount: ${_this.pageCount}, chunkCount: ${_this.chunkCount}, bookingId: ${_this.bookingId}, isMine: ${_this.isMine}, canDelete: ${_this.canDelete}, createdAt: ${_this.createdAt}, processedAt: ${_this.processedAt})';
}


}

/// @nodoc
abstract mixin class $LearningDocumentCopyWith<$Res>  {
  factory $LearningDocumentCopyWith(LearningDocument value, $Res Function(LearningDocument) _then) = _$LearningDocumentCopyWithImpl;
@useResult
$Res call({
 String id, String title,@JsonKey(unknownEnumValue: DocumentKind.unknown) DocumentKind kind,@JsonKey(unknownEnumValue: DocumentStatus.unknown) DocumentStatus status, String? errorCode, String? fileName, int sizeBytes, int pageCount, int chunkCount, String? bookingId, bool isMine, bool canDelete, DateTime? createdAt, DateTime? processedAt
});




}
/// @nodoc
class _$LearningDocumentCopyWithImpl<$Res>
    implements $LearningDocumentCopyWith<$Res> {
  _$LearningDocumentCopyWithImpl(this._self, this._then);

  final LearningDocument _self;
  final $Res Function(LearningDocument) _then;

/// Create a copy of LearningDocument
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? title = null,Object? kind = null,Object? status = null,Object? errorCode = freezed,Object? fileName = freezed,Object? sizeBytes = null,Object? pageCount = null,Object? chunkCount = null,Object? bookingId = freezed,Object? isMine = null,Object? canDelete = null,Object? createdAt = freezed,Object? processedAt = freezed,}) {
  return _then(LearningDocument(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as DocumentKind,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as DocumentStatus,errorCode: freezed == errorCode ? _self.errorCode : errorCode // ignore: cast_nullable_to_non_nullable
as String?,fileName: freezed == fileName ? _self.fileName : fileName // ignore: cast_nullable_to_non_nullable
as String?,sizeBytes: null == sizeBytes ? _self.sizeBytes : sizeBytes // ignore: cast_nullable_to_non_nullable
as int,pageCount: null == pageCount ? _self.pageCount : pageCount // ignore: cast_nullable_to_non_nullable
as int,chunkCount: null == chunkCount ? _self.chunkCount : chunkCount // ignore: cast_nullable_to_non_nullable
as int,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,isMine: null == isMine ? _self.isMine : isMine // ignore: cast_nullable_to_non_nullable
as bool,canDelete: null == canDelete ? _self.canDelete : canDelete // ignore: cast_nullable_to_non_nullable
as bool,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,processedAt: freezed == processedAt ? _self.processedAt : processedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}

}


/// Adds pattern-matching-related methods to [LearningDocument].
extension LearningDocumentPatterns on LearningDocument {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _LearningDocument value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _LearningDocument() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _LearningDocument value)  $default,){
final _that = this;
switch (_that) {
case _LearningDocument():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _LearningDocument value)?  $default,){
final _that = this;
switch (_that) {
case _LearningDocument() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String title, @JsonKey(unknownEnumValue: DocumentKind.unknown)  DocumentKind kind, @JsonKey(unknownEnumValue: DocumentStatus.unknown)  DocumentStatus status,  String? errorCode,  String? fileName,  int sizeBytes,  int pageCount,  int chunkCount,  String? bookingId,  bool isMine,  bool canDelete,  DateTime? createdAt,  DateTime? processedAt)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _LearningDocument() when $default != null:
return $default(_that.id,_that.title,_that.kind,_that.status,_that.errorCode,_that.fileName,_that.sizeBytes,_that.pageCount,_that.chunkCount,_that.bookingId,_that.isMine,_that.canDelete,_that.createdAt,_that.processedAt);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String title, @JsonKey(unknownEnumValue: DocumentKind.unknown)  DocumentKind kind, @JsonKey(unknownEnumValue: DocumentStatus.unknown)  DocumentStatus status,  String? errorCode,  String? fileName,  int sizeBytes,  int pageCount,  int chunkCount,  String? bookingId,  bool isMine,  bool canDelete,  DateTime? createdAt,  DateTime? processedAt)  $default,) {final _that = this;
switch (_that) {
case _LearningDocument():
return $default(_that.id,_that.title,_that.kind,_that.status,_that.errorCode,_that.fileName,_that.sizeBytes,_that.pageCount,_that.chunkCount,_that.bookingId,_that.isMine,_that.canDelete,_that.createdAt,_that.processedAt);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String title, @JsonKey(unknownEnumValue: DocumentKind.unknown)  DocumentKind kind, @JsonKey(unknownEnumValue: DocumentStatus.unknown)  DocumentStatus status,  String? errorCode,  String? fileName,  int sizeBytes,  int pageCount,  int chunkCount,  String? bookingId,  bool isMine,  bool canDelete,  DateTime? createdAt,  DateTime? processedAt)?  $default,) {final _that = this;
switch (_that) {
case _LearningDocument() when $default != null:
return $default(_that.id,_that.title,_that.kind,_that.status,_that.errorCode,_that.fileName,_that.sizeBytes,_that.pageCount,_that.chunkCount,_that.bookingId,_that.isMine,_that.canDelete,_that.createdAt,_that.processedAt);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _LearningDocument implements LearningDocument {
  const _LearningDocument({required this.id, required this.title, @JsonKey(unknownEnumValue: DocumentKind.unknown) required this.kind, @JsonKey(unknownEnumValue: DocumentStatus.unknown) required this.status, this.errorCode, this.fileName, this.sizeBytes = 0, this.pageCount = 0, this.chunkCount = 0, this.bookingId, this.isMine = false, this.canDelete = false, this.createdAt, this.processedAt});
  factory _LearningDocument.fromJson(Map<String, dynamic> json) => _$LearningDocumentFromJson(json);

@override final  String id;
@override final  String title;
@override@JsonKey(unknownEnumValue: DocumentKind.unknown) final  DocumentKind kind;
@override@JsonKey(unknownEnumValue: DocumentStatus.unknown) final  DocumentStatus status;
@override final  String? errorCode;
@override final  String? fileName;
@override@JsonKey() final  int sizeBytes;
@override@JsonKey() final  int pageCount;
@override@JsonKey() final  int chunkCount;
@override final  String? bookingId;
@override@JsonKey() final  bool isMine;
@override@JsonKey() final  bool canDelete;
@override final  DateTime? createdAt;
@override final  DateTime? processedAt;

/// Create a copy of LearningDocument
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$LearningDocumentCopyWith<_LearningDocument> get copyWith => __$LearningDocumentCopyWithImpl<_LearningDocument>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$LearningDocumentToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _LearningDocument&&(identical(other.id, id) || other.id == id)&&(identical(other.title, title) || other.title == title)&&(identical(other.kind, kind) || other.kind == kind)&&(identical(other.status, status) || other.status == status)&&(identical(other.errorCode, errorCode) || other.errorCode == errorCode)&&(identical(other.fileName, fileName) || other.fileName == fileName)&&(identical(other.sizeBytes, sizeBytes) || other.sizeBytes == sizeBytes)&&(identical(other.pageCount, pageCount) || other.pageCount == pageCount)&&(identical(other.chunkCount, chunkCount) || other.chunkCount == chunkCount)&&(identical(other.bookingId, bookingId) || other.bookingId == bookingId)&&(identical(other.isMine, isMine) || other.isMine == isMine)&&(identical(other.canDelete, canDelete) || other.canDelete == canDelete)&&(identical(other.createdAt, createdAt) || other.createdAt == createdAt)&&(identical(other.processedAt, processedAt) || other.processedAt == processedAt));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,title,kind,status,errorCode,fileName,sizeBytes,pageCount,chunkCount,bookingId,isMine,canDelete,createdAt,processedAt);
}

@override
String toString() {
    return 'LearningDocument(id: $id, title: $title, kind: $kind, status: $status, errorCode: $errorCode, fileName: $fileName, sizeBytes: $sizeBytes, pageCount: $pageCount, chunkCount: $chunkCount, bookingId: $bookingId, isMine: $isMine, canDelete: $canDelete, createdAt: $createdAt, processedAt: $processedAt)';
}


}

/// @nodoc
abstract mixin class _$LearningDocumentCopyWith<$Res> implements $LearningDocumentCopyWith<$Res> {
  factory _$LearningDocumentCopyWith(_LearningDocument value, $Res Function(_LearningDocument) _then) = __$LearningDocumentCopyWithImpl;
@override @useResult
$Res call({
 String id, String title,@JsonKey(unknownEnumValue: DocumentKind.unknown) DocumentKind kind,@JsonKey(unknownEnumValue: DocumentStatus.unknown) DocumentStatus status, String? errorCode, String? fileName, int sizeBytes, int pageCount, int chunkCount, String? bookingId, bool isMine, bool canDelete, DateTime? createdAt, DateTime? processedAt
});




}
/// @nodoc
class __$LearningDocumentCopyWithImpl<$Res>
    implements _$LearningDocumentCopyWith<$Res> {
  __$LearningDocumentCopyWithImpl(this._self, this._then);

  final _LearningDocument _self;
  final $Res Function(_LearningDocument) _then;

/// Create a copy of LearningDocument
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? title = null,Object? kind = null,Object? status = null,Object? errorCode = freezed,Object? fileName = freezed,Object? sizeBytes = null,Object? pageCount = null,Object? chunkCount = null,Object? bookingId = freezed,Object? isMine = null,Object? canDelete = null,Object? createdAt = freezed,Object? processedAt = freezed,}) {
  return _then(_LearningDocument(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,kind: null == kind ? _self.kind : kind // ignore: cast_nullable_to_non_nullable
as DocumentKind,status: null == status ? _self.status : status // ignore: cast_nullable_to_non_nullable
as DocumentStatus,errorCode: freezed == errorCode ? _self.errorCode : errorCode // ignore: cast_nullable_to_non_nullable
as String?,fileName: freezed == fileName ? _self.fileName : fileName // ignore: cast_nullable_to_non_nullable
as String?,sizeBytes: null == sizeBytes ? _self.sizeBytes : sizeBytes // ignore: cast_nullable_to_non_nullable
as int,pageCount: null == pageCount ? _self.pageCount : pageCount // ignore: cast_nullable_to_non_nullable
as int,chunkCount: null == chunkCount ? _self.chunkCount : chunkCount // ignore: cast_nullable_to_non_nullable
as int,bookingId: freezed == bookingId ? _self.bookingId : bookingId // ignore: cast_nullable_to_non_nullable
as String?,isMine: null == isMine ? _self.isMine : isMine // ignore: cast_nullable_to_non_nullable
as bool,canDelete: null == canDelete ? _self.canDelete : canDelete // ignore: cast_nullable_to_non_nullable
as bool,createdAt: freezed == createdAt ? _self.createdAt : createdAt // ignore: cast_nullable_to_non_nullable
as DateTime?,processedAt: freezed == processedAt ? _self.processedAt : processedAt // ignore: cast_nullable_to_non_nullable
as DateTime?,
  ));
}


}


/// @nodoc
mixin _$DocumentChunk {

 String get id; String get documentId; String get documentTitle; String get content; int get ordinal; int? get page; String? get section;
/// Create a copy of DocumentChunk
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$DocumentChunkCopyWith<DocumentChunk> get copyWith => _$DocumentChunkCopyWithImpl<DocumentChunk>(this as DocumentChunk, _$identity);

  /// Serializes this DocumentChunk to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as DocumentChunk;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is DocumentChunk&&(identical(other.id, _this.id) || other.id == _this.id)&&(identical(other.documentId, _this.documentId) || other.documentId == _this.documentId)&&(identical(other.documentTitle, _this.documentTitle) || other.documentTitle == _this.documentTitle)&&(identical(other.content, _this.content) || other.content == _this.content)&&(identical(other.ordinal, _this.ordinal) || other.ordinal == _this.ordinal)&&(identical(other.page, _this.page) || other.page == _this.page)&&(identical(other.section, _this.section) || other.section == _this.section));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as DocumentChunk;
  return Object.hash(runtimeType,_this.id,_this.documentId,_this.documentTitle,_this.content,_this.ordinal,_this.page,_this.section);
}

@override
String toString() {
  final _this = this as DocumentChunk;
  return 'DocumentChunk(id: ${_this.id}, documentId: ${_this.documentId}, documentTitle: ${_this.documentTitle}, content: ${_this.content}, ordinal: ${_this.ordinal}, page: ${_this.page}, section: ${_this.section})';
}


}

/// @nodoc
abstract mixin class $DocumentChunkCopyWith<$Res>  {
  factory $DocumentChunkCopyWith(DocumentChunk value, $Res Function(DocumentChunk) _then) = _$DocumentChunkCopyWithImpl;
@useResult
$Res call({
 String id, String documentId, String documentTitle, String content, int ordinal, int? page, String? section
});




}
/// @nodoc
class _$DocumentChunkCopyWithImpl<$Res>
    implements $DocumentChunkCopyWith<$Res> {
  _$DocumentChunkCopyWithImpl(this._self, this._then);

  final DocumentChunk _self;
  final $Res Function(DocumentChunk) _then;

/// Create a copy of DocumentChunk
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? id = null,Object? documentId = null,Object? documentTitle = null,Object? content = null,Object? ordinal = null,Object? page = freezed,Object? section = freezed,}) {
  return _then(DocumentChunk(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,documentId: null == documentId ? _self.documentId : documentId // ignore: cast_nullable_to_non_nullable
as String,documentTitle: null == documentTitle ? _self.documentTitle : documentTitle // ignore: cast_nullable_to_non_nullable
as String,content: null == content ? _self.content : content // ignore: cast_nullable_to_non_nullable
as String,ordinal: null == ordinal ? _self.ordinal : ordinal // ignore: cast_nullable_to_non_nullable
as int,page: freezed == page ? _self.page : page // ignore: cast_nullable_to_non_nullable
as int?,section: freezed == section ? _self.section : section // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}

}


/// Adds pattern-matching-related methods to [DocumentChunk].
extension DocumentChunkPatterns on DocumentChunk {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _DocumentChunk value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _DocumentChunk() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _DocumentChunk value)  $default,){
final _that = this;
switch (_that) {
case _DocumentChunk():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _DocumentChunk value)?  $default,){
final _that = this;
switch (_that) {
case _DocumentChunk() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String id,  String documentId,  String documentTitle,  String content,  int ordinal,  int? page,  String? section)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _DocumentChunk() when $default != null:
return $default(_that.id,_that.documentId,_that.documentTitle,_that.content,_that.ordinal,_that.page,_that.section);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String id,  String documentId,  String documentTitle,  String content,  int ordinal,  int? page,  String? section)  $default,) {final _that = this;
switch (_that) {
case _DocumentChunk():
return $default(_that.id,_that.documentId,_that.documentTitle,_that.content,_that.ordinal,_that.page,_that.section);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String id,  String documentId,  String documentTitle,  String content,  int ordinal,  int? page,  String? section)?  $default,) {final _that = this;
switch (_that) {
case _DocumentChunk() when $default != null:
return $default(_that.id,_that.documentId,_that.documentTitle,_that.content,_that.ordinal,_that.page,_that.section);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _DocumentChunk implements DocumentChunk {
  const _DocumentChunk({required this.id, required this.documentId, required this.documentTitle, required this.content, this.ordinal = 0, this.page, this.section});
  factory _DocumentChunk.fromJson(Map<String, dynamic> json) => _$DocumentChunkFromJson(json);

@override final  String id;
@override final  String documentId;
@override final  String documentTitle;
@override final  String content;
@override@JsonKey() final  int ordinal;
@override final  int? page;
@override final  String? section;

/// Create a copy of DocumentChunk
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$DocumentChunkCopyWith<_DocumentChunk> get copyWith => __$DocumentChunkCopyWithImpl<_DocumentChunk>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$DocumentChunkToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _DocumentChunk&&(identical(other.id, id) || other.id == id)&&(identical(other.documentId, documentId) || other.documentId == documentId)&&(identical(other.documentTitle, documentTitle) || other.documentTitle == documentTitle)&&(identical(other.content, content) || other.content == content)&&(identical(other.ordinal, ordinal) || other.ordinal == ordinal)&&(identical(other.page, page) || other.page == page)&&(identical(other.section, section) || other.section == section));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,id,documentId,documentTitle,content,ordinal,page,section);
}

@override
String toString() {
    return 'DocumentChunk(id: $id, documentId: $documentId, documentTitle: $documentTitle, content: $content, ordinal: $ordinal, page: $page, section: $section)';
}


}

/// @nodoc
abstract mixin class _$DocumentChunkCopyWith<$Res> implements $DocumentChunkCopyWith<$Res> {
  factory _$DocumentChunkCopyWith(_DocumentChunk value, $Res Function(_DocumentChunk) _then) = __$DocumentChunkCopyWithImpl;
@override @useResult
$Res call({
 String id, String documentId, String documentTitle, String content, int ordinal, int? page, String? section
});




}
/// @nodoc
class __$DocumentChunkCopyWithImpl<$Res>
    implements _$DocumentChunkCopyWith<$Res> {
  __$DocumentChunkCopyWithImpl(this._self, this._then);

  final _DocumentChunk _self;
  final $Res Function(_DocumentChunk) _then;

/// Create a copy of DocumentChunk
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? id = null,Object? documentId = null,Object? documentTitle = null,Object? content = null,Object? ordinal = null,Object? page = freezed,Object? section = freezed,}) {
  return _then(_DocumentChunk(
id: null == id ? _self.id : id // ignore: cast_nullable_to_non_nullable
as String,documentId: null == documentId ? _self.documentId : documentId // ignore: cast_nullable_to_non_nullable
as String,documentTitle: null == documentTitle ? _self.documentTitle : documentTitle // ignore: cast_nullable_to_non_nullable
as String,content: null == content ? _self.content : content // ignore: cast_nullable_to_non_nullable
as String,ordinal: null == ordinal ? _self.ordinal : ordinal // ignore: cast_nullable_to_non_nullable
as int,page: freezed == page ? _self.page : page // ignore: cast_nullable_to_non_nullable
as int?,section: freezed == section ? _self.section : section // ignore: cast_nullable_to_non_nullable
as String?,
  ));
}


}

// dart format on
