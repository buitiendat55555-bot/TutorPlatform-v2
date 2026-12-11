import 'package:dio/dio.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/device/native_alarm.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';
import 'package:tutorplatform/features/focus/domain/focus.dart';

/// `/api/focus/*`.
class FocusApi implements FocusRepository {
  const new(this._dio);

  final Dio _dio;

  Future<Map<String, Object?>> _call(
    Future<Response<Object?>> Function() f,
  ) async {
    try {
      final r = await f();
      return (r.data! as Map).cast<String, Object?>();
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  @override
  Future<FocusSummary> me() async =>
      FocusSummary.fromJson(await _call(() => _dio.get('/api/focus/me')));

  @override
  Future<FocusSession> start() async => FocusSession.fromJson(
    await _call(() => _dio.post('/api/focus/sessions')),
  );

  @override
  Future<FocusCompletion> complete(String id) async => FocusCompletion.fromJson(
    await _call(() => _dio.post('/api/focus/sessions/$id/complete')),
  );

  @override
  Future<void> wilt(String id) async {
    await _call(() => _dio.post('/api/focus/sessions/$id/wilt'));
  }
}

final focusRepositoryProvider = Provider<FocusRepository>(
  (ref) => FocusApi(ref.watch(apiDioProvider)),
);

/// Đợt 10: hết phiên/cây héo rung theo luồng BÁO THỨC (vẫn rung khi máy để
/// im lặng — rung nhẹ của HapticFeedback gần như không thấy); không có kênh
/// native (iOS, test) thì dùng HapticFeedback.
Future<void> focusHaptic(
  FocusHaptic kind, {
  NativeAlarm native = const NativeAlarm(),
}) async {
  final pattern = switch (kind) {
    FocusHaptic.start => null,
    FocusHaptic.wilt => const [0, 600, 250, 600],
    FocusHaptic.done => const [0, 400, 200, 400, 200, 800],
  };
  if (pattern != null && await native.vibrate(pattern)) return;
  await switch (kind) {
    FocusHaptic.start => HapticFeedback.mediumImpact(),
    FocusHaptic.wilt => HapticFeedback.heavyImpact(),
    FocusHaptic.done => HapticFeedback.mediumImpact(),
  };
}

final focusHapticProvider = Provider<Future<void> Function(FocusHaptic kind)>(
  (ref) => focusHaptic,
);

/// Giữ màn hình sáng suốt phiên (dùng chung khoá màn hình với phòng học).
final focusKeepScreenOnProvider =
    Provider<Future<void> Function({required bool on})>((ref) {
      final wakelock = ref.watch(wakelockProvider);
      return ({required on}) => on ? wakelock.enable() : wakelock.disable();
    });

final focusClockProvider = Provider<DateTime Function()>((ref) => DateTime.now);
