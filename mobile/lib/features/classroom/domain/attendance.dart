import 'package:flutter/foundation.dart';

/// Giới hạn như backend (`SetAttendanceWatchCommandValidator`).
abstract final class AttendanceLimits {
  static const int minMinutes = 1;
  static const int maxMinutes = 60;

  /// Gợi ý khi gia sư mở bảng cài đặt lần đầu.
  static const int suggestedCameraMinutes = 15;
  static const int suggestedIdleMinutes = 10;
}

/// Ngưỡng nhắc treo máy của phòng (`AttendanceWatchDto`, ADR 0030).
/// `null` ở một mục = gia sư không theo dõi mục đó.
@immutable
class AttendanceWatch {
  const new({
    this.cameraMinutes,
    this.idleMinutes,
    this.appExit = false,
    this.revision = 0,
  });

  static const AttendanceWatch off = AttendanceWatch();

  /// Sai dạng ⇒ `null`.
  static AttendanceWatch? tryParse(Object? json) {
    if (json is! Map) return null;
    final enabled = json['enabled'];
    final revision = json['revision'];
    if (enabled is! bool || revision is! num) return null;
    final camera = json['cameraMinutes'];
    final idle = json['idleMinutes'];
    return AttendanceWatch(
      cameraMinutes: enabled && camera is num ? camera.toInt() : null,
      idleMinutes: enabled && idle is num ? idle.toInt() : null,
      appExit: enabled && json['appExit'] == true,
      revision: revision.toInt(),
    );
  }

  final int? cameraMinutes;
  final int? idleMinutes;

  /// Báo khi học viên chuyển sang app khác hoặc tắt màn hình.
  final bool appExit;

  /// Tăng mỗi lần gia sư đổi; gói đến trễ có số nhỏ hơn bị bỏ.
  final int revision;

  bool get enabled => cameraMinutes != null || idleMinutes != null || appExit;

  @override
  bool operator ==(Object other) =>
      other is AttendanceWatch &&
      other.cameraMinutes == cameraMinutes &&
      other.idleMinutes == idleMinutes &&
      other.appExit == appExit &&
      other.revision == revision;

  @override
  int get hashCode =>
      Object.hash(cameraMinutes, idleMinutes, appExit, revision);
}

/// Tình trạng camera do máy học viên tự nhận diện.
enum AttendanceCamera {
  /// Bình thường, hoặc chưa tới ngưỡng.
  ok,

  /// Camera bật nhưng không thấy khuôn mặt quá ngưỡng.
  away,

  /// Không thấy học viên quá ngưỡng và camera đang tắt.
  off,

  /// Máy không nhận diện được khuôn mặt: gia sư cần biết là không theo dõi
  /// được, thay vì tưởng là bình thường.
  unavailable;

  static AttendanceCamera? parse(Object? wire) {
    for (final v in values) {
      if (v.name == wire) return v;
    }
    return null;
  }
}

/// Gói `ReportAttendance` của học viên.
@immutable
class AttendanceReport {
  const new({
    this.camera = AttendanceCamera.ok,
    this.cameraSeconds = 0,
    this.idle = false,
    this.idleSeconds = 0,
    this.leftApp = false,
    this.leftSeconds = 0,
  });

  final AttendanceCamera camera;
  final int cameraSeconds;
  final bool idle;
  final int idleSeconds;

  /// App đang ở nền (học viên mở app khác hoặc tắt màn hình).
  final bool leftApp;
  final int leftSeconds;

  /// Cùng trạng thái (bỏ qua số giây): không cần báo lại ngay.
  bool sameState(AttendanceReport? other) =>
      other != null &&
      other.camera == camera &&
      other.idle == idle &&
      other.leftApp == leftApp;

  Map<String, Object> toJson() => {
    'camera': camera.name,
    'cameraSeconds': cameraSeconds,
    'idle': idle,
    'idleSeconds': idleSeconds,
    'leftApp': leftApp,
    'leftSeconds': leftSeconds,
  };
}

/// Báo cáo gần nhất của một học viên (`StudentAttendanceDto`, chỉ gia sư có).
@immutable
class StudentAttendance {
  const new({
    required this.userId,
    required this.report,
    required this.reportedAt,
  });

