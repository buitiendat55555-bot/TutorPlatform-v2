// GENERATED CODE - DO NOT MODIFY BY HAND
// coverage:ignore-file
// ignore_for_file: type=lint, type=warning, deprecated_member_use, deprecated_member_use_from_same_package
// ignore_for_file: unused_element, deprecated_member_use, deprecated_member_use_from_same_package, use_function_type_syntax_for_parameters, unnecessary_const, avoid_init_to_null, invalid_override_different_default_values_named, prefer_expression_function_bodies, annotate_overrides, invalid_annotation_target, unnecessary_question_mark

part of 'blog_post.dart';

// **************************************************************************
// FreezedGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// dart format off
T _$identity<T>(T value) => value;

/// @nodoc
mixin _$BlogPostSummary {

 String get slug; String get title; String get summary; DateTime get publishedAt; String get authorName; String? get coverImageUrl; List<String> get tags;
/// Create a copy of BlogPostSummary
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BlogPostSummaryCopyWith<BlogPostSummary> get copyWith => _$BlogPostSummaryCopyWithImpl<BlogPostSummary>(this as BlogPostSummary, _$identity);

  /// Serializes this BlogPostSummary to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as BlogPostSummary;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is BlogPostSummary&&(identical(other.slug, _this.slug) || other.slug == _this.slug)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.summary, _this.summary) || other.summary == _this.summary)&&(identical(other.publishedAt, _this.publishedAt) || other.publishedAt == _this.publishedAt)&&(identical(other.authorName, _this.authorName) || other.authorName == _this.authorName)&&(identical(other.coverImageUrl, _this.coverImageUrl) || other.coverImageUrl == _this.coverImageUrl)&&const DeepCollectionEquality().equals(other.tags, _this.tags));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as BlogPostSummary;
  return Object.hash(runtimeType,_this.slug,_this.title,_this.summary,_this.publishedAt,_this.authorName,_this.coverImageUrl,const DeepCollectionEquality().hash(_this.tags));
}

@override
String toString() {
  final _this = this as BlogPostSummary;
  return 'BlogPostSummary(slug: ${_this.slug}, title: ${_this.title}, summary: ${_this.summary}, publishedAt: ${_this.publishedAt}, authorName: ${_this.authorName}, coverImageUrl: ${_this.coverImageUrl}, tags: ${_this.tags})';
}


}

