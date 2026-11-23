// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'quiz_battle_api.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning

@ProviderFor(quizBattleRepository)
final quizBattleRepositoryProvider = QuizBattleRepositoryProvider._();

final class QuizBattleRepositoryProvider
    extends
        $FunctionalProvider<
          QuizBattleRepository,
          QuizBattleRepository,
          QuizBattleRepository
        >
    with $Provider<QuizBattleRepository> {
  QuizBattleRepositoryProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'quizBattleRepositoryProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$quizBattleRepositoryHash();

  @$internal
  @override
  $ProviderElement<QuizBattleRepository> $createElement(
    $ProviderPointer pointer,
  ) => $ProviderElement(pointer);

  @override
  QuizBattleRepository create(Ref ref) {
    return quizBattleRepository(ref);
  }

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(QuizBattleRepository value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<QuizBattleRepository>(value),
    );
  }
}

String _$quizBattleRepositoryHash() =>
    r'11a5b266619a092a82878ed0494e87d8b0a508b6';
