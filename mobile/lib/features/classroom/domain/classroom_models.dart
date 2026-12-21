import 'package:flutter/foundation.dart';

/// Máy chủ ICE (STUN/TURN) lấy từ `GET /api/classroom/sessions/{id}`.
@immutable
class IceServer {
  const new({required this.urls, this.username, this.credential});

  factory fromJson(Map<String, Object?> json) => IceServer(
    urls: ((json['urls'] as List?) ?? const []).whereType<String>().toList(),
    username: json['username'] as String?,
    credential: json['credential'] as String?,
  );

  final List<String> urls;
  final String? username;
  final String? credential;

  /// Dạng `RTCConfiguration.iceServers` của flutter_webrtc.
  Map<String, Object?> toConfig() => {
    'urls': urls,
    if (username != null) 'username': username,
    if (credential != null) 'credential': credential,
  };
}

/// `ClassroomSessionDto`: thông tin vào lớp một buổi.
@immutable
class ClassroomSessionInfo {
  const new({
    required this.sessionId,
    required this.bookingId,
    required this.subjectName,
    required this.startsAt,
    required this.endsAt,
    required this.myRole,
    required this.counterpartId,
    required this.counterpartName,
    required this.iceServers,
    required this.canJoinFrom,
    required this.canJoinUntil,
    required this.canJoinNow,
    this.fallbackMeetingUrl,
    this.isGroup = false,
    this.groupTitle,
    this.capacity = 1,
    this.members = const [],
  });

  factory fromJson(Map<String, Object?> json) {
    final counterpart = (json['counterpart']! as Map).cast<String, Object?>();
    return ClassroomSessionInfo(
      sessionId: json['sessionId']! as String,
      bookingId: json['bookingId']! as String,
      subjectName: json['subjectName']! as String,
      startsAt: DateTime.parse(json['startsAt']! as String).toUtc(),
      endsAt: DateTime.parse(json['endsAt']! as String).toUtc(),
      myRole: json['myRole']! as String,
      counterpartId: counterpart['id']! as String,
      counterpartName: counterpart['fullName']! as String,
      iceServers: ((json['iceServers'] as List?) ?? const [])
          .map((e) => IceServer.fromJson((e! as Map).cast<String, Object?>()))
          .toList(),
      fallbackMeetingUrl: json['fallbackMeetingUrl'] as String?,
      canJoinFrom: DateTime.parse(json['canJoinFrom']! as String).toUtc(),
      canJoinUntil: DateTime.parse(json['canJoinUntil']! as String).toUtc(),
      canJoinNow: json['canJoinNow'] as bool? ?? false,
      isGroup: json['isGroup'] as bool? ?? false,
      groupTitle: json['groupTitle'] as String?,
      capacity: (json['capacity'] as num?)?.toInt() ?? 1,
      members: ((json['members'] as List?) ?? const [])
          .whereType<Map<Object?, Object?>>()
          .map((m) => Participant.fromJson(m.cast<String, Object?>()))
          .toList(),
    );
  }

  final String sessionId;
  final String bookingId;
  final String subjectName;
  final DateTime startsAt;
  final DateTime endsAt;

  /// `Student` hoặc `Tutor`.
  final String myRole;
  final String counterpartId;
  final String counterpartName;
  final List<IceServer> iceServers;
  final String? fallbackMeetingUrl;
  final DateTime canJoinFrom;
  final DateTime canJoinUntil;
  final bool canJoinNow;

  /// Buổi học nhóm (Đợt 3): phòng WebRTC mesh, `bookingId` rỗng.
  final bool isGroup;
  final String? groupTitle;
  final int capacity;

  /// Gia sư + học viên đang giữ chỗ (lớp nhóm); buổi 1-1 có thể rỗng.
  final List<Participant> members;

  bool get isTutor => myRole == 'Tutor';

  /// Học viên nhường khi va chạm offer (perfect negotiation), gia sư không.
  bool get polite => myRole != 'Tutor';
}

/// Người trong phòng.
@immutable
class Participant {
  const new({required this.userId, required this.fullName});

  factory fromJson(Map<String, Object?> json) => Participant(
    userId: json['userId']! as String,
    fullName: (json['fullName'] as String?) ?? '',
  );

  final String userId;
  final String fullName;
}

/// Loại tín hiệu WebRTC (`SendSignal`/`SignalReceived`).
enum SignalType {
  offer,
  answer,
  ice,
  hangup,

  /// Đợt 15 (lớp nhóm): báo bật/tắt camera — `{"video": false}`. Track video
  /// đã tắt vẫn gửi khung đen nên bên nhận không tự biết được.
  media;

  static SignalType? parse(Object? value) {
    for (final t in values) {
      if (t.name == value) return t;
    }
    return null;
  }
}

/// Tín hiệu nhận từ đối phương.
@immutable
class SignalMessage {
  const new({required this.type, this.payload, this.fromUserId});

  final SignalType type;
  final Object? payload;

  /// Người gửi (lớp nhóm: mỗi người một phiên mesh).
  final String? fromUserId;
}

/// Lời mời khách vào lớp học thử bằng mã QR (Đợt 16, `GuestInviteDto`).
@immutable
class GuestInvite {
  const new({
    required this.code,
    required this.joinUrl,
    required this.expiresAt,
    required this.maxGuests,
    required this.guests,
    this.presentUrl,
  });

  factory fromJson(Map<String, Object?> json) => GuestInvite(
    code: json['code']! as String,
    joinUrl: (json['joinUrl'] ?? json['joinPath'])! as String,
    expiresAt: DateTime.parse(json['expiresAt']! as String).toUtc(),
    maxGuests: (json['maxGuests']! as num).toInt(),
    guests: [
      for (final g in (json['guests'] as List<Object?>?) ?? const <Object?>[])
        if (g is String) g,
    ],
    presentUrl: json['presentUrl'] as String?,
  );

  /// 6 chữ số.
  final String code;

  /// Link trong mã QR (`App:WebBaseUrl` + `/khach/{code}`).
  final String joinUrl;
  final DateTime expiresAt;
  final int maxGuests;

  /// Tên khách đã vào (theo thứ tự vào).
  final List<String> guests;

  /// Link màn trình chiếu kèm khoá máy chiếu (`…/trinh-chieu/{code}#k=…`, Đợt 19). Chỉ gia sư nhận được; server cũ
  /// không trả thì `null`.
  final String? presentUrl;
}
