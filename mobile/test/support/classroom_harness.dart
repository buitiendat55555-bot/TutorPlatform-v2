import 'dart:async';
import 'dart:typed_data';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/classroom/data/lecture_consent_store.dart';
import 'package:tutorplatform/features/classroom/domain/attendance_monitor.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/presentation/classroom_providers.dart';

import 'fake_http.dart';
import 'fake_hub.dart';
import 'fake_webrtc.dart';
import 'pump_app.dart';
import 'test_backend.dart';

/// Dữ liệu + bản giả dùng chung cho test phòng học (widget + ảnh chụp).
final classroomFrom = DateTime.utc(2030, 1, 7, 11, 45);
final classroomStart = DateTime.utc(2030, 1, 7, 12);

/// Id người đăng nhập trong harness (`authJson`).
const String classroomMeId = '11111111-1111-1111-1111-111111111111';

Map<String, Object?> classroomSessionJson({
  bool canJoinNow = true,
  String myRole = 'Student',
  bool group = false,
}) => {
  if (group) ...{
    'isGroup': true,
    'groupTitle': 'Ôn tập phương trình',
    'capacity': 4,
    'members': [
      {
        'userId': myRole == 'Tutor' ? classroomMeId : 'peer-1',
        'fullName': myRole == 'Tutor' ? 'Nguyễn Minh Anh' : 'Nguyễn Thị Hoa',
      },
      {'userId': 'lan', 'fullName': 'Trần Lan'},
      {'userId': 'minh', 'fullName': 'Lê Minh'},
      if (myRole != 'Tutor')
        {'userId': classroomMeId, 'fullName': 'Nguyễn Minh Anh'},
    ],
  },
  'sessionId': 's-1',
  'bookingId': 'b-1',
  'subjectName': 'Toán',
  'startsAt': classroomStart.toIso8601String(),
  'endsAt': classroomStart.add(const Duration(minutes: 90)).toIso8601String(),
  'myRole': myRole,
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
    bool group = false,
    this.now,
    this.clock,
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
        (_) => jsonBody(
          classroomSessionJson(
            canJoinNow: canJoinNow,
            myRole: role,
            group: group,
          ),
        ),
      );
  }

  final FakePermissionGateway gateway;
  final FakeMediaSource source = FakeMediaSource();
  final TestBackend backend;
  final FakePeerPort port = FakePeerPort();

  /// `true`: mỗi phiên WebRTC một cổng riêng (lớp nhóm, mesh) — lưu ở [ports].
  bool multiPort = false;
  final List<FakePeerPort> ports = [];
  final DateTime? now;

  /// Đồng hồ chạy được (test đếm giờ); thắng [now].
  final DateTime Function()? clock;
  final FakeFaceDetector faces = FakeFaceDetector();

  /// Thay khung video (ảnh chụp dùng nền màu thay vì chữ).
  final VideoViewBuilder? videoView;
  final FakeBreakAlerts alerts = FakeBreakAlerts();
  final FakePcmSource mic = FakePcmSource();
  final FakeLectureUploader uploader = FakeLectureUploader();
  final MemoryLectureConsent consent = MemoryLectureConsent();
  int haptics = 0;
  int wakelockOn = 0;
  int wakelockOff = 0;

  FakeHub get hub => backend.hubs.of(HubName.classroom);

  List<Override> get overrides => [
    permissionGatewayProvider.overrideWithValue(gateway),
    localMediaSourceProvider.overrideWithValue(source),
    peerPortFactoryProvider.overrideWithValue((_) async {
      if (!multiPort) return port;
      final p = FakePeerPort();
      ports.add(p);
      return p;
    }),
    audioRouterProvider.overrideWithValue(FakeAudioRouter()),
    videoViewBuilderProvider.overrideWithValue(
      videoView ??
          (context, stream, {mirror = false}) =>
              Text('video:${stream?.id ?? '-'}'),
    ),
    wakelockProvider.overrideWithValue(FakeWakelock(this)),
    breakAlertsFactoryProvider.overrideWithValue((_) => alerts),
    breakHapticProvider.overrideWithValue(() async => haptics++),
    liveQuizHapticProvider.overrideWithValue((_) async => haptics++),
    pcmStreamSourceFactoryProvider.overrideWithValue(() => mic),
    lectureUploaderProvider.overrideWithValue(uploader),
    lectureConsentStoreProvider.overrideWithValue(consent),
    facePresenceDetectorFactoryProvider.overrideWithValue(() => faces),
    nowProvider.overrideWithValue(
      clock ?? () => now ?? classroomStart.subtract(const Duration(minutes: 5)),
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

/// Ghi lại các lần reo / hẹn / huỷ thông báo đồng hồ giải lao.
class FakeBreakAlerts implements BreakAlerts {
  final List<BreakPhase> rung = [];
  final List<List<BreakBoundary>> scheduled = [];
  int cancelled = 0;
  Set<BreakAlertIssue> missing = {};
  final List<BreakAlertIssue> fixed = [];

  @override
  Future<Set<BreakAlertIssue>> issues() async => {...missing};

  @override
  Future<void> fix(BreakAlertIssue issue) async {
    fixed.add(issue);
    missing.remove(issue);
  }

  @override
  Future<void> ringNow(BreakPhase next) async => rung.add(next);

  @override
  Future<void> schedule(List<BreakBoundary> boundaries) async =>
      scheduled.add(boundaries);

  @override
  Future<void> cancelAll() async => cancelled++;
}

/// PCM 16-bit "có tiếng" dài [bytes] byte (sóng vuông ±0,1 — trên ngưỡng im
/// lặng `lectureSilenceRms`).
Uint8List voicedPcm(int bytes) {
  final out = Uint8List(bytes);
  final data = ByteData.sublistView(out);
  for (var i = 0; i + 1 < bytes; i += 2) {
    data.setInt16(i, (i ~/ 2).isEven ? 3277 : -3277, Endian.little);
  }
  return out;
}

/// Micro giả: test đẩy PCM qua [push].
class FakePcmSource implements PcmStreamSource {
  StreamController<Uint8List>? _controller;
  int starts = 0;
  int stops = 0;

  /// Ném khi mở (máy không cho thu song song với cuộc gọi).
  bool failStart = false;

  bool get open => _controller != null;

  @override
  Future<Stream<Uint8List>> start() async {
    if (failStart) throw StateError('mic busy');
    starts++;
    return (_controller = StreamController<Uint8List>()).stream;
  }

  void push(Uint8List pcm) => _controller?.add(pcm);

  @override
  Future<void> stop() async {
    stops++;
    final c = _controller;
    _controller = null;
    unawaited(c?.close());
  }
}

/// Uploader giả: ghi lại khúc; [errors] ném lần lượt trước khi thành công.
class FakeLectureUploader implements LectureUploader {
  final List<Uint8List> uploads = [];
  final List<LectureUploadError> errors = [];
  int attempts = 0;

  @override
  Future<void> upload(String sessionId, Uint8List wav) async {
    attempts++;
    if (errors.isNotEmpty) throw errors.removeAt(0);
    uploads.add(wav);
  }
}

/// Mở menu "Công cụ lớp" của gia sư rồi chọn [item] (vd. "Ghi lời giảng").
Future<void> openClassTool(WidgetTester tester, String item) async {
  await tester.tap(find.byTooltip('Công cụ lớp'));
  await pumpFrames(tester);
  await tester.tap(find.text(item));
  await pumpFrames(tester);
}

/// Lưu xác nhận ghi lời giảng trong bộ nhớ.
class MemoryLectureConsent implements LectureConsentStore {
  final Set<String> ids = {};

  @override
  Future<bool> acknowledged(String sessionId) async => ids.contains(sessionId);

  @override
  Future<void> acknowledge(String sessionId) async => ids.add(sessionId);
}

/// Bộ tìm khuôn mặt giả: trả [visible] (`null` = kiểm hỏng).
class FakeFaceDetector implements FacePresenceDetector {
  bool? visible = true;
  int calls = 0;
  bool disposed = false;

  /// Nếu đặt: chờ completer này trước khi trả lời.
  Completer<void>? gate;

  @override
  Future<bool?> faceVisible(MediaTrackHandle camera) async {
    calls++;
    if (gate != null) await gate!.future;
    return visible;
  }

  @override
  Future<void> dispose() async => disposed = true;
}
