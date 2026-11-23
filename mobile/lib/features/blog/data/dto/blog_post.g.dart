// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'blog_post.dart';

// **************************************************************************
// JsonSerializableGenerator
// **************************************************************************

_BlogPostSummary _$BlogPostSummaryFromJson(Map<String, dynamic> json) =>
    _BlogPostSummary(
      slug: json['slug'] as String,
      title: json['title'] as String,
      summary: json['summary'] as String,
      publishedAt: DateTime.parse(json['publishedAt'] as String),
      authorName: json['authorName'] as String,
      coverImageUrl: json['coverImageUrl'] as String?,
      tags:
          (json['tags'] as List<dynamic>?)?.map((e) => e as String).toList() ??
          const <String>[],
    );

Map<String, dynamic> _$BlogPostSummaryToJson(_BlogPostSummary instance) =>
    <String, dynamic>{
      'slug': instance.slug,
      'title': instance.title,
      'summary': instance.summary,
      'publishedAt': instance.publishedAt.toIso8601String(),
      'authorName': instance.authorName,
      'coverImageUrl': instance.coverImageUrl,
      'tags': instance.tags,
    };

_BlogPost _$BlogPostFromJson(Map<String, dynamic> json) => _BlogPost(
  slug: json['slug'] as String,
  title: json['title'] as String,
  summary: json['summary'] as String,
  publishedAt: DateTime.parse(json['publishedAt'] as String),
  authorName: json['authorName'] as String,
  bodyMarkdown: json['bodyMarkdown'] as String,
  coverImageUrl: json['coverImageUrl'] as String?,
  tags:
      (json['tags'] as List<dynamic>?)?.map((e) => e as String).toList() ??
      const <String>[],
);

Map<String, dynamic> _$BlogPostToJson(_BlogPost instance) => <String, dynamic>{
  'slug': instance.slug,
  'title': instance.title,
  'summary': instance.summary,
  'publishedAt': instance.publishedAt.toIso8601String(),
  'authorName': instance.authorName,
  'bodyMarkdown': instance.bodyMarkdown,
  'coverImageUrl': instance.coverImageUrl,
  'tags': instance.tags,
};
