// Bỏ qua lint thuần thẩm mỹ trong test (dễ đọc hơn khi viết rõ từng bước).
// ignore_for_file: prefer_const_literals_to_create_immutables
// ignore_for_file: avoid_redundant_argument_values

import 'dart:async';

import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/permissions/media_permissions.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/entry_window.dart';
import 'package:tutorplatform/features/classroom/domain/lobby_controller.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../../support/fake_webrtc.dart';

ClassroomSessionInfo info({
  required DateTime from,
  required DateTime until,
  bool now = false,
}) => ClassroomSessionInfo(
  sessionId: 's',
  bookingId: 'b',
  subjectName: 'Toán',
  startsAt: from.add(const Duration(minutes: 15)),
  endsAt: from.add(const Duration(hours: 1, minutes: 15)),
  myRole: 'Student',
  counterpartId: 'c',
  counterpartName: 'Cô Lan',
  iceServers: const [],
  canJoinFrom: from,
  canJoinUntil: until,
  canJoinNow: now,
);

void main() {
  group('cửa sổ vào lớp', () {
    final from = DateTime.utc(2026, 11, 10, 8);
    final until = DateTime.utc(2026, 11, 10, 10);

    test('trước canJoinFrom ⇒ waiting', () {
      expect(
        entryPhase(
          info(from: from, until: until),
          from.subtract(const Duration(minutes: 1)),
        ),
        EntryPhase.waiting,
      );
    });

    test('server cho vào (canJoinNow) ⇒ open', () {
      expect(
        entryPhase(info(from: from, until: until, now: true), from),
        EntryPhase.open,
      );
    });

    test('đồng hồ qua canJoinFrom nhưng server chưa xác nhận ⇒ vẫn open', () {
      expect(
        entryPhase(
          info(from: from, until: until),
          from.add(const Duration(seconds: 1)),
        ),
        EntryPhase.open,
      );
    });

    test('quá canJoinUntil ⇒ ended', () {
      expect(
        entryPhase(
          info(from: from, until: until, now: true),
          until.add(const Duration(seconds: 1)),
        ),
        EntryPhase.ended,
      );
    });

    test('đếm ngược', () {
      expect(
        formatCountdown(const Duration(minutes: 12, seconds: 30)),
        '12:30',
      );
      expect(
        formatCountdown(const Duration(hours: 1, minutes: 5, seconds: 9)),
        '1:05:09',
      );
      expect(formatCountdown(const Duration(milliseconds: 500)), '0:01');
      expect(formatCountdown(const Duration(seconds: -5)), '0:00');
    });

    test('phân tích JSON server (UTC, iceServers, vai trò)', () {
      final i = ClassroomSessionInfo.fromJson({
        'sessionId': 's',
        'bookingId': 'b',
        'subjectName': 'Toán',
        'startsAt': '2026-11-10T08:15:00Z',
        'endsAt': '2026-11-10T09:15:00Z',
        'myRole': 'Tutor',
        'counterpart': {'id': 'c', 'fullName': 'An'},
        'iceServers': [
          {
            'urls': ['stun:x'],
            'username': null,
            'credential': null,
          },
        ],
        'fallbackMeetingUrl': null,
        'canJoinFrom': '2026-11-10T08:00:00Z',
        'canJoinUntil': '2026-11-10T09:45:00Z',
        'canJoinNow': true,
      });
      expect(i.polite, isFalse);
      expect(i.iceServers.single.toConfig(), {
        'urls': ['stun:x'],
      });
      expect(i.canJoinFrom.isUtc, isTrue);
    });
  });

  group('luồng quyền camera/micro', () {
    late FakePermissionGateway gateway;
    late FakeMediaSource source;

    LobbyController make() => LobbyController(
      permissions: MediaPermissionService(gateway),
      source: source,
    );

    setUp(() {
      gateway = FakePermissionGateway();
      source = FakeMediaSource();
    });

    test('init chỉ kiểm tra, không bao giờ hỏi hệ điều hành', () async {
      final lobby = make();
      await lobby.init();
      expect(gateway.requests, 0);
      expect(lobby.needsPermission, isTrue);
      expect(lobby.hasMedia, isFalse);
      expect(source.calls, isEmpty);
      lobby.dispose();
    });

    test('đồng ý: xin quyền ⇒ mở camera + micro xem trước', () async {
      gateway
        ..cameraAfterRequest = PermissionResult.granted
        ..microphoneAfterRequest = PermissionResult.granted;
      final lobby = make();
      await lobby.init();
      await lobby.requestAccess();
      expect(gateway.requests, 2);
      expect(lobby.needsPermission, isFalse);
      expect(source.calls.last, (video: true, audio: true));
      expect(lobby.stream, isNotNull);
      expect(lobby.checking, isFalse);
      lobby.dispose();
      expect(source.opened.single.stopped, isTrue);
    });

    test('đã có quyền sẵn ⇒ init mở media ngay, không hỏi', () async {
      gateway
        ..camera = PermissionResult.granted
        ..microphone = PermissionResult.granted;
      final lobby = make();
      await lobby.init();
      expect(gateway.requests, 0);
      expect(lobby.hasMedia, isTrue);
      lobby.dispose();
    });

    test('chỉ cấp micro ⇒ vào với âm thanh, không có video', () async {
      gateway
        ..cameraAfterRequest = PermissionResult.denied
        ..microphoneAfterRequest = PermissionResult.granted;
      final lobby = make();
      await lobby.init();
      await lobby.requestAccess();
      expect(source.calls.last, (video: false, audio: true));
      expect(lobby.stream!.hasVideo, isFalse);
      expect(lobby.needsPermission, isTrue);
      expect(lobby.needsSettings, isFalse);
      lobby.dispose();
    });

    test(
      'từ chối vĩnh viễn ⇒ needsSettings, mở cài đặt, vẫn vào lớp không media',
      () async {
        gateway
          ..cameraAfterRequest = PermissionResult.permanentlyDenied
          ..microphoneAfterRequest = PermissionResult.permanentlyDenied;
        final lobby = make();
        await lobby.init();
        await lobby.requestAccess();
        expect(lobby.needsSettings, isTrue);
        expect(lobby.problem, MediaProblem.denied);
        expect(lobby.hasMedia, isFalse);
        expect(lobby.checking, isFalse);
        expect(lobby.takeMedia(), isNull);
        expect(await lobby.openSettings(), isTrue);
        expect(gateway.settingsOpened, 1);
        lobby.dispose();
      },
    );

    test('quyền đã bị từ chối vĩnh viễn không bị hỏi lại', () async {
      gateway
        ..camera = PermissionResult.permanentlyDenied
        ..microphone = PermissionResult.permanentlyDenied;
      final lobby = make();
      await lobby.init();
      await lobby.requestAccess();
      expect(gateway.requests, 0);
      lobby.dispose();
    });

    test('quay lại từ cài đặt đã cấp quyền ⇒ refresh mở media', () async {
      gateway
        ..camera = PermissionResult.permanentlyDenied
        ..microphone = PermissionResult.permanentlyDenied;
      final lobby = make();
      await lobby.init();
      expect(lobby.hasMedia, isFalse);
      gateway
        ..camera = PermissionResult.granted
        ..microphone = PermissionResult.granted;
      await lobby.refresh();
      expect(lobby.hasMedia, isTrue);
      expect(lobby.needsSettings, isFalse);
      lobby.dispose();
    });

    test('bật/tắt mic, cam, đổi camera, loa ngoài', () async {
      gateway
        ..camera = PermissionResult.granted
        ..microphone = PermissionResult.granted;
      final lobby = make();
      await lobby.init();
      final stream = source.opened.single;
      lobby.toggleMic();
      expect(stream.tracks[0].enabled, isFalse);
      expect(lobby.micOn, isFalse);
      lobby.toggleCamera();
      expect(stream.tracks[1].enabled, isFalse);
      expect(await lobby.switchCamera(), isTrue);
      lobby.toggleSpeaker();
      expect(lobby.speakerOn, isFalse);
      lobby.dispose();
    });

    test('takeMedia chuyển luồng cho phòng: sảnh đóng không tắt nó', () async {
      gateway
        ..camera = PermissionResult.granted
        ..microphone = PermissionResult.granted;
      final lobby = make();
      await lobby.init();
      final taken = lobby.takeMedia()! as FakeStream;
      lobby.dispose();
      expect(taken.stopped, isFalse);
    });

    test('thiết bị lỗi ⇒ missing, vẫn vào lớp được', () async {
      gateway
        ..camera = PermissionResult.granted
        ..microphone = PermissionResult.granted;
      source.failWith = MediaProblem.missing;
      final lobby = make();
      await lobby.init();
      expect(lobby.problem, MediaProblem.missing);
      expect(lobby.checking, isFalse);
      lobby.dispose();
    });
  });

  group('openLocalMedia (timeout cấp quyền)', () {
    test(
      'quá hạn ⇒ pending (không báo denied) và luồng đến muộn qua onLate',
      () {
        fakeAsync((async) {
          final source = FakeMediaSource()..gate = Completer<void>();
          LocalMedia? result;
          LocalMedia? late;
          unawaited(
            openLocalMedia(
              source,
              video: true,
              audio: true,
              timeout: const Duration(seconds: 8),
              onLate: (m) => late = m,
            ).then((m) => result = m),
          );
          async
            ..elapse(const Duration(seconds: 9))
            ..flushMicrotasks();
          expect(result?.problem, MediaProblem.pending);
          expect(late, isNull);
          source.gate!.complete();
          async.flushMicrotasks();
          expect(late?.stream, isNotNull);
        });
      },
    );

    test('không có onLate ⇒ luồng muộn bị tắt', () {
      fakeAsync((async) {
        final source = FakeMediaSource()..gate = Completer<void>();
        unawaited(
          openLocalMedia(
            source,
            video: true,
            audio: true,
            timeout: const Duration(seconds: 1),
          ),
        );
        async
          ..elapse(const Duration(seconds: 2))
          ..flushMicrotasks();
        source.gate!.complete();
        async.flushMicrotasks();
        expect(source.opened.single.stopped, isTrue);
      });
    });

    test('trả lời kịp ⇒ nhận luồng', () {
      fakeAsync((async) {
        final source = FakeMediaSource();
        LocalMedia? result;
        unawaited(
          openLocalMedia(
            source,
            video: true,
            audio: true,
          ).then((m) => result = m),
        );
        async.flushMicrotasks();
        expect(result?.stream, isNotNull);
      });
    });
  });
}
