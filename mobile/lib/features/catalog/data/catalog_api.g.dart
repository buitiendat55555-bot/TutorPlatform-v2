// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'catalog_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(catalogRepository)
final catalogRepositoryProvider = CatalogRepositoryProvider._();

final class CatalogRepositoryProvider
    extends
        $FunctionalProvider<
          CatalogRepository,
          CatalogRepository,
          CatalogRepository
        >
    with $Provider<CatalogRepository> {
  CatalogRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'catalogRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$catalogRepositoryHash();

  @$internal
  @override
  $ProviderElement<CatalogRepository> $createElement(
    $ProviderPointer pointer,
  ) => $ProviderElement(pointer);

  @override
  CatalogRepository create(Ref ref) {
    return catalogRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(CatalogRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<CatalogRepository>(value),
    );
  }
}

String _$catalogRepositoryHash() => r'c3c713ea1faecb09bb645e9cda3cba7de0871bbb';

/// Danh mục được giữ trong bộ nhớ suốt phiên chạy; kéo-để-làm-mới ở màn
/// Khám phá gọi `ref.invalidate` để tải lại.

@ProviderFor(catalog)
final catalogProvider = CatalogProvider._();

/// Danh mục được giữ trong bộ nhớ suốt phiên chạy; kéo-để-làm-mới ở màn
/// Khám phá gọi `ref.invalidate` để tải lại.

final class CatalogProvider
    extends $FunctionalProvider<AsyncValue<Catalog>, Catalog, FutureOr<Catalog>>
    with $FutureModifier<Catalog>, $FutureProvider<Catalog> {
  /// Danh mục được giữ trong bộ nhớ suốt phiên chạy; kéo-để-làm-mới ở màn
  /// Khám phá gọi `ref.invalidate` để tải lại.
  CatalogProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'catalogProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$catalogHash();

  @$internal
  @override
  $FutureProviderElement<Catalog> $createElement($ProviderPointer pointer) =>
      $FutureProviderElement(pointer);

  @override
  FutureOr<Catalog> create(Ref ref) {
    return catalog(ref);
  }
}

String _$catalogHash() => r'13df05ac98d6a751958905adbefb61eb327ebc22';