  /// [receivedAt]: giờ máy lúc nhận (server gửi "đã cũ bao lâu" nên không phụ
  /// thuộc đồng hồ hai máy). Sai dạng ⇒ `null`.
  static StudentAttendance? tryParse(
    Object? json, {
    required DateTime receivedAt,
  }) {
    if (json is! Map) return null;
    final userId = json['userId'];
    final camera = AttendanceCamera.parse(json['camera']);
    if (userId is! String || camera == null) return null;
    int seconds(String key) => switch (json[key]) {
      final num n when n > 0 => n.toInt(),
      _ => 0,
    };
    return StudentAttendance(
      userId: userId,
      report: AttendanceReport(
        camera: camera,
        cameraSeconds: seconds('cameraSeconds'),
        idle: json['idle'] == true,
        idleSeconds: seconds('idleSeconds'),
        leftApp: json['leftApp'] == true,
        leftSeconds: seconds('leftSeconds'),
      ),
      reportedAt: receivedAt.toUtc().subtract(
        Duration(seconds: seconds('ageSeconds')),
      ),
    );
  }

  /// Máy học viên nhắc lại mỗi phút; quá hai lần rưỡi là mất tín hiệu.
  static const Duration staleAfter = Duration(seconds: 150);

  final String userId;
  final AttendanceReport report;
  final DateTime reportedAt;

  bool get cameraAlert =>
      report.camera == AttendanceCamera.away ||
      report.camera == AttendanceCamera.off;

  /// Rời app ngắn hơn khoảng này (trả lời thông báo, lỡ tay) thì không làm
  /// phiền gia sư. Máy học viên báo ngay lúc rời; khoảng chờ tính ở máy gia sư
  /// vì hệ điều hành có thể dừng app ở nền trước khi kịp báo lần hai.
  static const Duration leftGrace = Duration(seconds: 10);

  /// Còn bao lâu nữa thì việc rời app thành cảnh báo; `null` nếu không rời.
  Duration? leftDueIn(DateTime now) {
    if (!report.leftApp) return null;
    final d = leftGrace - _leftFor(now);
    return d.isNegative ? Duration.zero : d;
  }

  bool leftAlertAt(DateTime now) => leftDueIn(now) == Duration.zero;

  /// Cần gia sư để ý.
  bool flaggedAt(DateTime now) =>
      cameraAlert || report.idle || leftAlertAt(now);

  /// Lâu không có báo cáo mới. Đã báo rời app thì im lặng là bình thường (app
  /// ở nền bị dừng), và quay lại là máy học viên báo ngay.
  bool staleAt(DateTime now) => !report.leftApp && _since(now) > staleAfter;

  Duration _leftFor(DateTime now) =>
      Duration(seconds: report.leftSeconds) + _since(now);

  /// Số phút đã rời app (0 = chưa tới một phút).
  int leftMinutesAt(DateTime now) => _leftFor(now).inMinutes;

  /// Số phút (tối thiểu 1) không thấy học viên trước camera, tính tới [now].
  int cameraMinutesAt(DateTime now) => _minutes(report.cameraSeconds, now);

  int idleMinutesAt(DateTime now) => _minutes(report.idleSeconds, now);

  Duration _since(DateTime now) {
    final d = now.toUtc().difference(reportedAt);
    return d.isNegative ? Duration.zero : d;
  }

  int _minutes(int seconds, DateTime now) {
    final m = (seconds + _since(now).inSeconds) ~/ 60;
    return m < 1 ? 1 : m;
  }
}

/// `AttendanceStateDto` của `GetAttendance`.
({AttendanceWatch watch, List<StudentAttendance> students})?
parseAttendanceState(Object? json, {required DateTime receivedAt}) {
  if (json is! Map) return null;
  final watch = AttendanceWatch.tryParse(json['watch']);
  if (watch == null) return null;
  final students = json['students'];
  return (
    watch: watch,
    students: [
      if (students is List)
        for (final s in students)
          ?StudentAttendance.tryParse(s, receivedAt: receivedAt),
    ],
  );
}
