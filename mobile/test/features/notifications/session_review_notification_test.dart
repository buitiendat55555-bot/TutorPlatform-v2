import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/push/push_registration.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';

/// Đợt 8 — thông báo bài ôn soạn nền: bấm (kể cả push khi app ở nền) mở đúng
/// màn bài ôn của buổi; màn tự nối tiếp kết quả hoặc lỗi để thử lại.
void main() {
  test('SessionReviewReady/Failed ⇒ /on-buoi-hoc/<buổi>', () {
    for (final type in ['SessionReviewReady', 'SessionReviewFailed']) {
      final n = notificationFromPush({'type': type, 'sessionId': 's-42'});
      expect(n.type, isNot(NotificationType.unknown));
      expect(notificationTarget(n, AppRole.student), '/on-buoi-hoc/s-42');
    }
  });

  test('thiếu sessionId ⇒ về mục ôn tập', () {
    final n = notificationFromPush({'type': 'SessionReviewReady'});
    expect(notificationTarget(n, AppRole.student), isNotNull);
    expect(notificationTarget(n, AppRole.student), isNot(contains('null')));
  });
}
