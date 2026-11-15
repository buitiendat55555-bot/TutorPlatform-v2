// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'google_id_token_source.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(googleIdTokenSource)
final googleIdTokenSourceProvider = GoogleIdTokenSourceProvider._();

final class GoogleIdTokenSourceProvider
    extends
        $FunctionalProvider<
          GoogleIdTokenSource,
          GoogleIdTokenSource,
          GoogleIdTokenSource
        >
    with $Provider<GoogleIdTokenSource> {
  GoogleIdTokenSourceProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'googleIdTokenSourceProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$googleIdTokenSourceHash();

  @$internal
  @override
  $ProviderElement<GoogleIdTokenSource> $createElement(
    $ProviderPointer pointer,
  ) => $ProviderElement(pointer);

  @override
  GoogleIdTokenSource create(Ref ref) {
    return googleIdTokenSource(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(GoogleIdTokenSource value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<GoogleIdTokenSource>(value),
    );
  }
}

String _$googleIdTokenSourceHash() =>
    r'f8142260fdd014804e624718d19f691f42e77d5e';
