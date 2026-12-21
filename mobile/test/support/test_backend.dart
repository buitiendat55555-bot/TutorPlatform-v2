import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart' show ThemeMode;
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:tutorplatform/core/auth/token_store.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/auth_interceptor.dart';
import 'package:tutorplatform/core/realtime/hub_providers.dart';
import 'package:tutorplatform/core/theme/theme_mode_controller.dart';
import 'package:tutorplatform/features/ai/data/flashcard_memory_store.dart';
import 'package:tutorplatform/features/ai/domain/spaced_repetition.dart';
import 'package:tutorplatform/features/gamification/data/badge_seen_store.dart';
import 'package:tutorplatform/features/home_widget/data/plugin_home_widget_gateway.dart';
import 'package:tutorplatform/features/home_widget/domain/next_session_widget.dart';
import 'package:tutorplatform/features/onboarding/data/onboarding_store.dart';

import 'fake_http.dart';
import 'fake_hub.dart';
import 'fake_token_store.dart';

typedef Handler = FutureOr<ResponseBody> Function(RequestOptions options);

/// Backend giả cho test: định tuyến theo `"METHOD /path"`, ghi lại request,
/// và dựng các override Riverpod để dùng NGUYÊN stack dio + interceptor +
/// refresher thật của app.
class TestBackend {
  new({String? refreshToken, String? role})
    : store = FakeTokenStore(refreshToken: refreshToken, role: role);

  final FakeTokenStore store;
  final Map<String, Handler> routes = {};

  /// Hub SignalR giả (không bao giờ mở socket thật trong test).
  final FakeHubFactory hubs = FakeHubFactory();

  late final FakeAdapter api = FakeAdapter(_route);
  late final FakeAdapter refresh = FakeAdapter(_routeRefresh);

  Handler? refreshHandler;

  void on(String methodAndPath, Handler handler) =>
      routes[methodAndPath] = handler;

  FutureOr<ResponseBody> _route(RequestOptions o) {
    final handler = routes['${o.method} ${o.path}'];
    if (handler == null) return problemBody(404, title: 'not found');
    return handler(o);
  }

  FutureOr<ResponseBody> _routeRefresh(RequestOptions o) =>
      (refreshHandler ?? (_) => problemBody(401))(o);

  /// Lựa chọn sáng/tối trong bộ nhớ (thay flutter_secure_storage).
  final MemoryThemeStore themeStore = MemoryThemeStore();
  final MemoryOnboardingStore onboardingStore = MemoryOnboardingStore();
  final MemoryBadgeSeenStore badgeSeenStore = MemoryBadgeSeenStore();
  final MemoryFlashcardStore flashcardStore = MemoryFlashcardStore();

  /// Widget màn hình chính; `null` (mặc định) ⇒ không đồng bộ.
  HomeWidgetGateway? homeWidget;

  List<Override> get overrides => [
    hubFactoryProvider.overrideWithValue(hubs.call),
    tokenStoreProvider.overrideWithValue(store as TokenStore),
    themePreferenceStoreProvider.overrideWithValue(themeStore),
    onboardingStoreProvider.overrideWithValue(onboardingStore),
    badgeSeenStoreProvider.overrideWithValue(badgeSeenStore),
    flashcardMemoryStoreProvider.overrideWithValue(flashcardStore),
    // Widget màn hình chính: tắt mặc định, test riêng bật bằng bản giả.
    homeWidgetGatewayProvider.overrideWithValue(homeWidget),
    refreshDioProvider.overrideWithValue(
      Dio(BaseOptions(baseUrl: 'http://api.test'))..httpClientAdapter = refresh,
    ),
    apiDioProvider.overrideWith((ref) {
      final dio = Dio(BaseOptions(baseUrl: 'http://api.test'))
        ..httpClientAdapter = api;
      dio.interceptors.add(
        AuthInterceptor(dio: dio, refresher: ref.watch(tokenRefresherProvider)),
      );
      return dio;
    }),
  ];
}

class MemoryThemeStore implements ThemePreferenceStore {
  ThemeMode? value;

  @override
  Future<ThemeMode?> read() async => value;

  @override
  Future<void> write(ThemeMode mode) async => value = mode;
}

/// Tiến độ ôn thẻ trong bộ nhớ (thay `flutter_secure_storage` khi test).
class MemoryFlashcardStore implements FlashcardMemoryStore {
  final decks = <String, Map<String, CardMemory>>{};

  /// Có ⇒ `read` chờ tới khi hoàn tất (giữ màn ở trạng thái đang tải).
  Completer<void>? readGate;

  @override
  Future<Map<String, CardMemory>> read(String deckId) async {
    if (readGate case final gate?) await gate.future;
    return {...?decks[deckId]};
  }

  @override
  Future<void> write(String deckId, Map<String, CardMemory> memory) async =>
      decks[deckId] = {...memory};
}
