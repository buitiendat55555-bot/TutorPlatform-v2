import 'package:fake_async/fake_async.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/domain/attendance.dart';
import 'package:tutorplatform/features/classroom/domain/attendance_monitor.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../../support/classroom_harness.dart';
import '../../support/fake_webrtc.dart';

/// Nhắc treo máy (ADR 0030): logic đếm giờ trên máy học viên, chạy bằng đồng
/// hồ giả.
class _Rig {
  new(this.async) {
    monitor = AttendanceMonitor(
      now: () => _start.add(async.elapsed),
      detector: faces,
      camera: () => camera,
      paused: () => paused,
      send: (r) async {
        attempts++;
        if (!online) return false;
        sent.add(r);
        return true;
      },
    );
  }

  static final _start = DateTime.utc(2030, 1, 7, 12);

  final FakeAsync async;
  final FakeFaceDetector faces = FakeFaceDetector();
  final List<AttendanceReport> sent = [];
  MediaTrackHandle? camera = FakeTrack(MediaKind.video);
  bool paused = false;
  bool online = true;
  int attempts = 0;
  late final AttendanceMonitor monitor;

  AttendanceReport get last => sent.last;

  void pass(Duration d) => async.elapse(d);
}

void _run(String name, void Function(_Rig r) body) => test(
  name,
  () => fakeAsync((async) {
    final r = _Rig(async);
    body(r);
    r.monitor.dispose();
    expect(async.periodicTimerCount, 0);
  }),
);

const _min = Duration(minutes: 1);

