// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'blog_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(blogRepository)
final blogRepositoryProvider = BlogRepositoryProvider._();

final class BlogRepositoryProvider
    extends $FunctionalProvider<BlogRepository, BlogRepository, BlogRepository>
    with $Provider<BlogRepository> {
  BlogRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'blogRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$blogRepositoryHash();

  @$internal
  @override
  $ProviderElement<BlogRepository> $createElement($ProviderPointer pointer) =>
      $ProviderElement(pointer);

  @override
  BlogRepository create(Ref ref) {
    return blogRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(BlogRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<BlogRepository>(value),
    );
  }
}

String _$blogRepositoryHash() => r'86835982ac8c24afa5145ac7affc4300992df64e';
