import 'classroom_harness.dart';

/// DTO nhắc treo máy (ADR 0030) như server gửi.
Map<String, Object?> attendanceWatchJson({
  int? camera,
  int? idle,
  bool appExit = false,
  int revision = 1,
}) => {
  'sessionId': 's-1',
  'enabled': camera != null || idle != null || appExit,
  'cameraMinutes': camera,
  'idleMinutes': idle,
  'appExit': appExit,
  'revision': revision,
};

Map<String, Object?> studentAttendanceJson(
  String userId, {
  String camera = 'ok',
  int cameraSeconds = 0,
  bool idle = false,
  int idleSeconds = 0,
  bool leftApp = false,
  int leftSeconds = 0,
  int ageSeconds = 0,
}) => {
  'sessionId': 's-1',
  'userId': userId,
  'camera': camera,
  'cameraSeconds': cameraSeconds,
  'idle': idle,
  'idleSeconds': idleSeconds,
  'leftApp': leftApp,
  'leftSeconds': leftSeconds,
  'ageSeconds': ageSeconds,
};

/// Server giả giữ ngưỡng và báo cáo cho `GetAttendance`/`SetAttendanceWatch`.
class FakeAttendanceServer {
  new(
    ClassroomHarness h, {
    Map<String, Object?>? watch,
    this.students = const [],
    this.participants = const [],
  }) : watch = watch ?? attendanceWatchJson(revision: 0) {
    h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) {
      switch (method) {
        case 'JoinSession':
          return {
            'participants': [
              for (final (id, name) in participants)
                {'userId': id, 'fullName': name},
            ],
          };
        case 'GetAttendance':
          return {'watch': this.watch, 'students': students};
        case 'SetAttendanceWatch':
          final r = args[1] as Map<Object?, Object?>;
          return this.watch = attendanceWatchJson(
            camera: r['cameraMinutes'] as int?,
            idle: r['idleMinutes'] as int?,
            appExit: r['appExit'] == true,
            revision: (this.watch['revision']! as int) + 1,
          );
      }
      return null;
    };
  }

  Map<String, Object?> watch;
  List<Map<String, Object?>> students;
  List<(String, String)> participants;
}