void main() {
  _run('chưa bật: không kiểm camera, không gửi gì', (r) {
    r.pass(_min * 30);
    expect(r.faces.calls, 0);
    expect(r.attempts, 0);
  });

  _run('camera: có mặt thì không báo; vắng quá ngưỡng thì nhắc trước 1 phút '
      'rồi báo, thấy lại là hết', (r) {
    r.monitor.apply(const AttendanceWatch(cameraMinutes: 15, revision: 1));
    r.pass(_min * 20);
    expect(r.sent.every((s) => s.camera == AttendanceCamera.ok), isTrue);
    expect(r.monitor.prompt, AttendancePrompt.none);

    r.faces.visible = false;
    r.pass(_min * 13);
    expect(r.monitor.prompt, AttendancePrompt.none);
    r.pass(_min + const Duration(seconds: 15));
    expect(r.monitor.prompt, AttendancePrompt.cameraAway);
    expect(r.last.camera, AttendanceCamera.ok, reason: 'nhắc trước, chưa báo');
    r.pass(_min);
    expect(r.last.camera, AttendanceCamera.away);
    expect(r.last.cameraSeconds, greaterThanOrEqualTo(15 * 60));

    // Chạm màn hình không thay được việc có mặt trước camera.
    r.monitor.activity();
    expect(r.monitor.prompt, AttendancePrompt.cameraAway);

    r.faces.visible = true;
    r.pass(const Duration(seconds: 15));
    expect(r.last.camera, AttendanceCamera.ok);
    expect(r.monitor.prompt, AttendancePrompt.none);
  });

  _run('một lần thấy mặt giữa chừng là đếm lại từ đầu', (r) {
    r.monitor.apply(const AttendanceWatch(cameraMinutes: 5, revision: 1));
    r.faces.visible = false;
    r.pass(_min * 4);
    r.faces.visible = true;
    r.pass(const Duration(seconds: 15));
    r.faces.visible = false;
    r.pass(_min * 4);
    expect(r.last.camera, AttendanceCamera.ok);
    r.pass(_min * 2);
    expect(r.last.camera, AttendanceCamera.away);
  });

  _run('tắt camera: báo "đang tắt", không gọi bộ nhận diện; bật/tắt nhanh '
      'không làm đếm lại', (r) {
    r.monitor.apply(const AttendanceWatch(cameraMinutes: 2, revision: 1));
    r.pass(const Duration(seconds: 1));
    final calls = r.faces.calls;
    final track = r.camera;
    r
      ..camera = null
      ..pass(_min);
    expect(r.faces.calls, calls);
    r
      ..faces.visible = false
      ..camera = track
      ..pass(const Duration(seconds: 15))
      ..camera = null
      ..pass(_min);
    expect(r.last.camera, AttendanceCamera.off);
    expect(r.monitor.prompt, AttendancePrompt.cameraOff);
  });

  _run('không nhận diện được 3 lần liền: báo "không theo dõi được" chứ không '
      'báo vắng mặt; hồi phục thì đếm lại', (r) {
    r.faces.visible = null;
    r.monitor.apply(const AttendanceWatch(cameraMinutes: 1, revision: 1));
    r.pass(_min * 10);
    expect(r.last.camera, AttendanceCamera.unavailable);
    expect(r.sent.any((s) => s.camera == AttendanceCamera.away), isFalse);
    expect(r.monitor.prompt, AttendancePrompt.none);

    r.faces.visible = false;
    r.pass(const Duration(seconds: 20));
    expect(r.last.camera, AttendanceCamera.ok);
    r.pass(_min);
    expect(r.last.camera, AttendanceCamera.away);
  });

  _run('thao tác: nhắc trước rồi báo; chạm là hết ngay', (r) {
    r.monitor.apply(const AttendanceWatch(idleMinutes: 10, revision: 1));
    r.pass(_min * 9 - const Duration(seconds: 5));
    expect(r.monitor.prompt, AttendancePrompt.none);
    r.pass(const Duration(seconds: 5));
    expect(r.monitor.prompt, AttendancePrompt.idle);
    expect(r.last.idle, isFalse);
    r.pass(_min);
    expect(r.last.idle, isTrue);
    expect(r.faces.calls, 0, reason: 'không theo dõi camera thì không chụp');

    r.monitor.activity();
    r.async.flushMicrotasks();
    expect(r.last.idle, isFalse);
    expect(r.monitor.prompt, AttendancePrompt.none);
  });

  _run('ngưỡng 1 phút: nhắc trước 30 giây', (r) {
    r.monitor.apply(const AttendanceWatch(idleMinutes: 1, revision: 1));
    r.pass(const Duration(seconds: 25));
    expect(r.monitor.prompt, AttendancePrompt.none);
    r.pass(const Duration(seconds: 5));
    expect(r.monitor.prompt, AttendancePrompt.idle);
  });

  _run('giải lao: không đếm, không nhắc; học lại thì đếm từ đầu', (r) {
    r.faces.visible = false;
    r.monitor.apply(
      const AttendanceWatch(cameraMinutes: 2, idleMinutes: 2, revision: 1),
    );
    r.pass(_min * 3);
    expect(r.last.idle, isTrue);
    r
      ..paused = true
      ..pass(_min * 10);
    expect(r.last.idle, isFalse);
    expect(r.last.camera, AttendanceCamera.ok);
    expect(r.monitor.prompt, AttendancePrompt.none);
    r
      ..paused = false
      ..pass(const Duration(seconds: 50));
    expect(r.monitor.prompt, AttendancePrompt.none);
    r.pass(_min * 2);
    expect(r.last.idle, isTrue);
  });

  _run('app ra nền: thôi chụp nhưng giờ vẫn chạy; mở lại app là thao tác', (r) {
    r.monitor.apply(
      const AttendanceWatch(cameraMinutes: 2, idleMinutes: 2, revision: 1),
    );
    r.pass(const Duration(seconds: 10));
    r.monitor.setForeground(foreground: false);
    r.async.flushMicrotasks();
    final calls = r.faces.calls;
    r.pass(_min * 3);
    expect(r.faces.calls, calls);
    expect(r.last.idle, isTrue);
    expect(r.last.camera, AttendanceCamera.away);
    r.monitor.setForeground(foreground: true);
    r.pass(const Duration(seconds: 5));
    expect(r.last.idle, isFalse);
    expect(r.last.camera, AttendanceCamera.ok);
  });

  _run('rời app: báo ngay lúc rời kể cả khi đang gửi dở, quay lại báo ngay; '
      'giải lao thì được rời', (r) {
    // Gói đầu còn đang gửi thì học viên rời app.
    r.monitor
      ..apply(const AttendanceWatch(appExit: true, revision: 1))
      ..setForeground(foreground: false);
    r.async.flushMicrotasks();
    expect(r.sent.map((s) => s.leftApp), [false, true]);
    expect(r.faces.calls, 0);
    r.pass(_min * 2);
    expect(r.last.leftSeconds, greaterThanOrEqualTo(60));
    r.monitor.setForeground(foreground: true);
    r.async.flushMicrotasks();
    expect(r.last.leftApp, isFalse);

    r
      ..paused = true
      ..monitor.setForeground(foreground: false)
      ..pass(_min * 5);
    expect(r.last.leftApp, isFalse);
    r
      ..paused = false
      ..pass(const Duration(seconds: 10));
    expect(r.last.leftApp, isTrue, reason: 'hết giờ nghỉ mà chưa quay lại');
    expect(r.last.leftSeconds, lessThan(15));
  });

  _run('không chọn mục rời app thì không báo rời app', (r) {
    r.monitor
      ..apply(const AttendanceWatch(idleMinutes: 5, revision: 1))
      ..setForeground(foreground: false);
    r.pass(_min);
    expect(r.sent.any((s) => s.leftApp), isFalse);
  });

  _run('nhắc lại mỗi phút khi không đổi; gửi hỏng thì thử lại; vào lại phòng '
      'thì báo ngay', (r) {
    r.monitor.apply(const AttendanceWatch(idleMinutes: 30, revision: 1));
    r.pass(_min * 5);
    expect(r.sent.length, inInclusiveRange(5, 6));

    r.online = false;
    final before = r.attempts;
    r.pass(_min * 2);
    expect(r.attempts, greaterThan(before + 5));
    r.online = true;
    final sent = r.sent.length;
    r.pass(AttendanceMonitor.tickEvery);
    expect(r.sent.length, sent + 1);

    r.monitor.resend();
    r.async.flushMicrotasks();
    expect(r.sent.length, sent + 2);
  });

  _run('đổi ngưỡng ⇒ đếm lại; cùng ngưỡng ⇒ giữ nguyên; tắt ⇒ dừng hẳn', (r) {
    const first = AttendanceWatch(idleMinutes: 3, revision: 1);
    r.monitor.apply(first);
    r.pass(_min * 2 + const Duration(seconds: 10));
    r.monitor.apply(const AttendanceWatch(idleMinutes: 3, revision: 1));
    expect(r.monitor.prompt, AttendancePrompt.idle);
    r.monitor.apply(const AttendanceWatch(idleMinutes: 3, revision: 2));
    expect(r.monitor.prompt, AttendancePrompt.none);
    r.pass(_min * 3);
    expect(r.last.idle, isTrue);

    r.monitor.apply(const AttendanceWatch(revision: 3));
    expect(r.monitor.prompt, AttendancePrompt.none);
    final attempts = r.attempts;
    r.pass(_min * 10);
    expect(r.attempts, attempts);
  });

  test('đọc DTO: tuổi báo cáo, mất tín hiệu, sai dạng', () {
    final at = DateTime.utc(2030, 1, 7, 12);
    final s = StudentAttendance.tryParse({
      'userId': 'lan',
      'camera': 'away',
      'cameraSeconds': 900,
      'idle': false,
      'idleSeconds': 3,
      'ageSeconds': 30,
    }, receivedAt: at)!;
    expect(s.flaggedAt(at), isTrue);
    expect(s.cameraMinutesAt(at), 15);
    expect(s.cameraMinutesAt(at.add(const Duration(seconds: 30))), 16);
    expect(s.staleAt(at.add(const Duration(seconds: 119))), isFalse);
    expect(s.staleAt(at.add(const Duration(seconds: 121))), isTrue);
    expect(
      StudentAttendance.tryParse({
        'userId': 'lan',
        'camera': 'x',
      }, receivedAt: at),
      isNull,
    );
    expect(AttendanceWatch.tryParse({'enabled': true}), isNull);
    final off = AttendanceWatch.tryParse({
      'enabled': false,
      'cameraMinutes': null,
      'idleMinutes': null,
      'revision': 4,
    })!;
    expect((off.enabled, off.revision), (false, 4));
  });
}
