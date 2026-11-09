// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutors_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(tutorsRepository)
final tutorsRepositoryProvider = TutorsRepositoryProvider._();

final class TutorsRepositoryProvider
    extends
        $FunctionalProvider<
          TutorsRepository,
          TutorsRepository,
          TutorsRepository
        >
    with $Provider<TutorsRepository> {
  TutorsRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'tutorsRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$tutorsRepositoryHash();

  @$internal
  @override
  $ProviderElement<TutorsRepository> $createElement($ProviderPointer pointer) =>
      $ProviderElement(pointer);

  @override
  TutorsRepository create(Ref ref) {
    return tutorsRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(TutorsRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<TutorsRepository>(value),
    );
  }
}

String _$tutorsRepositoryHash() => r'256710881b1680210405ef25ade5279842df499b';

/// Hồ sơ công khai của gia sư.

@ProviderFor(tutorDetail)
final tutorDetailProvider = TutorDetailFamily._();

/// Hồ sơ công khai của gia sư.

final class TutorDetailProvider
    extends
        $FunctionalProvider<
          AsyncValue<TutorDetail>,
          TutorDetail,
          FutureOr<TutorDetail>
        >
    with $FutureModifier<TutorDetail>, $FutureProvider<TutorDetail> {
  /// Hồ sơ công khai của gia sư.
  TutorDetailProvider._({
    required TutorDetailFamily super.from,
    required String super.argument,
  }) : super(
         retry: null,
         name: r'tutorDetailProvider',
         isAutoDispose: true,
         dependencies: null,
         $allTransitiveDependencies: null,
       );

  @override
  String debugGetCreateSourceHash() => _$tutorDetailHash();

  @override
  String toString() {
    return r'tutorDetailProvider'
        ''
        '($argument)';
  }

  @$internal
  @override
  $FutureProviderElement<TutorDetail> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<TutorDetail> create(Ref ref) {
    final argument = this.argument as String;
    return tutorDetail(ref, argument);
  }

  @override
  bool operator ==(Object other) {
    return other is TutorDetailProvider && other.argument == argument;
  }

  @override
  int get hashCode {
    return argument.hashCode;
  }
}

String _$tutorDetailHash() => r'5c38afc38b0f3f7c4f83ebfc274a7bfd7fe3318c';

/// Hồ sơ công khai của gia sư.

final class TutorDetailFamily extends $Family
    with $FunctionalFamilyOverride<FutureOr<TutorDetail>, String> {
  TutorDetailFamily._()
    : super(
        retry: null,
        name: r'tutorDetailProvider',
        dependencies: null,
        $allTransitiveDependencies: null,
        isAutoDispose: true,
      );

  /// Hồ sơ công khai của gia sư.

  TutorDetailProvider call(String id) =>
      TutorDetailProvider._(argument: id, from: this);

  @override
  String toString() => r'tutorDetailProvider';
}

/// Khung bận của gia sư trong tuần bắt đầu từ [weekStart] (UTC).

@ProviderFor(tutorBusy)
final tutorBusyProvider = TutorBusyFamily._();

/// Khung bận của gia sư trong tuần bắt đầu từ [weekStart] (UTC).

final class TutorBusyProvider
    extends
        $FunctionalProvider<
          AsyncValue<List<BusySlot>>,
          List<BusySlot>,
          FutureOr<List<BusySlot>>
        >
    with $FutureModifier<List<BusySlot>>, $FutureProvider<List<BusySlot>> {
  /// Khung bận của gia sư trong tuần bắt đầu từ [weekStart] (UTC).
  TutorBusyProvider._({
    required TutorBusyFamily super.from,
    required (String, DateTime) super.argument,
  }) : super(
         retry: null,
         name: r'tutorBusyProvider',
         isAutoDispose: true,
         dependencies: null,
         $allTransitiveDependencies: null,
       );

  @override
  String debugGetCreateSourceHash() => _$tutorBusyHash();

  @override
  String toString() {
    return r'tutorBusyProvider'
        ''
        '$argument';
  }

  @$internal
  @override
  $FutureProviderElement<List<BusySlot>> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<List<BusySlot>> create(Ref ref) {
    final argument = this.argument as (String, DateTime);
    return tutorBusy(ref, argument.$1, argument.$2);
  }

  @override
  bool operator ==(Object other) {
    return other is TutorBusyProvider && other.argument == argument;
  }

  @override
  int get hashCode {
    return argument.hashCode;
  }
}

String _$tutorBusyHash() => r'cd75c6b76c5c62f8fa635f7ee096b5f79afca019';

/// Khung bận của gia sư trong tuần bắt đầu từ [weekStart] (UTC).

final class TutorBusyFamily extends $Family
    with
        $FunctionalFamilyOverride<
          FutureOr<List<BusySlot>>,
          (String, DateTime)
        > {
  TutorBusyFamily._()
    : super(
        retry: null,
        name: r'tutorBusyProvider',
        dependencies: null,
        $allTransitiveDependencies: null,
        isAutoDispose: true,
      );

  /// Khung bận của gia sư trong tuần bắt đầu từ [weekStart] (UTC).

  TutorBusyProvider call(String id, DateTime weekStart) =>
      TutorBusyProvider._(argument: (id, weekStart), from: this);

  @override
  String toString() => r'tutorBusyProvider';
}
