// GENERATED CODE - DO NOT MODIFY BY HAND

part of 'auth_avatar.dart';

// **************************************************************************
// RiverpodGenerator
// **************************************************************************

// GENERATED CODE - DO NOT MODIFY BY HAND
// ignore_for_file: type=lint, type=warning
/// Header `Authorization` cho ảnh đại diện cần đăng nhập
/// (`/api/users/{id}/avatar`). Không có token hoặc lỗi thì null.

@ProviderFor(avatarHeaders)
final avatarHeadersProvider = AvatarHeadersProvider._();

/// Header `Authorization` cho ảnh đại diện cần đăng nhập
/// (`/api/users/{id}/avatar`). Không có token hoặc lỗi thì null.

final class AvatarHeadersProvider
    extends
        $FunctionalProvider<
          AsyncValue<Map<String, String>?>,
          Map<String, String>?,
          FutureOr<Map<String, String>?>
        >
    with
        $FutureModifier<Map<String, String>?>,
        $FutureProvider<Map<String, String>?> {
  /// Header `Authorization` cho ảnh đại diện cần đăng nhập
  /// (`/api/users/{id}/avatar`). Không có token hoặc lỗi thì null.
  AvatarHeadersProvider._()
    : super(
        from: null,
        argument: null,
        retry: null,
        name: r'avatarHeadersProvider',
        isAutoDispose: true,
        dependencies: null,
        $allTransitiveDependencies: null,
      );

  @override
  String debugGetCreateSourceHash() => _$avatarHeadersHash();

  @$internal
  @override
  $FutureProviderElement<Map<String, String>?> $createElement(
    $ProviderPointer pointer,
  ) => $FutureProviderElement(pointer);

  @override
  FutureOr<Map<String, String>?> create(Ref ref) {
    return avatarHeaders(ref);
  }
}

String _$avatarHeadersHash() => r'88a2db20714f52d0900f5fdc131ca69e5cf6c072';
