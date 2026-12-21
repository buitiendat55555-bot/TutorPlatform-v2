@Tags(['screenshots'])
library;

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';

import '../support/classroom_harness.dart';
import '../support/fake_http.dart';
import '../support/fake_webrtc.dart';
import '../support/fonts.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Ảnh Đợt 3 — lớp học nhóm (390x844, sáng + tối): lưới video của gia sư với
/// 2 học viên (một người giơ tay), màn của học viên, danh sách lớp nhóm và
/// sheet mở lớp.
/// Chạy: flutter test --run-skipped --tags screenshots --update-goldens
///   test/screenshots/lop_nhom_screenshots_test.dart
const _out = '../../../docs/screenshots/lop-nhom';

Widget _video(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror = false,
}) => ColoredBox(
  color: Theme.of(context).colorScheme.primary
      .withValues(alpha: mirror ? 0.25 : 0.12),
);

final _listNow = DateTime.utc(2030, 1, 7, 10);

Map<String, Object?> _class(
  String id,
  String title, {
  String? myRole,
  int enrolled = 1,
  int hourVn = 19,
  int price = 100000,
}) {
  final start = DateTime.utc(2030, 1, 8, hourVn - 7);
  return {
    'id': id,
    'title': title,
    'description': 'Lớp nhỏ, cùng giải đề và hỏi đáp trực tiếp với gia sư.',
    'subjectId': 'sub-1',
    'subjectName': 'Toán',
    'tutorProfileId': 't-1',
    'tutorName': 'Nguyễn Thị Hoa',
    'startsAt': start.toIso8601String(),
    'endsAt': start.add(const Duration(minutes: 90)).toIso8601String(),
    'capacity': 4,
    'enrolledCount': enrolled,
    'seatsLeft': 4 - enrolled,
    'pricePerStudent': price,
    'status': 'Open',
    'myRole': myRole,
    'students': myRole == 'Tutor'
        ? [
            {'userId': 'lan', 'fullName': 'Trần Lan'},
            {'userId': 'minh', 'fullName': 'Lê Minh'},
          ]
        : <Object?>[],
  };
}

TestBackend _listBackend(String role) =>
    TestBackend(refreshToken: 'rt', role: role)
      ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
      ..on(
        'GET /api/catalog/subjects',
        (_) => jsonBody([
          {'id': 'sub-1', 'name': 'Toán', 'slug': 'toan'},
        ]),
      )
      ..on('GET /api/catalog/grade-levels', (_) => jsonBody(<Object?>[]))
      ..on(
        'GET /api/group-classes',
        (_) => jsonBody({
          'items': [
            _class('g-1', 'Ôn tập phương trình bậc hai'),
            _class(
              'g-2',
              'Luyện đề hình học lớp 10',
              enrolled: 4,
              hourVn: 20,
              price: 0,
            ),
          ],
          'page': 1,
          'pageSize': 50,
          'totalCount': 2,
          'totalPages': 1,
        }),
      )
      ..on(
        'GET /api/group-classes/mine',
        (_) => jsonBody([
          _class(
            'g-1',
            'Ôn tập phương trình bậc hai',
            myRole: role == 'Tutor' ? 'Tutor' : 'Student',
            enrolled: 2,
          ),
        ]),
      );

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) => expectLater(
      find.byType(MaterialApp),
      matchesGoldenFile('$_out/$name-$suffix.png'),
    );

    Future<ClassroomHarness> enterRoom(
      WidgetTester tester, {
      required String role,
    }) async {
      final h = ClassroomHarness(videoView: _video, role: role, group: true)
        ..multiPort = true;
      final tutorRole = role == 'Tutor';
      h.backend.hubs.onCreate = (hub) => hub.onInvoke = (method, args) =>
          method == 'JoinSession'
          ? {
              'sessionId': 's-1',
              'strokes': <Object?>[],
              'participants': [
                {'userId': classroomMeId, 'fullName': 'Nguyễn Minh Anh'},
                if (!tutorRole)
                  {'userId': 'peer-1', 'fullName': 'Nguyễn Thị Hoa'},
                {'userId': 'lan', 'fullName': 'Trần Lan'},
                {'userId': 'minh', 'fullName': 'Lê Minh'},
              ],
            }
          : null;
      await pumpApp(
        tester,
        backend: h.backend,
        location: '/phong-hoc/s-1',
        extra: h.overrides,
        brightness: brightness,
        settle: false,
      );
      await pumpFrames(tester);
      await tester.tap(find.text('Vào lớp'));
      await pumpFrames(tester, 10);
      // Lên hình với hai người đầu; người cuối chưa bật camera.
      for (final p in h.ports.take(2)) {
        p.onRemoteStream?.call(FakeStream(id: 'remote'));
      }
      await pumpFrames(tester);
      await tester.pump(const Duration(seconds: 6));
      await pumpFrames(tester);
      return h;
    }

    testApp('gia-su-luoi-video $suffix', (tester) async {
      final h = await enterRoom(tester, role: 'Tutor');
      h.hub
        ..emit('ReactionReceived', [
          {'sessionId': 's-1', 'fromUserId': 'lan', 'kind': 'raise_hand'},
        ])
        ..emit('ReactionReceived', [
          {'sessionId': 's-1', 'fromUserId': 'minh', 'kind': 'understood'},
        ]);
      await pumpFrames(tester);
      await shot('gia-su-luoi-video');
    });

    testApp('hoc-vien-luoi-video $suffix', (tester) async {
      await enterRoom(tester, role: 'Student');
      await shot('hoc-vien-luoi-video');
    });

    // Đợt 6: tắt camera ⇒ ô "Bạn" hiện chữ đầu của TÊN (Nguyễn Minh Anh ⇒ "A"),
    // trước đây là "B" (chữ đầu của nhãn "Bạn").
    testApp('hoc-vien-tat-camera $suffix', (tester) async {
      await enterRoom(tester, role: 'Student');
      await tester.tap(find.bySemanticsLabel('Tắt camera'));
      await pumpFrames(tester);
      await shot('hoc-vien-tat-camera');
    });

    final clock = <Override>[nowProvider.overrideWithValue(() => _listNow)];

    testApp('danh-sach-lop-nhom $suffix', (tester) async {
      await pumpApp(
        tester,
        backend: _listBackend('Student'),
        location: '/lop-nhom',
        extra: clock,
        brightness: brightness,
      );
      await shot('danh-sach-lop-nhom');
    });

    testApp('gia-su-mo-lop $suffix', (tester) async {
      await pumpApp(
        tester,
        backend: _listBackend('Tutor'),
        location: '/lop-nhom',
        extra: clock,
        brightness: brightness,
      );
      await shot('gia-su-lop-cua-toi');
      await tester.tap(find.text('Mở lớp'));
      await tester.pumpAndSettle();
      await shot('gia-su-mo-lop');
    });
  }
}
