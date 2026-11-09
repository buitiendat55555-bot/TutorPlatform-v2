// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'booking_wizard_controller.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(BookingWizard)
final bookingWizardProvider = BookingWizardFamily._();

final class BookingWizardProvider
    extends $NotifierProvider<BookingWizard, WizardState> {
  BookingWizardProvider._({
    required BookingWizardFamily super.from,
    required String super.argument,
  }) : super(
         retry: null,
         name: r'bookingWizardProvider',
         isAutoDispose: true,
         dependencies: null,
         $allTransitiveDependencies: null,
       );

  @override
  String debugGetCreateSourceHash() => _$bookingWizardHash();

  @override
  String toString() {
    return r'bookingWizardProvider'
        ''
        '($argument)';
  }

  @$internal
  @override
  BookingWizard create() => BookingWizard();

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(WizardState value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<WizardState>(value),
    );
  }

  @override
  bool operator ==(Object other) {
    return other is BookingWizardProvider && other.argument == argument;
  }

  @override
  int get hashCode {
    return argument.hashCode;
  }
}

String _$bookingWizardHash() => r'2c8ee9ba0ac464ba0d32a7420c96f41007f77717';

final class BookingWizardFamily extends $Family
    with
        $ClassFamilyOverride<
          BookingWizard,
          WizardState,
          WizardState,
          WizardState,
          String
        > {
  BookingWizardFamily._()
    : super(
        retry: null,
        name: r'bookingWizardProvider',
        dependencies: null,
        $allTransitiveDependencies: null,
        isAutoDispose: true,
      );

  BookingWizardProvider call(String tutorId) =>
      BookingWizardProvider._(argument: tutorId, from: this);

  @override
  String toString() => r'bookingWizardProvider';
}

abstract class _$BookingWizard extends $Notifier<WizardState> {
  late final _$args = ref.$arg as String;
  String get tutorId => _$args;

  WizardState build(String tutorId);
  @$mustCallSuper
  @override
  WhenComplete runBuild() {
    final ref = this.ref as $Ref<WizardState, WizardState>;
    final element =
        ref.element
            as $ClassProviderElement<
              AnyNotifier<WizardState, WizardState>,
              WizardState,
              Object?,
              Object?
            >;
    return element.handleCreate(ref, () => build(_$args));
  }
}
