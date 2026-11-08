// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'tutor_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(tutorRepository)
final tutorRepositoryProvider = TutorRepositoryProvider._();

final class TutorRepositoryProvider
    extends
        $FunctionalProvider<TutorRepository, TutorRepository, TutorRepository>
    with $Provider<TutorRepository> {
  TutorRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'tutorRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$tutorRepositoryHash();

  @$internal
  @override
  $ProviderElement<TutorRepository> $createElement($ProviderPointer pointer) =>
      $ProviderElement(pointer);

  @override
  TutorRepository create(Ref ref) {
    return tutorRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(TutorRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<TutorRepository>(value),
    );
  }
}

String _$tutorRepositoryHash() => r'7b4b13159329c61372dc22155652b985bc7c4d12';

/// Hồ sơ gia sư của tôi (chỉ đọc); `null` = chưa tạo.

@ProviderFor(myTutorProfile)
final myTutorProfileProvider = MyTutorProfileProvider._();

/// Hồ sơ gia sư của tôi (chỉ đọc); `null` = chưa tạo.

final class MyTutorProfileProvider
    extends
        $FunctionalProvider<
          AsyncValue<MyTutorProfile?>,
          MyTutorProfile?,
          FutureOr<MyTutorProfile?>
        >
    with $FutureModifier<MyTutorProfile?>, $FutureProvider<MyTutorProfile?> {
  /// Hồ sơ gia sư của tôi (chỉ đọc); `null` = chưa tạo.
  MyTutorProfileProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'myTutorProfileProvider',
        isAutoDispose: true,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$myTutorProfileHash();

  @$internal
  @override
  $FutureProviderElement<MyTutorProfile?> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<MyTutorProfile?> create(Ref ref) {
    return myTutorProfile(ref);
  }
}

String _$myTutorProfileHash() => r'672d485adebd170fa98ef40eaf8f3b5c54437776';
