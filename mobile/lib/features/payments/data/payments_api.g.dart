// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'payments_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(paymentsRepository)
final paymentsRepositoryProvider = PaymentsRepositoryProvider._();

final class PaymentsRepositoryProvider
    extends
        $FunctionalProvider<
          PaymentsRepository,
          PaymentsRepository,
          PaymentsRepository
        >
    with $Provider<PaymentsRepository> {
  PaymentsRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'paymentsRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$paymentsRepositoryHash();

  @$internal
  @override
  $ProviderElement<PaymentsRepository> $createElement(
    $ProviderPointer pointer,
  ) => $ProviderElement(pointer);

  @override
  PaymentsRepository create(Ref ref) {
    return paymentsRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(PaymentsRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<PaymentsRepository>(value),
    );
  }
}

String _$paymentsRepositoryHash() =>
    r'9d077fbaf9f9f11ea1584af8f6a6776548642ecf';

/// Gốc API dùng để kiểm URL thanh toán cùng-origin (test ghi đè).

@ProviderFor(paymentApiBase)
final paymentApiBaseProvider = PaymentApiBaseProvider._();

/// Gốc API dùng để kiểm URL thanh toán cùng-origin (test ghi đè).

final class PaymentApiBaseProvider extends $FunctionalProvider<Uri, Uri, Uri>
    with $Provider<Uri> {
  /// Gốc API dùng để kiểm URL thanh toán cùng-origin (test ghi đè).
  PaymentApiBaseProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'paymentApiBaseProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$paymentApiBaseHash();

  @$internal
  @override
  $ProviderElement<Uri> $createElement($ProviderPointer pointer) =>
      $ProviderElement(pointer);

  @override
  Uri create(Ref ref) {
    return paymentApiBase(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(Uri value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<Uri>(value),
    );
  }
}

String _$paymentApiBaseHash() => r'a5dcf22660585b4559c3b51691474ea1dadfb51d';
