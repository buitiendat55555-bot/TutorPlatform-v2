// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'wallet_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(walletRepository)
final walletRepositoryProvider = WalletRepositoryProvider._();

final class WalletRepositoryProvider
    extends
        $FunctionalProvider<
          WalletRepository,
          WalletRepository,
          WalletRepository
        >
    with $Provider<WalletRepository> {
  WalletRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'walletRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$walletRepositoryHash();

  @$internal
  @override
  $ProviderElement<WalletRepository> $createElement($ProviderPointer pointer) =>
      $ProviderElement(pointer);

  @override
  WalletRepository create(Ref ref) {
    return walletRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(WalletRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<WalletRepository>(value),
    );
  }
}

String _$walletRepositoryHash() => r'ddead65cb7cba84452d599375af8ebf30357f261';

/// Số dư ví; `ref.invalidate(walletBalanceProvider)` sau mọi thao tác tiền.

@ProviderFor(walletBalance)
final walletBalanceProvider = WalletBalanceProvider._();

/// Số dư ví; `ref.invalidate(walletBalanceProvider)` sau mọi thao tác tiền.

final class WalletBalanceProvider
    extends
        $FunctionalProvider<
          AsyncValue<WalletBalance>,
          WalletBalance,
          FutureOr<WalletBalance>
        >
    with $FutureModifier<WalletBalance>, $FutureProvider<WalletBalance> {
  /// Số dư ví; `ref.invalidate(walletBalanceProvider)` sau mọi thao tác tiền.
  WalletBalanceProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'walletBalanceProvider',
        isAutoDispose: true,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$walletBalanceHash();

  @$internal
  @override
  $FutureProviderElement<WalletBalance> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<WalletBalance> create(Ref ref) {
    return walletBalance(ref);
  }
}

String _$walletBalanceHash() => r'0c1b75c7c31323dcc97dbe8d0e21917c81d7249b';
