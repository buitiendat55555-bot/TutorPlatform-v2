import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';

import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Màn lớp học nhóm (Đợt 3): học viên xem lớp đang mở, đặt chỗ, vào lớp; gia
/// sư xem lớp của mình (danh sách học viên), mở lớp mới.
final _now = DateTime.utc(2030, 1, 7, 10);
final _start = DateTime.utc(2030, 1, 8, 12);

List<Override> get _clock => [nowProvider.overrideWithValue(() => _now)];

Map<String, Object?> _class({
  String id = 'g-1',
  String? myRole,
  int enrolled = 1,
  DateTime? start,
  List<String> students = const [],
}) {
  final s = start ?? _start;
  return {
    'id': id,
    'title': 'Ôn tập phương trình bậc hai',
    'description': 'Lớp nhỏ, làm bài cùng nhau',
    'subjectId': 'sub-1',
    'subjectName': 'Toán',
    'tutorProfileId': 't-1',
    'tutorName': 'Nguyễn Thị Hoa',
    'startsAt': s.toIso8601String(),
    'endsAt': s.add(const Duration(minutes: 60)).toIso8601String(),
    'capacity': 4,
    'enrolledCount': enrolled,
    'seatsLeft': 4 - enrolled,
    'pricePerStudent': 100000,
    'status': 'Open',
    'myRole': myRole,
    'students': [
      for (final n in students) {'userId': n, 'fullName': n},
    ],
  };
}

Map<String, Object?> _page(List<Map<String, Object?>> items) => {
  'items': items,
  'page': 1,
  'pageSize': 50,
  'totalCount': items.length,
  'totalPages': 1,
};

TestBackend _backend(String role) => TestBackend(refreshToken: 'rt', role: role)
  ..refreshHandler = ((o) => jsonBody(authJson(roles: [role])))
  ..on(
    'GET /api/catalog/subjects',
    (_) => jsonBody([
      {'id': 'sub-1', 'name': 'Toán', 'slug': 'toan'},
    ]),
  )
  ..on('GET /api/catalog/grade-levels', (_) => jsonBody(<Object?>[]));

void main() {
  testApp('học viên: thấy lớp đang mở, đặt chỗ ⇒ POST enroll, báo thành công', (
    tester,
  ) async {
    var mine = <Map<String, Object?>>[];
    final backend = _backend('Student')
      ..on('GET /api/group-classes', (_) => jsonBody(_page([_class()])))
      ..on('GET /api/group-classes/mine', (_) => jsonBody(mine))
      ..on('POST /api/group-classes/g-1/enroll', (_) {
        mine = [_class(myRole: 'Student', enrolled: 2)];
        return jsonBody(mine.single);
      });
    await pumpApp(
      tester,
      backend: backend,
      location: '/lop-nhom',
      extra: _clock,
    );

    expect(find.text('Ôn tập phương trình bậc hai'), findsOneWidget);
    expect(find.text('Còn 3/4 chỗ'), findsOneWidget);
    expect(find.textContaining('100.000'), findsOneWidget);
    expect(find.textContaining('Gia sư Nguyễn Thị Hoa'), findsOneWidget);
    // Chưa tới giờ: chưa có nút vào lớp.
    expect(find.text('Vào lớp'), findsNothing);

    await tester.tap(find.text('Đặt chỗ'));
    await tester.pumpAndSettle();
    expect(backend.api.count('/api/group-classes/g-1/enroll'), 1);
    expect(find.textContaining('Đã đặt chỗ'), findsOneWidget);

    await tester.tap(find.text('Lớp của tôi'));
    await tester.pumpAndSettle();
    expect(find.text('Huỷ chỗ'), findsOneWidget);
  });

  testApp('học viên: lớp sắp bắt đầu (≤ 15 phút) có nút Vào lớp', (
    tester,
  ) async {
    final backend = _backend('Student')
      ..on('GET /api/group-classes', (_) => jsonBody(_page(const [])))
      ..on(
        'GET /api/group-classes/mine',
        (_) => jsonBody([
          _class(
            myRole: 'Student',
            start: _now.add(const Duration(minutes: 10)),
          ),
        ]),
      );
    await pumpApp(
      tester,
      backend: backend,
      location: '/lop-nhom',
      extra: _clock,
    );
    expect(find.text('Chưa có lớp nhóm nào sắp diễn ra.'), findsOneWidget);
    await tester.tap(find.text('Lớp của tôi'));
    await tester.pumpAndSettle();
    expect(find.text('Vào lớp'), findsOneWidget);
  });

  testApp('gia sư: thấy học viên của lớp, mở lớp mới gửi đúng dữ liệu', (
    tester,
  ) async {
    Map<String, Object?>? created;
    final backend = _backend('Tutor')
      ..on(
        'GET /api/group-classes/mine',
        (_) => jsonBody([
          _class(
            myRole: 'Tutor',
            enrolled: 2,
            students: ['Trần Lan', 'Lê Minh'],
          ),
        ]),
      )
      ..on('POST /api/group-classes', (o) {
        created =
            (o.data is String ? jsonDecode(o.data as String) : o.data)
                as Map<String, Object?>;
        return jsonBody(_class(id: 'g-2', myRole: 'Tutor'), status: 201);
      });
    await pumpApp(
      tester,
      backend: backend,
      location: '/lop-nhom',
      extra: _clock,
    );

    expect(find.text('Học viên: Trần Lan, Lê Minh'), findsOneWidget);
    expect(find.text('Huỷ lớp'), findsOneWidget);
    expect(find.text('Đặt chỗ'), findsNothing);

    await tester.tap(find.text('Mở lớp'));
    await tester.pumpAndSettle();
    await tester.enterText(
      find.widgetWithText(TextField, 'Tên lớp'),
      'Luyện đề Toán',
    );
    await tester.tap(find.text('Môn học').last);
    await tester.pumpAndSettle();
    await tester.tap(find.text('Toán').last);
    await tester.pumpAndSettle();
    await tester.tap(find.text('Chọn ngày'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('9'));
    await tester.tap(find.text('OK'));
    await tester.pumpAndSettle();
    await tester.ensureVisible(find.text('3'));
    await tester.tap(find.text('3'));
    await tester.pumpAndSettle();
    final submit = find.widgetWithText(FilledButton, 'Mở lớp');
    await tester.ensureVisible(submit);
    await tester.tap(submit);
    await tester.pumpAndSettle();

    expect(created, isNotNull);
    expect(created!['title'], 'Luyện đề Toán');
    expect(created!['subjectId'], 'sub-1');
    expect(created!['capacity'], 3);
    expect(created!['durationMinutes'], 60);
    // 19:00 giờ VN ngày 9/1 = 12:00 UTC.
    expect(created!['startsAt'], '2030-01-09T12:00:00.000Z');
  });
}
