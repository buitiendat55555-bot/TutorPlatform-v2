import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';

import 'fake_http.dart';
import 'fake_hub.dart';
import 'fake_webrtc.dart';
import 'test_backend.dart';

/// Dữ liệu + bản giả dùng chung cho test phòng học (widget + ảnh chụp).
final classroomFrom = DateTime.utc(2030, 1, 7, 11, 45);
final classroomStart = DateTime.utc(2030, 1, 7, 12);

Map<String, Object?> classroomSessionJson({bool canJoinNow = true}) => {
  'sessionId': 's-1',
  'bookingId': 'b-1',
  'subjectName': 'Toán',
  'startsAt': classroomStart.toIso8601String(),
  'endsAt': classroomStart.add(const Duration(minutes: 90)).toIso8601String(),
  'myRole': 'Student',
  'counterpart': {'id': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
  'iceServers': [
    {
      'urls': ['stun:stun.example.org'],
    },
  ],
  'fallbackMeetingUrl': 'https://meet.example.org/room-1',
  'canJoinFrom': classroomFrom.toIso8601String(),
  'canJoinUntil': classroomStart
      .add(const Duration(minutes: 120))
      .toIso8601String(),
  'canJoinNow': canJoinNow,
};

class ClassroomHarness {
  new({
    PermissionResult camera = PermissionResult.granted,
    PermissionResult microphone = PermissionResult.granted,
    PermissionResult? cameraAfter,
    PermissionResult? microphoneAfter,
    bool canJoinNow = true,
    String role = 'Student',
    this.now,
    this.videoView,
  }) : gateway = FakePermissionGateway(
         camera: camera,
         microphone: microphone,
         cameraAfterRequest: cameraAfter,
         microphoneAfterRequest: microphoneAfter,
       ),
       backend = TestBackend(refreshToken: 'rt', role: role) {
    backend
      ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
      ..on(
        'GET /api/classroom/sessions/s-1',
        (_) => jsonBody(classroomSessionJson(canJoinNow: canJoinNow)),
      );
  }

  final FakePermissionGateway gateway;
  final FakeMediaSource source = FakeMediaSource();
  final TestBackend backend;
  final FakePeerPort port = FakePeerPort();
  final DateTime? now;

  /// Thay khung video (ảnh chụp dùng nền màu thay vì chữ).
  final VideoViewBuilder? videoView;
  int wakelockOn = 0;
  int wakelockOff = 0;

  FakeHub get hub => backend.hubs.of(HubName.classroom);

  List<Override> get overrides => [
    permissionGatewayProvider.overrideWithValue(gateway),
    localMediaSourceProvider.overrideWithValue(source),
    peerPortFactoryProvider.overrideWithValue((_) async => port),
    audioRouterProvider.overrideWithValue(FakeAudioRouter()),
    videoViewBuilderProvider.overrideWithValue(
      videoView ??
          (context, stream, {mirror = false}) =>
              Text('video:${stream?.id ?? '-'}'),
    ),
    wakelockProvider.overrideWithValue(FakeWakelock(this)),
    nowProvider.overrideWithValue(
      () => now ?? classroomStart.subtract(const Duration(minutes: 5)),
    ),
  ];
}

class FakeWakelock implements ScreenWakelock {
  new(this.h);

  final ClassroomHarness h;

  @override
  Future<void> enable() async => h.wakelockOn++;

  @override
  Future<void> disable() async => h.wakelockOff++;
}
