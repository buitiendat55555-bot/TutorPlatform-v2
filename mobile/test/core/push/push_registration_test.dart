import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/push/push_gateway.dart';
import 'package:tutorplatform/core/push/push_registration.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';

class _FakeGateway extends NoopPushGateway {
  new({this.available = true, this.token = 'tok-1'});

  final bool available;
  final String? token;
  final refresh = StreamController<String>.broadcast();

  @override
  Future<bool> init() async => available;

  @override
  Future<String?> requestToken() async => token;

  @override
  Stream<String> get onTokenRefresh => refresh.stream;
}

class _RecordingAdapter implements HttpClientAdapter {
  final calls = <String>[];

  @override
  Future<ResponseBody> fetch(
    RequestOptions options,
    Stream<List<int>>? requestStream,
    Future<void>? cancelFuture,
  ) async {
    calls.add('${options.method} ${options.path} ${options.data}');
    return ResponseBody.fromString('', 204);
  }

  @override
  void close({bool force = false}) {}
}

void main() {
  late _RecordingAdapter adapter;
  late Dio dio;

  setUp(() {
    adapter = _RecordingAdapter();
    dio = Dio()..httpClientAdapter = adapter;
  });

  test('đăng ký token sau start, gửi lại khi token đổi, gỡ khi stop', () async {
    final gateway = _FakeGateway();
    final registration = PushRegistration(gateway, dio);

    await registration.start();
    gateway.refresh.add('tok-2');
    await Future<void>.delayed(const Duration(milliseconds: 20));
    await registration.stop();

    expect(adapter.calls, [
      'PUT /api/devices/push-token {token: tok-1, platform: android}',
      'PUT /api/devices/push-token {token: tok-2, platform: android}',
      'DELETE /api/devices/push-token {token: tok-2}',
    ]);
  });

  test(
    'không có Firebase hoặc bị từ chối quyền: không gọi API, không lỗi',
    () async {
      await PushRegistration(_FakeGateway(available: false), dio).start();
      await PushRegistration(_FakeGateway(token: null), dio).start();
      expect(adapter.calls, isEmpty);
    },
  );

  test('dữ liệu push ⇒ đích điều hướng đúng', () {
    final n = notificationFromPush({
      'type': 'NewMessage',
      'conversationId': 'c1',
    });
    expect(n.type, NotificationType.newMessage);
    expect(notificationTarget(n, AppRole.student), '/tin-nhan/c1');
    final unknown = notificationFromPush({'type': 'Lạ'});
    expect(unknown.type, NotificationType.unknown);
  });
}
