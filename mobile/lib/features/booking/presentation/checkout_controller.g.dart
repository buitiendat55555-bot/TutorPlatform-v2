// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'checkout_controller.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(Checkout)
final checkoutProvider = CheckoutFamily._();

final class CheckoutProvider
    extends $NotifierProvider<Checkout, CheckoutState> {
  CheckoutProvider._({
    required CheckoutFamily super.from,
    required String super.argument,
  }) : super(
         retry: null,
         name: r'checkoutProvider',
         isAutoDispose: true,
         dependencies: null,
         $allTransitiveDependencies: null,
       );

  @override
  String debugGetCreateSourceHash() => _$checkoutHash();

  @override
  String toString() {
    return r'checkoutProvider'
        ''
        '($argument)';
  }

  @$internal
  @override
  Checkout create() => Checkout();

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(CheckoutState value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<CheckoutState>(value),
    );
  }

  @override
  bool operator ==(Object other) {
    return other is CheckoutProvider && other.argument == argument;
  }

  @override
  int get hashCode {
    return argument.hashCode;
  }
}

String _$checkoutHash() => r'3bbb808b8aec7c872c61a4c5246e938d063dfbac';

final class CheckoutFamily extends $Family
    with
        $ClassFamilyOverride<
          Checkout,
          CheckoutState,
          CheckoutState,
          CheckoutState,
          String
        > {
  CheckoutFamily._()
    : super(
        retry: null,
        name: r'checkoutProvider',
        dependencies: null,
        $allTransitiveDependencies: null,
        isAutoDispose: true,
      );

  CheckoutProvider call(String bookingId) =>
      CheckoutProvider._(argument: bookingId, from: this);

  @override
  String toString() => r'checkoutProvider';
}

abstract class _$Checkout extends $Notifier<CheckoutState> {
  late final _$args = ref.$arg as String;
  String get bookingId => _$args;

  CheckoutState build(String bookingId);
  @$mustCallSuper
  @override
  WhenComplete runBuild() {
    final ref = this.ref as $Ref<CheckoutState, CheckoutState>;
    final element =
        ref.element
            as $ClassProviderElement<
              AnyNotifier<CheckoutState, CheckoutState>,
              CheckoutState,
              Object?,
              Object?
            >;
    return element.handleCreate(ref, () => build(_$args));
  }
}
