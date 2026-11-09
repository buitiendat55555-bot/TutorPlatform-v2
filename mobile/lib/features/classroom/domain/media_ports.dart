import 'dart:async';

enum MediaKind { audio, video }

/// Một track cục bộ/từ xa, bọc sau `abstract` để logic không phụ thuộc
/// `flutter_webrtc` (test dùng bản giả).
abstract class MediaTrackHandle {
  MediaKind get kind;
  bool get enabled;
  set enabled(bool value);
  Future<void> stop();

  /// Đổi camera trước/sau; `false` nếu không hỗ trợ.
  Future<bool> switchCamera();
}

abstract class MediaStreamHandle {
  String get id;
  List<MediaTrackHandle> get tracks;

  Future<void> stop();
}

extension MediaStreamHandleX on MediaStreamHandle {
  MediaTrackHandle? firstTrack(MediaKind kind) {
    for (final t in tracks) {
      if (t.kind == kind) return t;
    }
    return null;
  }

  bool get hasVideo => firstTrack(MediaKind.video) != null;
  bool get hasAudio => firstTrack(MediaKind.audio) != null;
}

/// Vì sao không có media.
enum MediaProblem {
  /// Hệ điều hành chưa cấp quyền.
  denied,

  /// Không có thiết bị / thiết bị bận / lỗi mở.
  missing,

  /// Mở media để ngỏ quá lâu; KHÔNG phải "bị từ chối" (kết quả muộn vẫn nhận
  /// được qua `onLate`).
  pending,
}

class LocalMedia {
  const new({this.stream, this.problem});

  final MediaStreamHandle? stream;
  final MediaProblem? problem;
}

/// Mở camera/micro; không ném lỗi, trả [LocalMedia] với `problem`.
abstract class LocalMediaSource {
  Future<LocalMedia> open({required bool video, required bool audio});
}

/// Mở media có thời hạn chờ: quá [timeout] thì trả `pending` (không chặn vào
/// lớp, không báo sai là bị từ chối); kết quả đến muộn đi qua [onLate] (bên
/// gọi tắt luồng nếu không dùng nữa; không truyền thì luồng muộn bị tắt).
Future<LocalMedia> openLocalMedia(
  LocalMediaSource source, {
  required bool video,
  required bool audio,
  Duration timeout = const Duration(seconds: 8),
  void Function(LocalMedia media)? onLate,
}) {
  final completer = Completer<LocalMedia>();
  var timedOut = false;
  final timer = Timer(timeout, () {
    timedOut = true;
    if (!completer.isCompleted) {
      completer.complete(const LocalMedia(problem: MediaProblem.pending));
    }
  });
  unawaited(
    source
        .open(video: video, audio: audio)
        .then((media) {
          timer.cancel();
          if (timedOut) {
            if (onLate != null) {
              onLate(media);
            } else {
              unawaited(media.stream?.stop());
            }
          } else if (!completer.isCompleted) {
            completer.complete(media);
          }
        })
        .catchError((Object _) {
          timer.cancel();
          if (!completer.isCompleted) {
            completer.complete(const LocalMedia(problem: MediaProblem.missing));
          }
        }),
  );
  return completer.future;
}
