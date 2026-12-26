// Provider family: kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter/services.dart';
import 'package:flutter/widgets.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/features/classroom/data/break_alerts_plugin.dart';
import 'package:tutorplatform/features/classroom/data/classroom_api.dart';
import 'package:tutorplatform/features/classroom/data/lecture_adapters.dart';
import 'package:tutorplatform/features/classroom/data/lecture_consent_store.dart';
import 'package:tutorplatform/features/classroom/data/live_quiz_port.dart';
import 'package:tutorplatform/features/classroom/data/mlkit_face_presence.dart';
import 'package:tutorplatform/features/classroom/data/webrtc_adapters.dart';
import 'package:tutorplatform/features/classroom/domain/attendance_monitor.dart';
import 'package:tutorplatform/features/classroom/domain/break_timer.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_models.dart';
import 'package:tutorplatform/features/classroom/domain/lecture_recorder.dart';
import 'package:tutorplatform/features/classroom/domain/live_quiz.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/classroom/domain/video_call_controller.dart';
import 'package:wakelock_plus/wakelock_plus.dart';

/// Thông tin vào lớp một buổi (IDOR: server trả 404 nếu không thuộc mình).
final classroomSessionProvider = FutureProvider.autoDispose
    .family<ClassroomSessionInfo, String>((ref, sessionId) {
      ref.watch(currentUserIdProvider);
      return ref.watch(classroomRepositoryProvider).session(sessionId);
    });

/// Nguồn camera/micro; test thay bằng bản giả.
final localMediaSourceProvider = Provider<LocalMediaSource>(
  (ref) => const WebRtcLocalMediaSource(),
);

final audioRouterProvider = Provider<AudioRouter>(
  (ref) => const WebRtcAudioRouter(),
);

/// Dựng kết nối WebRTC; test thay bằng bản giả.
final peerPortFactoryProvider = Provider<PeerPortFactory>(
  (ref) => WebRtcPeerConnectionPort.create,
);

/// Vẽ một luồng video (test thay bằng khung giữ chỗ vì không có WebRTC).
typedef VideoViewBuilder = Widget Function(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror,
});

final videoViewBuilderProvider = Provider<VideoViewBuilder>(
  (ref) =>
      (context, stream, {mirror = false}) =>
          WebRtcVideo(stream: stream, mirror: mirror),
);

/// Giữ màn hình sáng khi đang trong lớp.
abstract class ScreenWakelock {
  Future<void> enable();
  Future<void> disable();
}

class _PluginWakelock implements ScreenWakelock {
  const new();

  @override
  Future<void> enable() async {
    try {
      await WakelockPlus.enable();
    } on Object {
      // Nền tảng không hỗ trợ: bỏ qua.
    }
  }

  @override
  Future<void> disable() async {
    try {
      await WakelockPlus.disable();
    } on Object {
      // Bỏ qua.
    }
  }
}

final wakelockProvider = Provider<ScreenWakelock>(
  (ref) => const _PluginWakelock(),
);

/// Tạo bộ báo hiệu đồng hồ giải lao (thông báo cục bộ); test thay bằng giả.
final breakAlertsFactoryProvider =
    Provider<BreakAlerts Function(BreakAlertTexts Function() texts)>(
      (ref) => LocalNotificationBreakAlerts.new,
    );

/// Rung khi đổi pha đồng hồ giải lao; test thay bằng hàm rỗng.
final breakHapticProvider = Provider<HapticPulse>((ref) => breakHapticPulse);

/// Micro cho ghi lời giảng (Đợt 2); test thay bằng giả.
final pcmStreamSourceFactoryProvider = Provider<PcmStreamSource Function()>(
  (ref) => RecordPcmStreamSource.new,
);

/// Đọc lời giảng mẫu đóng gói (Đợt 10); `null` nếu bản build không kèm tệp.
final sampleLectureLoaderProvider = Provider<Future<Uint8List?> Function()>(
  (ref) => () async {
    try {
      final data = await rootBundle.load(sampleLectureAsset);
      return data.buffer.asUint8List(data.offsetInBytes, data.lengthInBytes);
    } on Object {
      return null;
    }
  },
);

/// Tải khúc lời giảng lên server; test thay bằng giả.
final lectureUploaderProvider = Provider<LectureUploader>(
  (ref) => DioLectureUploader(ref.watch(apiDioProvider)),
);

/// Ghi nhớ học viên đã xác nhận việc ghi lời giảng; test thay bằng bản nhớ.
final lectureConsentStoreProvider = Provider<LectureConsentStore>(
  (ref) => SecureLectureConsentStore(),
);

/// Rung của kiểm tra nhanh (Đợt 4); test thay bằng hàm rỗng.
final liveQuizHapticProvider =
    Provider<Future<void> Function(LiveQuizHaptic kind)>(
      (ref) => liveQuizHaptic,
    );

/// Tìm khuôn mặt trên máy học viên (nhắc treo máy, ADR 0030); test thay bằng
/// giả.
final facePresenceDetectorFactoryProvider =
    Provider<FacePresenceDetector Function()>(
      (ref) => MlKitFacePresenceDetector.new,
    );
