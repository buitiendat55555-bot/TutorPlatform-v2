// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'auth_controller.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning
/// Phiên đăng nhập của ứng dụng (ADR 0011).
///
/// Access token chỉ ở bộ nhớ (trong `TokenRefresher`), refresh token ở secure
/// storage. Provider dữ liệu của người dùng nên `ref.watch` id người dùng từ
/// controller này để tự làm mới khi đổi tài khoản.

@ProviderFor(AuthController)
final authControllerProvider = AuthControllerProvider._();

/// Phiên đăng nhập của ứng dụng (ADR 0011).
///
/// Access token chỉ ở bộ nhớ (trong `TokenRefresher`), refresh token ở secure
/// storage. Provider dữ liệu của người dùng nên `ref.watch` id người dùng từ
/// controller này để tự làm mới khi đổi tài khoản.
final class AuthControllerProvider
    extends $NotifierProvider<AuthController, AuthState> {
  /// Phiên đăng nhập của ứng dụng (ADR 0011).
  ///
  /// Access token chỉ ở bộ nhớ (trong `TokenRefresher`), refresh token ở secure
  /// storage. Provider dữ liệu của người dùng nên `ref.watch` id người dùng từ
  /// controller này để tự làm mới khi đổi tài khoản.
  AuthControllerProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'authControllerProvider',
        isAutoDispose: false,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$authControllerHash();

  @$internal
  @override
  AuthController create() => AuthController();

  /// {@macro riverpod.override_with_value}
  Override overrideWithValue(AuthState value) {
    return $ProviderOverride(
      origin: this,
      providerOverride: $SyncValueProvider<AuthState>(value),
    );
  }
}

String _$authControllerHash() => r'545a530caab5b6ea793c64d26e8d827bff028e14';

/// Phiên đăng nhập của ứng dụng (ADR 0011).
///
/// Access token chỉ ở bộ nhớ (trong `TokenRefresher`), refresh token ở secure
/// storage. Provider dữ liệu của người dùng nên `ref.watch` id người dùng từ
/// controller này để tự làm mới khi đổi tài khoản.

abstract class _$AuthController extends $Notifier<AuthState> {
  AuthState build();
  @$mustCallSuper
  @override
  WhenComplete runBuild() {
    final ref = this.ref as $Ref<AuthState, AuthState>;
    final element =
        ref.element
            as $ClassProviderElement<
              AnyNotifier<AuthState, AuthState>,
              AuthState,
              Object?,
              Object?
            >;
    return element.handleCreate(ref, build);
  }
}
