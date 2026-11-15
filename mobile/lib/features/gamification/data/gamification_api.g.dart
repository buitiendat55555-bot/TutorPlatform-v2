// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'gamification_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(gamificationRepository)
final gamificationRepositoryProvider = GamificationRepositoryProvider._();

final class GamificationRepositoryProvider
    extends
        $FunctionalProvider<
          GamificationRepository,
          GamificationRepository,
          GamificationRepository
        >
    with $Provider<GamificationRepository> {
  GamificationRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'gamificationRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$gamificationRepositoryHash();

  @$internal
  @override
  $ProviderElement<GamificationRepository> $createElement(
    $ProviderPointer pointer,
  ) => $ProviderElement(pointer);

  @override
  GamificationRepository create(Ref ref) {
    return gamificationRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(GamificationRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<GamificationRepository>(value),
    );
  }
}

String _$gamificationRepositoryHash() =>
    r'cb5613940cd7eee31dfc1dd864f5a2ef1fd8754e';

/// Thành tích của người dùng hiện tại; `ref.invalidate(gamificationMeProvider)`
/// khi có thông báo `BadgeEarned`.

@ProviderFor(gamificationMe)
final gamificationMeProvider = GamificationMeProvider._();

/// Thành tích của người dùng hiện tại; `ref.invalidate(gamificationMeProvider)`
/// khi có thông báo `BadgeEarned`.

final class GamificationMeProvider
    extends
        $FunctionalProvider<
          AsyncValue<GamificationMe>,
          GamificationMe,
          FutureOr<GamificationMe>
        >
    with $FutureModifier<GamificationMe>, $FutureProvider<GamificationMe> {
  /// Thành tích của người dùng hiện tại; `ref.invalidate(gamificationMeProvider)`
  /// khi có thông báo `BadgeEarned`.
  GamificationMeProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'gamificationMeProvider',
        isAutoDispose: true,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$gamificationMeHash();

  @$internal
  @override
  $FutureProviderElement<GamificationMe> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<GamificationMe> create(Ref ref) {
    return gamificationMe(ref);
  }
}

String _$gamificationMeHash() => r'a91fc4899c971acc48e1a2c2dd99cc3d73b889dc';
