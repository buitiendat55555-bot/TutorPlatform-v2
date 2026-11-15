// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'config_providers.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning
/// `GET /api/config` (công khai). Lỗi không ném ra ngoài: dùng
/// [PublicConfig.fallback] để app vẫn chạy khi offline.

@ProviderFor(publicConfig)
final publicConfigProvider = PublicConfigProvider._();

/// `GET /api/config` (công khai). Lỗi không ném ra ngoài: dùng
/// [PublicConfig.fallback] để app vẫn chạy khi offline.

final class PublicConfigProvider
    extends
        $FunctionalProvider<
          AsyncValue<PublicConfig>,
          PublicConfig,
          FutureOr<PublicConfig>
        >
    with $FutureModifier<PublicConfig>, $FutureProvider<PublicConfig> {
  /// `GET /api/config` (công khai). Lỗi không ném ra ngoài: dùng
  /// [PublicConfig.fallback] để app vẫn chạy khi offline.
  PublicConfigProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'publicConfigProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$publicConfigHash();

  @$internal
  @override
  $FutureProviderElement<PublicConfig> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<PublicConfig> create(Ref ref) {
    return publicConfig(ref);
  }
}

String _$publicConfigHash() => r'731f11edb3eed1d7af049abacf178ad362f97786';

/// Cấu hình đồng bộ cho widget: chưa tải xong thì dùng giá trị mặc định.

@ProviderFor(policy)
final policyProvider = PolicyProvider._();

/// Cấu hình đồng bộ cho widget: chưa tải xong thì dùng giá trị mặc định.

final class PolicyProvider
    extends $FunctionalProvider<PublicConfig, PublicConfig, PublicConfig>
    with $Provider<PublicConfig> {
  /// Cấu hình đồng bộ cho widget: chưa tải xong thì dùng giá trị mặc định.
  PolicyProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'policyProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$policyHash();

  @$internal
  @override
  $ProviderElement<PublicConfig> $createElement($ProviderPointer pointer) =>
      $ProviderElement(pointer);

  @override
  PublicConfig create(Ref ref) {
    return policy(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(PublicConfig value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<PublicConfig>(value),
    );
  }
}

String _$policyHash() => r'dcd4d442456b0b354add6006ac38604848ebae98';