/// @nodoc
abstract mixin class $BlogPostSummaryCopyWith<$Res>  {
  factory $BlogPostSummaryCopyWith(BlogPostSummary value, $Res Function(BlogPostSummary) _then) = _$BlogPostSummaryCopyWithImpl;
@useResult
$Res call({
 String slug, String title, String summary, DateTime publishedAt, String authorName, String? coverImageUrl, List<String> tags
});




}
/// @nodoc
class _$BlogPostSummaryCopyWithImpl<$Res>
    implements $BlogPostSummaryCopyWith<$Res> {
  _$BlogPostSummaryCopyWithImpl(this._self, this._then);

  final BlogPostSummary _self;
  final $Res Function(BlogPostSummary) _then;

/// Create a copy of BlogPostSummary
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? slug = null,Object? title = null,Object? summary = null,Object? publishedAt = null,Object? authorName = null,Object? coverImageUrl = freezed,Object? tags = null,}) {
  return _then(BlogPostSummary(
slug: null == slug ? _self.slug : slug // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,summary: null == summary ? _self.summary : summary // ignore: cast_nullable_to_non_nullable
as String,publishedAt: null == publishedAt ? _self.publishedAt : publishedAt // ignore: cast_nullable_to_non_nullable
as DateTime,authorName: null == authorName ? _self.authorName : authorName // ignore: cast_nullable_to_non_nullable
as String,coverImageUrl: freezed == coverImageUrl ? _self.coverImageUrl : coverImageUrl // ignore: cast_nullable_to_non_nullable
as String?,tags: null == tags ? _self.tags : tags // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}

}


/// Adds pattern-matching-related methods to [BlogPostSummary].
extension BlogPostSummaryPatterns on BlogPostSummary {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _BlogPostSummary value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _BlogPostSummary() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _BlogPostSummary value)  $default,){
final _that = this;
switch (_that) {
case _BlogPostSummary():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _BlogPostSummary value)?  $default,){
final _that = this;
switch (_that) {
case _BlogPostSummary() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String slug,  String title,  String summary,  DateTime publishedAt,  String authorName,  String? coverImageUrl,  List<String> tags)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _BlogPostSummary() when $default != null:
return $default(_that.slug,_that.title,_that.summary,_that.publishedAt,_that.authorName,_that.coverImageUrl,_that.tags);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String slug,  String title,  String summary,  DateTime publishedAt,  String authorName,  String? coverImageUrl,  List<String> tags)  $default,) {final _that = this;
switch (_that) {
case _BlogPostSummary():
return $default(_that.slug,_that.title,_that.summary,_that.publishedAt,_that.authorName,_that.coverImageUrl,_that.tags);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String slug,  String title,  String summary,  DateTime publishedAt,  String authorName,  String? coverImageUrl,  List<String> tags)?  $default,) {final _that = this;
switch (_that) {
case _BlogPostSummary() when $default != null:
return $default(_that.slug,_that.title,_that.summary,_that.publishedAt,_that.authorName,_that.coverImageUrl,_that.tags);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _BlogPostSummary implements BlogPostSummary {
  const _BlogPostSummary({required this.slug, required this.title, required this.summary, required this.publishedAt, required this.authorName, this.coverImageUrl,  List<String> tags = const <String>[]}): _tags = tags;
  factory _BlogPostSummary.fromJson(Map<String, dynamic> json) => _$BlogPostSummaryFromJson(json);

@override final  String slug;
@override final  String title;
@override final  String summary;
@override final  DateTime publishedAt;
@override final  String authorName;
@override final  String? coverImageUrl;
 final  List<String> _tags;
@override@JsonKey() List<String> get tags {
  if (_tags is EqualUnmodifiableListView) return _tags;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_tags);
}


/// Create a copy of BlogPostSummary
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BlogPostSummaryCopyWith<_BlogPostSummary> get copyWith => __$BlogPostSummaryCopyWithImpl<_BlogPostSummary>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BlogPostSummaryToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _BlogPostSummary&&(identical(other.slug, slug) || other.slug == slug)&&(identical(other.title, title) || other.title == title)&&(identical(other.summary, summary) || other.summary == summary)&&(identical(other.publishedAt, publishedAt) || other.publishedAt == publishedAt)&&(identical(other.authorName, authorName) || other.authorName == authorName)&&(identical(other.coverImageUrl, coverImageUrl) || other.coverImageUrl == coverImageUrl)&&const DeepCollectionEquality().equals(other.tags, _tags));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,slug,title,summary,publishedAt,authorName,coverImageUrl,const DeepCollectionEquality().hash(_tags));
}

@override
String toString() {
    return 'BlogPostSummary(slug: $slug, title: $title, summary: $summary, publishedAt: $publishedAt, authorName: $authorName, coverImageUrl: $coverImageUrl, tags: $tags)';
}


}

