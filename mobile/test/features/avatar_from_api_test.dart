import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/widgets/app_avatar.dart';
import 'package:tutorplatform/core/widgets/auth_avatar.dart';
import 'package:tutorplatform/core/widgets/sketch_avatar.dart';

import '../support/fake_http.dart';
import '../support/fixtures.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

const _avatar = '/api/users/u-2/avatar?v=3';

TestBackend _backend({
  String? avatarUrl,
  DateTime? nextAvailableAt,
}) => TestBackend(refreshToken: 'rt')
  ..refreshHandler = ((o) => jsonBody(authJson()))
  ..on(
    'GET /api/conversations',
    (_) =>
        jsonBody(paged([conversationJson(avatarUrl: avatarUrl)], pageSize: 50)),
  )
  ..on(
    'GET /api/conversations/c-1/messages',
    (_) => jsonBody(messagePageJson(const [])),
  )
  ..on('POST /api/conversations/c-1/read', (_) => jsonBody({}))
  ..on(
    'GET /api/bookings',
    (o) => jsonBody(
      paged(
        o.queryParameters['status'] == 'Confirmed'
            ? [bookingSummaryJson(avatarUrl: avatarUrl)]
            : const [],
      ),
    ),
  )
  ..on(
    'GET /api/bookings/b-1',
    (_) => jsonBody(
      bookingJson(status: 'Confirmed', tutorAvatarUrl: avatarUrl)
        ..['studentId'] = testUserId,
    ),
  )
  ..on(
    'GET /api/wallet',
    (_) => jsonBody({'available': 0.0, 'escrow': 0.0, 'withdrawalHold': 0.0}),
  )
  ..on(
    'GET /api/tutors/t-1',
    (_) => jsonBody(tutorDetailJson(nextAvailableAt: nextAvailableAt)),
  )
  ..on(
    'GET /api/tutors/t-1/reviews',
    (_) => jsonBody(paged(<Map<String, Object?>>[])),
  )
  ..on('GET /api/notifications', (_) => jsonBody(paged(const [])))
  ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 0}));

/// [AppAvatar] của [AuthAvatar] đầu tiên trong cây.
AppAvatar _avatarOf(WidgetTester tester) => tester.widget<AppAvatar>(
  find
      .descendant(
        of: find.byType(AuthAvatar).first,
        matching: find.byType(AppAvatar),
      )
      .first,
);

void main() {
  group('Hồ sơ gia sư: nextAvailableAt từ API', () {
    testApp('mở bằng liên kết (không extra) vẫn hiện giờ trống', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _backend(nextAvailableAt: DateTime.utc(2030, 11, 11, 1, 30)),
        location: '/gia-su/t-1',
        extra: [
          nowProvider.overrideWithValue(() => DateTime.utc(2030, 11, 10, 1)),
        ],
      );
      expect(find.text('Trống ngày mai 08:30'), findsOneWidget);
    });

    testApp('null ⇒ không hiện dòng giờ trống', (tester) async {
      await pumpApp(tester, backend: _backend(), location: '/gia-su/t-1');
      expect(find.textContaining('Trống'), findsNothing);
    });
  });

  group('Ảnh đại diện từ API (cần token)', () {
    testApp('danh sách hội thoại: ảnh thật kèm Bearer', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(avatarUrl: _avatar),
        location: '/tin-nhan',
      );
      final a = _avatarOf(tester);
      expect(a.imageUrl, _avatar);
      expect(a.headers?['Authorization'], startsWith('Bearer '));
    });

    testApp('không có avatarUrl ⇒ hình mặc định', (tester) async {
      await pumpApp(tester, backend: _backend(), location: '/tin-nhan');
      expect(_avatarOf(tester).imageUrl, isNull);
    });

    testApp('header chat dùng ảnh của người đối diện', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(avatarUrl: _avatar),
        location: '/tin-nhan/c-1',
      );
      final a = _avatarOf(tester);
      expect(a.imageUrl, _avatar);
      expect(a.size, 36);
    });

    testApp('thẻ lịch học dùng counterpartAvatarUrl', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(avatarUrl: _avatar),
        location: '/hoc-vien/lich-hoc',
        extra: [
          nowProvider.overrideWithValue(() => DateTime.utc(2030, 1, 6, 12)),
        ],
      );
      expect(_avatarOf(tester).imageUrl, _avatar);
    });

    testApp('chi tiết lịch (học viên) dùng tutorAvatarUrl', (tester) async {
      await pumpApp(
        tester,
        backend: _backend(avatarUrl: _avatar),
        location: '/bookings/b-1',
        extra: [
          nowProvider.overrideWithValue(() => DateTime.utc(2030, 1, 4, 12)),
        ],
      );
      expect(_avatarOf(tester).imageUrl, _avatar);
    });

    testApp('ảnh lỗi (HTTP lỗi) ⇒ rơi về hình mặc định, không ném', (
      tester,
    ) async {
      await pumpApp(
        tester,
        backend: _backend(avatarUrl: _avatar),
        location: '/tin-nhan',
      );
      await tester.runAsync(
        () => Future<void>.delayed(const Duration(milliseconds: 200)),
      );
      await tester.pump();
      // Đợt 12: ảnh lỗi rơi về chân dung vẽ tay trên ô vở (có tên) thay vì
      // icon người chung chung.
      expect(find.byType(SketchAvatar), findsWidgets);
      expect(tester.takeException(), isNull);
    });
  });
}
