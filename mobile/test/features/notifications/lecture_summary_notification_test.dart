import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';

import '../../support/fixtures.dart';

void main() {
  test('LectureSummaryReady ⇒ mở danh sách ôn tập của trợ giảng', () {
    final n = NotificationDto.fromJson(
      notificationJson(
        type: 'LectureSummaryReady',
        data: const {'bookingId': 'b-1', 'sessionId': 's-1'},
      ),
    );
    expect(n.type, NotificationType.lectureSummaryReady);
    expect(notificationTarget(n, AppRole.student), '/tro-giang/on-tap');
    expect(refreshFor(n.type), isEmpty);
  });
}