/// @nodoc
abstract mixin class _$BlogPostSummaryCopyWith<$Res> implements $BlogPostSummaryCopyWith<$Res> {
  factory _$BlogPostSummaryCopyWith(_BlogPostSummary value, $Res Function(_BlogPostSummary) _then) = __$BlogPostSummaryCopyWithImpl;
@override @useResult
$Res call({
 String slug, String title, String summary, DateTime publishedAt, String authorName, String? coverImageUrl, List<String> tags
});




}
/// @nodoc
class __$BlogPostSummaryCopyWithImpl<$Res>
    implements _$BlogPostSummaryCopyWith<$Res> {
  __$BlogPostSummaryCopyWithImpl(this._self, this._then);

  final _BlogPostSummary _self;
  final $Res Function(_BlogPostSummary) _then;

/// Create a copy of BlogPostSummary
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? slug = null,Object? title = null,Object? summary = null,Object? publishedAt = null,Object? authorName = null,Object? coverImageUrl = freezed,Object? tags = null,}) {
  return _then(_BlogPostSummary(
slug: null == slug ? _self.slug : slug // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,summary: null == summary ? _self.summary : summary // ignore: cast_nullable_to_non_nullable
as String,publishedAt: null == publishedAt ? _self.publishedAt : publishedAt // ignore: cast_nullable_to_non_nullable
as DateTime,authorName: null == authorName ? _self.authorName : authorName // ignore: cast_nullable_to_non_nullable
as String,coverImageUrl: freezed == coverImageUrl ? _self.coverImageUrl : coverImageUrl // ignore: cast_nullable_to_non_nullable
as String?,tags: null == tags ? _self._tags : tags // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}


}


/// @nodoc
mixin _$BlogPost {

 String get slug; String get title; String get summary; DateTime get publishedAt; String get authorName; String get bodyMarkdown; String? get coverImageUrl; List<String> get tags;
/// Create a copy of BlogPost
/// with the given fields replaced by the non-null parameter values.
@JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
$BlogPostCopyWith<BlogPost> get copyWith => _$BlogPostCopyWithImpl<BlogPost>(this as BlogPost, _$identity);

  /// Serializes this BlogPost to a JSON map.
  Map<String, dynamic> toJson();


@override
bool operator ==(Object other) {
  final _this = this as BlogPost;
  return identical(this, other) || (other.runtimeType == runtimeType&&other is BlogPost&&(identical(other.slug, _this.slug) || other.slug == _this.slug)&&(identical(other.title, _this.title) || other.title == _this.title)&&(identical(other.summary, _this.summary) || other.summary == _this.summary)&&(identical(other.publishedAt, _this.publishedAt) || other.publishedAt == _this.publishedAt)&&(identical(other.authorName, _this.authorName) || other.authorName == _this.authorName)&&(identical(other.bodyMarkdown, _this.bodyMarkdown) || other.bodyMarkdown == _this.bodyMarkdown)&&(identical(other.coverImageUrl, _this.coverImageUrl) || other.coverImageUrl == _this.coverImageUrl)&&const DeepCollectionEquality().equals(other.tags, _this.tags));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
  final _this = this as BlogPost;
  return Object.hash(runtimeType,_this.slug,_this.title,_this.summary,_this.publishedAt,_this.authorName,_this.bodyMarkdown,_this.coverImageUrl,const DeepCollectionEquality().hash(_this.tags));
}

@override
String toString() {
  final _this = this as BlogPost;
  return 'BlogPost(slug: ${_this.slug}, title: ${_this.title}, summary: ${_this.summary}, publishedAt: ${_this.publishedAt}, authorName: ${_this.authorName}, bodyMarkdown: ${_this.bodyMarkdown}, coverImageUrl: ${_this.coverImageUrl}, tags: ${_this.tags})';
}


}

/// @nodoc
abstract mixin class $BlogPostCopyWith<$Res>  {
  factory $BlogPostCopyWith(BlogPost value, $Res Function(BlogPost) _then) = _$BlogPostCopyWithImpl;
@useResult
$Res call({
 String slug, String title, String summary, DateTime publishedAt, String authorName, String bodyMarkdown, String? coverImageUrl, List<String> tags
});




}
/// @nodoc
class _$BlogPostCopyWithImpl<$Res>
    implements $BlogPostCopyWith<$Res> {
  _$BlogPostCopyWithImpl(this._self, this._then);

  final BlogPost _self;
  final $Res Function(BlogPost) _then;

/// Create a copy of BlogPost
/// with the given fields replaced by the non-null parameter values.
@pragma('vm:prefer-inline') @override $Res call({Object? slug = null,Object? title = null,Object? summary = null,Object? publishedAt = null,Object? authorName = null,Object? bodyMarkdown = null,Object? coverImageUrl = freezed,Object? tags = null,}) {
  return _then(BlogPost(
slug: null == slug ? _self.slug : slug // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,summary: null == summary ? _self.summary : summary // ignore: cast_nullable_to_non_nullable
as String,publishedAt: null == publishedAt ? _self.publishedAt : publishedAt // ignore: cast_nullable_to_non_nullable
as DateTime,authorName: null == authorName ? _self.authorName : authorName // ignore: cast_nullable_to_non_nullable
as String,bodyMarkdown: null == bodyMarkdown ? _self.bodyMarkdown : bodyMarkdown // ignore: cast_nullable_to_non_nullable
as String,coverImageUrl: freezed == coverImageUrl ? _self.coverImageUrl : coverImageUrl // ignore: cast_nullable_to_non_nullable
as String?,tags: null == tags ? _self.tags : tags // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}

}


/// Adds pattern-matching-related methods to [BlogPost].
extension BlogPostPatterns on BlogPost {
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

@optionalTypeArgs TResult maybeMap<TResult extends Object?>(TResult Function( _BlogPost value)?  $default,{required TResult orElse(),}){
final _that = this;
switch (_that) {
case _BlogPost() when $default != null:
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

@optionalTypeArgs TResult map<TResult extends Object?>(TResult Function( _BlogPost value)  $default,){
final _that = this;
switch (_that) {
case _BlogPost():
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

@optionalTypeArgs TResult? mapOrNull<TResult extends Object?>(TResult? Function( _BlogPost value)?  $default,){
final _that = this;
switch (_that) {
case _BlogPost() when $default != null:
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

@optionalTypeArgs TResult maybeWhen<TResult extends Object?>(TResult Function( String slug,  String title,  String summary,  DateTime publishedAt,  String authorName,  String bodyMarkdown,  String? coverImageUrl,  List<String> tags)?  $default,{required TResult orElse(),}) {final _that = this;
switch (_that) {
case _BlogPost() when $default != null:
return $default(_that.slug,_that.title,_that.summary,_that.publishedAt,_that.authorName,_that.bodyMarkdown,_that.coverImageUrl,_that.tags);case _:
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

@optionalTypeArgs TResult when<TResult extends Object?>(TResult Function( String slug,  String title,  String summary,  DateTime publishedAt,  String authorName,  String bodyMarkdown,  String? coverImageUrl,  List<String> tags)  $default,) {final _that = this;
switch (_that) {
case _BlogPost():
return $default(_that.slug,_that.title,_that.summary,_that.publishedAt,_that.authorName,_that.bodyMarkdown,_that.coverImageUrl,_that.tags);case _:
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

@optionalTypeArgs TResult? whenOrNull<TResult extends Object?>(TResult? Function( String slug,  String title,  String summary,  DateTime publishedAt,  String authorName,  String bodyMarkdown,  String? coverImageUrl,  List<String> tags)?  $default,) {final _that = this;
switch (_that) {
case _BlogPost() when $default != null:
return $default(_that.slug,_that.title,_that.summary,_that.publishedAt,_that.authorName,_that.bodyMarkdown,_that.coverImageUrl,_that.tags);case _:
  return null;

}
}

}

/// @nodoc
@JsonSerializable()

class _BlogPost implements BlogPost {
  const _BlogPost({required this.slug, required this.title, required this.summary, required this.publishedAt, required this.authorName, required this.bodyMarkdown, this.coverImageUrl,  List<String> tags = const <String>[]}): _tags = tags;
  factory _BlogPost.fromJson(Map<String, dynamic> json) => _$BlogPostFromJson(json);

@override final  String slug;
@override final  String title;
@override final  String summary;
@override final  DateTime publishedAt;
@override final  String authorName;
@override final  String bodyMarkdown;
@override final  String? coverImageUrl;
 final  List<String> _tags;
@override@JsonKey() List<String> get tags {
  if (_tags is EqualUnmodifiableListView) return _tags;
  // ignore: implicit_dynamic_type
  return EqualUnmodifiableListView(_tags);
}


/// Create a copy of BlogPost
/// with the given fields replaced by the non-null parameter values.
@override @JsonKey(includeFromJson: false, includeToJson: false)
@pragma('vm:prefer-inline')
_$BlogPostCopyWith<_BlogPost> get copyWith => __$BlogPostCopyWithImpl<_BlogPost>(this, _$identity);

@override
Map<String, dynamic> toJson() {
  return _$BlogPostToJson(this, );
}

@override
bool operator ==(Object other) {
    return identical(this, other) || (other.runtimeType == runtimeType&&other is _BlogPost&&(identical(other.slug, slug) || other.slug == slug)&&(identical(other.title, title) || other.title == title)&&(identical(other.summary, summary) || other.summary == summary)&&(identical(other.publishedAt, publishedAt) || other.publishedAt == publishedAt)&&(identical(other.authorName, authorName) || other.authorName == authorName)&&(identical(other.bodyMarkdown, bodyMarkdown) || other.bodyMarkdown == bodyMarkdown)&&(identical(other.coverImageUrl, coverImageUrl) || other.coverImageUrl == coverImageUrl)&&const DeepCollectionEquality().equals(other.tags, _tags));
}

@JsonKey(includeFromJson: false, includeToJson: false)
@override
int get hashCode {
    return Object.hash(runtimeType,slug,title,summary,publishedAt,authorName,bodyMarkdown,coverImageUrl,const DeepCollectionEquality().hash(_tags));
}

@override
String toString() {
    return 'BlogPost(slug: $slug, title: $title, summary: $summary, publishedAt: $publishedAt, authorName: $authorName, bodyMarkdown: $bodyMarkdown, coverImageUrl: $coverImageUrl, tags: $tags)';
}


}

/// @nodoc
abstract mixin class _$BlogPostCopyWith<$Res> implements $BlogPostCopyWith<$Res> {
  factory _$BlogPostCopyWith(_BlogPost value, $Res Function(_BlogPost) _then) = __$BlogPostCopyWithImpl;
@override @useResult
$Res call({
 String slug, String title, String summary, DateTime publishedAt, String authorName, String bodyMarkdown, String? coverImageUrl, List<String> tags
});




}
/// @nodoc
class __$BlogPostCopyWithImpl<$Res>
    implements _$BlogPostCopyWith<$Res> {
  __$BlogPostCopyWithImpl(this._self, this._then);

  final _BlogPost _self;
  final $Res Function(_BlogPost) _then;

/// Create a copy of BlogPost
/// with the given fields replaced by the non-null parameter values.
@override @pragma('vm:prefer-inline') $Res call({Object? slug = null,Object? title = null,Object? summary = null,Object? publishedAt = null,Object? authorName = null,Object? bodyMarkdown = null,Object? coverImageUrl = freezed,Object? tags = null,}) {
  return _then(_BlogPost(
slug: null == slug ? _self.slug : slug // ignore: cast_nullable_to_non_nullable
as String,title: null == title ? _self.title : title // ignore: cast_nullable_to_non_nullable
as String,summary: null == summary ? _self.summary : summary // ignore: cast_nullable_to_non_nullable
as String,publishedAt: null == publishedAt ? _self.publishedAt : publishedAt // ignore: cast_nullable_to_non_nullable
as DateTime,authorName: null == authorName ? _self.authorName : authorName // ignore: cast_nullable_to_non_nullable
as String,bodyMarkdown: null == bodyMarkdown ? _self.bodyMarkdown : bodyMarkdown // ignore: cast_nullable_to_non_nullable
as String,coverImageUrl: freezed == coverImageUrl ? _self.coverImageUrl : coverImageUrl // ignore: cast_nullable_to_non_nullable
as String?,tags: null == tags ? _self._tags : tags // ignore: cast_nullable_to_non_nullable
as List<String>,
  ));
}


}

// dart format on
