import 'dart:convert';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/app/router.dart';
import 'package:tutorplatform/core/auth/app_role.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/realtime/hub_connection_facade.dart';
import 'package:tutorplatform/features/assignments/data/assignments_api.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/ai_failure.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/notifications/data/dto/notification.dart';
import 'package:tutorplatform/features/notifications/domain/notification_target.dart';
import 'package:tutorplatform/features/notifications/presentation/widgets/notification_tile.dart';
import 'package:tutorplatform/l10n/generated/app_strings_vi.dart';

import '../../support/fake_http.dart';
import '../../support/fixtures.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

/// Mốc "bây giờ" cố định: 10/01/2030 12:00 giờ VN.
final DateTime _now = DateTime.utc(2030, 1, 10, 5);
final _future = DateTime.utc(2030, 1, 12, 13); // 20:00 12/01 VN
final _past = DateTime.utc(2030, 1, 8, 13); // 20:00 08/01 VN

Map<String, Object?> _summary({
  String id = 'a-1',
  String title = 'Luyện tập phương trình bậc hai',
  String status = 'Open',
  DateTime? due,
  double? finalScore,
  double? aiScore,
  DateTime? submittedAt,
}) => {
  'id': id,
  'bookingId': 'b-1',
  'subjectName': 'Toán',
  'tutorName': 'Nguyễn Thị Hoa',
  'studentName': 'Nguyễn Minh Anh',
  'title': title,
  'dueAt': (due ?? _future).toIso8601String(),
  'status': status,
  'submittedAt': submittedAt?.toIso8601String(),
  'aiScore': aiScore,
  'finalScore': finalScore,
  'createdAt': '2030-01-05T10:00:00Z',
};

Map<String, Object?> _assignment({
  String status = 'Open',
  DateTime? due,
  bool asTutor = false,
  String? submission,
  double? aiScore,
  String? aiFeedback,
  Object? finalScore,
  String? tutorFeedback,
}) => {
  'id': 'a-1',
  'bookingId': 'b-1',
  'subjectName': 'Toán',
  'tutorId': asTutor ? testUserId : 't-1',
  'tutorName': 'Nguyễn Thị Hoa',
  'studentId': asTutor ? 's-9' : testUserId,
  'studentName': 'Nguyễn Minh Anh',
  'title': 'Luyện tập phương trình bậc hai',
  'instructions': 'Giải các phương trình ở trang 12 và nêu cách làm.',
  'dueAt': (due ?? _future).toIso8601String(),
  'maxScore': 10,
  'status': status,
  'submissionText': submission,
  'submittedAt': submission == null ? null : '2030-01-09T10:00:00Z',
  'aiScore': aiScore,
  'aiFeedback': aiFeedback,
  'aiGradedAt': aiScore == null ? null : '2030-01-09T11:00:00Z',
  'finalScore': finalScore,
  'tutorFeedback': tutorFeedback,
  'gradedAt': finalScore == null ? null : '2030-01-09T12:00:00Z',
  'createdAt': '2030-01-05T10:00:00Z',
};

class _Fake {
  new({
    this.tutor = false,
    this.items = const [],
    this.detail,
    this.listFails = false,
  });

  final bool tutor;
  List<Map<String, Object?>> items;
  Map<String, Object?>? detail;
  bool listFails;
  final requests = <RequestOptions>[];
  final Map<String, ResponseBody Function(RequestOptions)> overrides = {};

  List<RequestOptions> where(String method, String path) =>
      requests.where((r) => r.method == method && r.path == path).toList();

  TestBackend build({List<Map<String, Object?>>? notifications}) {
    final b = TestBackend(refreshToken: 'rt', role: tutor ? 'Tutor' : null)
      ..refreshHandler = ((o) =>
          jsonBody(authJson(roles: [if (tutor) 'Tutor' else 'Student'])))
      ..on('GET /api/assignments', (o) {
        requests.add(o);
        if (listFails) return problemBody(500, title: 'boom');
        final status = o.queryParameters['status'];
        final page = o.queryParameters['page'] as int;
        final all = status == null
            ? items
            : [
                for (final i in items)
                  if (i['status'] == status) i,
              ];
        const size = 10;
        final slice = all.skip((page - 1) * size).take(size).toList();
        return jsonBody(paged(slice, page: page, totalCount: all.length));
      })
      ..on(
        'GET /api/notifications',
        (_) => jsonBody(paged(notifications ?? const [], pageSize: 20)),
      )
      ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 0}))
      ..on('POST /api/notifications/n-9/read', (_) => jsonBody({}))
      ..on('GET /api/gamification/me', (_) => problemBody(500));
    for (final (method, path) in [
      ('GET', '/api/assignments/a-1'),
      ('PUT', '/api/assignments/a-1/submission'),
      ('POST', '/api/assignments/a-1/ai-grade'),
      ('POST', '/api/assignments/a-1/grade'),
      ('POST', '/api/bookings/b-1/assignments'),
    ]) {
      b.on('$method $path', (o) {
        requests.add(o);
        final custom = overrides['$method $path'];
        if (custom != null) return custom(o);
        if (path.endsWith('/assignments') && method == 'POST') {
          return jsonBody(_assignment(asTutor: true), status: 201);
        }
        return jsonBody(detail ?? _assignment(asTutor: tutor));
      });
    }
    return b;
  }
}

Map<String, Object?> _body(RequestOptions o) =>
    (o.data! as Map).cast<String, Object?>();

List<Override> get _clock => [nowProvider.overrideWithValue(() => _now)];

String _top(ProviderContainer c) => c
    .read(routerProvider)
    .routerDelegate
    .currentConfiguration
    .last
    .matchedLocation;

void main() {
  group('DTO và quy tắc', () {
    test('đọc đủ trường; điểm là số hoặc chuỗi; trạng thái lạ ⇒ unknown', () {
      final a = Assignment.fromJson({
        ..._assignment(status: 'Graded', finalScore: '8.5', aiScore: 7),
        'maxScore': '10.00',
      });
      expect(a.status, AssignmentStatus.graded);
      expect(a.finalScore, 8.5);
      expect(a.aiScore, 7);
      expect(a.max, 10);
      expect(a.dueAt.isUtc, isTrue);
      expect(
        AssignmentSummary.fromJson(_summary(status: 'Zzz')).status,
        AssignmentStatus.unknown,
      );
      expect(AssignmentSummary.fromJson(_summary()).finalScore, isNull);
    });

    test('điểm: phân tích, hợp lệ theo bước 0,5, định dạng kiểu Việt', () {
      expect(parseScoreInput('8,5'), 8.5);
      expect(parseScoreInput(' 8.5 '), 8.5);
      expect(parseScoreInput('abc').isNaN, isTrue);
      expect(parseScoreInput('').isNaN, isTrue);
      expect(isValidScore(8.5, 10), isTrue);
      expect(isValidScore(8.3, 10), isFalse);
      expect(isValidScore(10.5, 10), isFalse);
      expect(isValidScore(double.nan, 10), isFalse);
      expect(formatScore(8.5), '8,5');
      expect(formatScore(9), '9');
    });

    test('quá hạn, nộp được, AI chấm được, lịch nhận bài', () {
      final open = Assignment.fromJson(_assignment());
      final late = Assignment.fromJson(_assignment(due: _past));
      final sub = Assignment.fromJson(
        _assignment(status: 'Submitted', submission: 'x'),
      );
      expect(isOverdue(AssignmentStatus.open, _past, _now), isTrue);
      expect(isOverdue(AssignmentStatus.submitted, _past, _now), isFalse);
      expect(canSubmit(open, _now), isTrue);
      expect(canSubmit(late, _now), isFalse);
      expect(canAiGrade(open), isFalse);
      expect(canAiGrade(sub), isTrue);
      expect(canGrade(sub), isTrue);
      expect(bookingAcceptsAssignments(BookingStatus.pending), isTrue);
      expect(bookingAcceptsAssignments(BookingStatus.completed), isTrue);
      expect(bookingAcceptsAssignments(BookingStatus.rejected), isFalse);
      expect(bookingAcceptsAssignments(BookingStatus.awaitingPayment), isFalse);
      final left = timeLeftParts(_future, _now);
      expect((left.d, left.h, left.m), (2, 8, 0));
    });

    test('lỗi AI: ngoại tuyến, tắt, hết lượt, định dạng, lỗi khác', () {
      final l10n = AppStringsVi();
      AiFailure f(int status, String? code) =>
          aiFailure(AppException(status: status, code: code), l10n);
      expect(f(503, 'ai.unavailable').kind, AiFailureKind.offline);
      expect(f(503, 'ai.disabled').kind, AiFailureKind.offline);
      expect(f(503, null).kind, AiFailureKind.offline);
      expect(f(429, 'ai.quota_exceeded').kind, AiFailureKind.quota);
      expect(f(502, 'ai.invalid_output').kind, AiFailureKind.error);
      expect(f(500, null).kind, AiFailureKind.error);
    });
  });

  group('Repository', () {
    Future<ProviderContainer> container(_Fake fake) async {
      final c = ProviderContainer(overrides: fake.build().overrides);
      addTearDown(() async {
        await pumpEventQueue();
        c.dispose();
      });
      return c;
    }

    test(
      'giao: gửi dueAt UTC; nộp, AI chấm, chấm cuối đúng đường dẫn',
      () async {
        final fake = _Fake(tutor: true);
        final repo = (await container(fake)).read(assignmentRepositoryProvider);

        await repo.create(
          'b-1',
          title: 'T',
          instructions: 'I',
          dueAt: DateTime.utc(2030, 1, 12, 13),
        );
        expect(
          _body(fake.where('POST', '/api/bookings/b-1/assignments').single),
          {
            'title': 'T',
            'instructions': 'I',
            'dueAt': '2030-01-12T13:00:00.000Z',
          },
        );

        await repo.submit('a-1', text: 'bài');
        expect(
          _body(fake.where('PUT', '/api/assignments/a-1/submission').single),
          {'text': 'bài'},
        );

        await repo.aiGrade('a-1');
        expect(
          _body(fake.where('POST', '/api/assignments/a-1/ai-grade').single),
          isEmpty,
        );

        await repo.grade('a-1', score: 8.5, feedback: 'Tốt');
        expect(_body(fake.where('POST', '/api/assignments/a-1/grade').single), {
          'score': 8.5,
          'feedback': 'Tốt',
        });
      },
    );

    test(
      'danh sách: gửi status PascalCase + phân trang; lỗi ⇒ AppException',
      () async {
        final fake = _Fake(items: [_summary()]);
        final repo = (await container(fake)).read(assignmentRepositoryProvider);
        final page = await repo.list(
          status: AssignmentStatus.submitted,
          page: 1,
          pageSize: 10,
        );
        expect(page.items, isEmpty);
        expect(fake.where('GET', '/api/assignments').single.queryParameters, {
          'status': 'Submitted',
          'page': 1,
          'pageSize': 10,
        });
        await repo.list(page: 1, pageSize: 10);
        expect(
          fake
              .where('GET', '/api/assignments')
              .last
              .queryParameters
              .containsKey('status'),
          isFalse,
        );

        fake.listFails = true;
        await expectLater(
          repo.list(page: 1, pageSize: 10),
          throwsA(isA<AppException>()),
        );
      },
    );

    test('lỗi nghiệp vụ giữ mã (quá hạn)', () async {
      final fake = _Fake()
        ..overrides['PUT /api/assignments/a-1/submission'] = (_) =>
            problemBody(409, code: 'assignment.past_due');
      final repo = (await container(fake)).read(assignmentRepositoryProvider);
      await expectLater(
        repo.submit('a-1', text: 'x'),
        throwsA(
          isA<AppException>().having(
            (e) => e.code,
            'code',
            'assignment.past_due',
          ),
        ),
      );
    });
  });

  group('Danh sách (học viên)', () {
    testApp('hiện bài, trạng thái, nhãn Quá hạn, điểm; tiêu đề theo vai trò', (
      tester,
    ) async {
      final fake = _Fake(
        items: [
          _summary(title: 'Bài một'),
          _summary(id: 'a-2', title: 'Bài hai', due: _past),
          _summary(
            id: 'a-3',
            title: 'Bài ba',
            status: 'Graded',
            finalScore: 8.5,
            submittedAt: DateTime.utc(2030, 1, 9, 10),
          ),
          _summary(
            id: 'a-4',
            title: 'Bài bốn',
            status: 'Submitted',
            aiScore: 7,
            submittedAt: DateTime.utc(2030, 1, 9, 10),
          ),
        ],
      );
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap',
        extra: _clock,
      );
      expect(find.text('Bài tập'), findsOneWidget);
      expect(find.text('Bài một'), findsOneWidget);
      expect(find.text('Toán · Nguyễn Thị Hoa'), findsWidgets);
      expect(find.text('Hạn 20:00, 12/01/2030'), findsNWidgets(3));
      expect(find.text('Quá hạn'), findsOneWidget); // chỉ Bài hai
      expect(find.text('Điểm: 8,5'), findsOneWidget);
      expect(find.text('AI gợi ý: 7'), findsOneWidget);
    });

    testApp('chọn bộ lọc gửi status; rỗng theo bộ lọc', (tester) async {
      final fake = _Fake(items: [_summary()]);
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap',
        extra: _clock,
      );
      await _tap(tester, find.text('Chờ chấm'));
      await tester.pumpAndSettle();
      expect(
        fake.where('GET', '/api/assignments').last.queryParameters['status'],
        'Submitted',
      );
      expect(find.text('Không có bài nào đang chờ chấm'), findsOneWidget);
    });

    testApp('chưa có bài nào ⇒ trạng thái rỗng', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake().build(),
        location: '/bai-tap',
        extra: _clock,
      );
      expect(find.text('Chưa có bài tập nào'), findsOneWidget);
    });

    testApp('lỗi ⇒ Thử lại tải lại được', (tester) async {
      final fake = _Fake(items: [_summary()], listFails: true);
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap',
        extra: _clock,
      );
      expect(find.text('Thử lại'), findsOneWidget);
      fake.listFails = false;
      await _tap(tester, find.text('Thử lại'));
      await tester.pumpAndSettle();
      expect(find.text('Luyện tập phương trình bậc hai'), findsOneWidget);
    });

    testApp('cuộn tới cuối tải trang 2', (tester) async {
      final fake = _Fake(
        items: [
          for (var i = 1; i <= 12; i++)
            _summary(id: 'a-$i', title: 'Bài số $i'),
        ],
      );
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Bài số 12'),
        300,
        scrollable: find.byType(Scrollable).last,
      );
      expect(
        fake
            .where('GET', '/api/assignments')
            .map((r) => r.queryParameters['page']),
        [1, 2],
      );
    });

    testApp('chữ 1.3x: không tràn', (tester) async {
      tester.platformDispatcher.textScaleFactorTestValue = 1.3;
      addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      await pumpApp(
        tester,
        backend: _Fake(items: [_summary(due: _past)]).build(),
        location: '/bai-tap',
        extra: _clock,
      );
      expect(tester.takeException(), isNull);
    });
  });

  group('Chi tiết (học viên)', () {
    testApp('chưa nộp: đề, hạn, còn bao lâu; nộp rỗng báo lỗi', (tester) async {
      final fake = _Fake(detail: _assignment());
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      expect(find.text('Luyện tập phương trình bậc hai'), findsOneWidget);
      expect(find.text('Toán · gia sư Nguyễn Thị Hoa'), findsOneWidget);
      expect(
        find.text('Giải các phương trình ở trang 12 và nêu cách làm.'),
        findsOneWidget,
      );
      expect(find.text('20:00, 12/01/2030'), findsOneWidget);
      expect(find.text('Còn 2 ngày 8 giờ'), findsOneWidget);
      await tester.scrollUntilVisible(
        find.text('Nộp bài'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      await _tap(tester, find.text('Nộp bài'));
      await tester.pumpAndSettle();
      expect(find.text('Bạn chưa viết bài làm.'), findsOneWidget);
      expect(fake.where('PUT', '/api/assignments/a-1/submission'), isEmpty);
    });

    testApp('nộp bài: gửi text, báo thành công, chuyển sang Đã nộp', (
      tester,
    ) async {
      final fake = _Fake(detail: _assignment());
      fake.overrides['PUT /api/assignments/a-1/submission'] = (o) {
        fake.detail = _assignment(status: 'Submitted', submission: 'x = 2');
        return jsonBody(fake.detail);
      };
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.byType(TextField),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      await tester.enterText(find.byType(TextField), 'x = 2');
      await tester.pump();
      expect(find.text('5/8000 ký tự'), findsOneWidget);
      await _tap(tester, find.text('Nộp bài'));
      await tester.pumpAndSettle();
      expect(
        _body(fake.where('PUT', '/api/assignments/a-1/submission').single),
        {'text': 'x = 2'},
      );
      expect(
        find.text('Đã nộp bài. Gia sư sẽ nhận được thông báo.'),
        findsOneWidget,
      );
      expect(find.text('Nộp lại'), findsOneWidget);
    });

    testApp('nộp lỗi: giữ bản nháp và hiện lý do', (tester) async {
      final fake = _Fake(detail: _assignment());
      fake.overrides['PUT /api/assignments/a-1/submission'] = (_) =>
          problemBody(409, code: 'assignment.past_due');
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.byType(TextField),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      await tester.enterText(find.byType(TextField), 'bản nháp của tôi');
      await _tap(tester, find.text('Nộp bài'));
      await tester.pumpAndSettle();
      expect(find.text('Đã quá hạn nộp bài.'), findsOneWidget);
      expect(find.text('bản nháp của tôi'), findsOneWidget);
    });

    testApp('quá hạn: không còn ô nộp, có ghi chú', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake(detail: _assignment(due: _past)).build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      expect(
        find.text('Đã quá hạn nộp. Bạn không nộp hay sửa bài được nữa.'),
        findsOneWidget,
      );
      expect(find.text('Quá hạn'), findsOneWidget);
      await tester.scrollUntilVisible(
        find.text('Bạn chưa nộp bài này.'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.byType(TextField), findsNothing);
    });

    testApp('AI chấm thành công: điểm, nhận xét, nhãn chỉ tham khảo', (
      tester,
    ) async {
      final fake = _Fake(
        detail: _assignment(status: 'Submitted', submission: 'x = 2'),
      );
      fake.overrides['POST /api/assignments/a-1/ai-grade'] = (_) {
        fake.detail = _assignment(
          status: 'Submitted',
          submission: 'x = 2',
          aiScore: 7.5,
          aiFeedback: 'Đúng hướng, thiếu bước kiểm tra nghiệm.',
        );
        return jsonBody(fake.detail);
      };
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.widgetWithText(OutlinedButton, 'AI chấm sơ bộ'),
        200,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Chỉ tham khảo'), findsOneWidget);
      await _tap(tester, find.widgetWithText(OutlinedButton, 'AI chấm sơ bộ'));
      await tester.pumpAndSettle();
      expect(fake.where('POST', '/api/assignments/a-1/ai-grade'), hasLength(1));
      expect(find.text('7,5/10'), findsOneWidget);
      expect(
        find.text('Đúng hướng, thiếu bước kiểm tra nghiệm.'),
        findsOneWidget,
      );
      expect(find.text('Chấm lại bằng AI'), findsOneWidget);
    });

    for (final c in [
      (503, 'ai.unavailable', 'Trợ giảng AI đang ngoại tuyến'),
      (503, 'ai.disabled', 'AI đang tắt trên máy chủ này.'),
      (
        429,
        'ai.quota_exceeded',
        'Bạn đã dùng hết lượt AI hôm nay, lượt mới lúc 00:00.',
      ),
      (
        502,
        'ai.invalid_output',
        'AI trả kết quả chưa đúng định dạng. Bạn thử chấm lại nhé.',
      ),
    ]) {
      testApp('AI lỗi ${c.$2}: dải cảnh báo, phần khác vẫn dùng được', (
        tester,
      ) async {
        final fake = _Fake(
          detail: _assignment(status: 'Submitted', submission: 'x = 2'),
        );
        fake.overrides['POST /api/assignments/a-1/ai-grade'] = (_) =>
            problemBody(c.$1, code: c.$2);
        await pumpApp(
          tester,
          backend: fake.build(),
          location: '/bai-tap/a-1',
          extra: _clock,
        );
        await tester.scrollUntilVisible(
          find.widgetWithText(OutlinedButton, 'AI chấm sơ bộ'),
          200,
          scrollable: find.byType(Scrollable).first,
        );
        await _tap(
          tester,
          find.widgetWithText(OutlinedButton, 'AI chấm sơ bộ'),
        );
        await tester.pumpAndSettle();
        expect(find.textContaining(c.$3), findsOneWidget);
        // Bài làm và nút nộp lại vẫn nguyên.
        expect(find.text('Nộp lại'), findsOneWidget);
      });
    }

    testApp('đã chấm: điểm cuối + nhận xét; không còn ô nộp', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake(
          detail: _assignment(
            status: 'Graded',
            submission: 'x = 2',
            aiScore: 7,
            aiFeedback: 'ok',
            finalScore: 9,
            tutorFeedback: 'Em làm tốt lắm.',
          ),
        ).build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Em làm tốt lắm.'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('9/10'), findsOneWidget);
      expect(find.text('Nhận xét của gia sư'), findsOneWidget);
      expect(find.byType(TextField), findsNothing);
    });

    testApp('bài không tồn tại / không thuộc mình ⇒ Không tìm thấy', (
      tester,
    ) async {
      final fake = _Fake();
      fake.overrides['GET /api/assignments/a-1'] = (_) =>
          problemBody(404, code: 'assignment.not_found');
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      expect(find.text('Không tìm thấy bài tập'), findsOneWidget);
    });
  });

  group('Gia sư', () {
    testApp('danh sách: tiêu đề và tên học viên', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake(tutor: true, items: [_summary()]).build(),
        location: '/bai-tap',
        extra: _clock,
      );
      expect(find.text('Bài tập đã giao'), findsWidgets);
      expect(find.text('Toán · Nguyễn Minh Anh'), findsOneWidget);
    });

    testApp('chưa giao bài nào ⇒ rỗng + mở lịch dạy', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake(tutor: true).build(),
        location: '/bai-tap',
        extra: _clock,
      );
      expect(find.text('Bạn chưa giao bài tập nào'), findsOneWidget);
      expect(find.text('Mở lịch dạy'), findsOneWidget);
    });

    testApp('xem bài nộp, chấm điểm sai bước bị chặn, đúng thì gửi', (
      tester,
    ) async {
      final fake = _Fake(
        tutor: true,
        detail: _assignment(
          asTutor: true,
          status: 'Submitted',
          submission: 'x = 2 hoặc x = 3',
          aiScore: 7.5,
          aiFeedback: 'ok',
        ),
      );
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      expect(find.text('Toán · học viên Nguyễn Minh Anh'), findsOneWidget);
      expect(find.text('x = 2 hoặc x = 3'), findsOneWidget);
      await tester.scrollUntilVisible(
        find.text('Chốt điểm'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      final score = find.widgetWithText(TextField, 'Điểm');
      await tester.enterText(score, '8,3');
      await _tap(tester, find.text('Chốt điểm'));
      await tester.pumpAndSettle();
      expect(find.text('Điểm phải từ 0 đến 10, bước 0,5.'), findsOneWidget);
      expect(fake.where('POST', '/api/assignments/a-1/grade'), isEmpty);

      await _tap(tester, find.text('Dùng điểm AI gợi ý (7,5)'));
      await tester.pump();
      expect(find.text('7,5'), findsOneWidget);
      await tester.enterText(score, '8,5');
      await tester.enterText(
        find.widgetWithText(TextField, 'Nhận xét (không bắt buộc)'),
        'Làm tốt',
      );
      fake.overrides['POST /api/assignments/a-1/grade'] = (_) {
        fake.detail = _assignment(
          asTutor: true,
          status: 'Graded',
          submission: 'x = 2 hoặc x = 3',
          finalScore: 8.5,
          tutorFeedback: 'Làm tốt',
        );
        return jsonBody(fake.detail);
      };
      await _tap(tester, find.text('Chốt điểm'));
      await tester.pumpAndSettle();
      expect(_body(fake.where('POST', '/api/assignments/a-1/grade').single), {
        'score': 8.5,
        'feedback': 'Làm tốt',
      });
      expect(
        find.text('Đã chốt điểm và gửi nhận xét cho học viên.'),
        findsOneWidget,
      );
      expect(find.text('Chốt điểm'), findsNothing);
    });

    testApp('chấm lỗi đã chấm rồi ⇒ hiện lý do', (tester) async {
      final fake = _Fake(
        tutor: true,
        detail: _assignment(
          asTutor: true,
          status: 'Submitted',
          submission: 'x',
        ),
      );
      fake.overrides['POST /api/assignments/a-1/grade'] = (_) =>
          problemBody(409, code: 'assignment.already_graded');
      await pumpApp(
        tester,
        backend: fake.build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Chốt điểm'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      await tester.enterText(find.widgetWithText(TextField, 'Điểm'), '9');
      await _tap(tester, find.text('Chốt điểm'));
      await tester.pumpAndSettle();
      expect(find.text('Bài đã được gia sư chấm điểm cuối.'), findsOneWidget);
    });

    testApp('học viên chưa nộp: ghi chú, không có form chấm', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake(tutor: true, detail: _assignment(asTutor: true)).build(),
        location: '/bai-tap/a-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Chấm được khi học viên đã nộp bài.'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Học viên chưa nộp bài.'), findsOneWidget);
      expect(find.text('Chốt điểm'), findsNothing);
    });
  });

  group('Giao bài từ chi tiết lịch dạy', () {
    TestBackend tutorBooking(_Fake fake, {String status = 'Confirmed'}) =>
        fake.build()
          ..on(
            'GET /api/bookings/b-1',
            (_) => jsonBody(bookingJson(status: status)),
          )
          ..on('GET /api/config', (_) => problemBody(404));

    testApp('mở sheet, kiểm tra trường, giao bài (hạn đổi sang UTC)', (
      tester,
    ) async {
      final fake = _Fake(tutor: true, detail: _assignment(asTutor: true));
      await pumpApp(
        tester,
        backend: tutorBooking(fake),
        location: '/bookings/b-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Giao bài tập'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      await _tap(tester, find.text('Giao bài tập'));
      await tester.pumpAndSettle();
      expect(
        find.text('Bài giao cho Nguyễn Minh Anh, môn Toán. Thang điểm 10.'),
        findsOneWidget,
      );

      // Trống: báo đủ ba lỗi.
      await tester.ensureVisible(find.text('Giao bài'));
      await _tap(tester, find.text('Giao bài'));
      await tester.pumpAndSettle();
      expect(find.text('Nhập tên bài.'), findsOneWidget);
      expect(find.text('Nhập đề bài.'), findsOneWidget);
      expect(find.text('Chọn ngày và giờ hạn nộp.'), findsOneWidget);

      await tester.enterText(
        find.widgetWithText(TextField, 'Tên bài'),
        'Ôn tập chương 2',
      );
      await tester.enterText(
        find.widgetWithText(TextField, 'Đề bài và yêu cầu'),
        'Làm bài 1 đến 5.',
      );
      await _tap(tester, find.text('Chọn ngày'));
      await tester.pumpAndSettle();
      await _tap(tester, find.text('OK'));
      await tester.pumpAndSettle();
      await _tap(tester, find.text('Chọn giờ'));
      await tester.pumpAndSettle();
      await _tap(tester, find.text('OK'));
      await tester.pumpAndSettle();
      await tester.ensureVisible(find.text('Giao bài'));
      await _tap(tester, find.text('Giao bài'));
      await tester.pumpAndSettle();

      final body = _body(
        fake.where('POST', '/api/bookings/b-1/assignments').single,
      );
      expect(body['title'], 'Ôn tập chương 2');
      expect(body['instructions'], 'Làm bài 1 đến 5.');
      // Mặc định: ngày mai (11/01 VN) 20:00 VN = 13:00Z.
      expect(body['dueAt'], '2030-01-11T13:00:00.000Z');
      // Giao xong mở thẳng chi tiết bài.
      expect(find.text('Chi tiết bài tập'), findsOneWidget);
    });

    testApp('lịch đã huỷ/từ chối: không có nút giao bài', (tester) async {
      await pumpApp(
        tester,
        backend: tutorBooking(_Fake(tutor: true), status: 'Rejected'),
        location: '/bookings/b-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Xem bài đã giao'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Giao bài tập'), findsNothing);
      expect(
        find.text(
          'Chỉ giao được bài cho lịch đang chờ xác nhận, đã xác nhận hoặc '
          'đã hoàn thành.',
        ),
        findsOneWidget,
      );
    });

    testApp('học viên: chỉ có lối vào danh sách, không có nút giao', (
      tester,
    ) async {
      final backend = _Fake().build()
        ..on(
          'GET /api/bookings/b-1',
          (_) => jsonBody(
            bookingJson(status: 'Confirmed')..['studentId'] = testUserId,
          ),
        )
        ..on('GET /api/config', (_) => problemBody(404));
      final c = await pumpApp(
        tester,
        backend: backend,
        location: '/bookings/b-1',
        extra: _clock,
      );
      await tester.scrollUntilVisible(
        find.text('Xem bài tập'),
        300,
        scrollable: find.byType(Scrollable).first,
      );
      expect(find.text('Giao bài tập'), findsNothing);
      await _tap(tester, find.text('Xem bài tập'));
      await tester.pumpAndSettle();
      expect(_top(c), '/bai-tap');
    });
  });

  group('Lối vào từ tab Tài khoản', () {
    testApp('học viên: hàng Bài tập mở danh sách', (tester) async {
      final c = await pumpApp(
        tester,
        backend: _Fake(items: [_summary()]).build(),
        location: '/tai-khoan',
        extra: _clock,
      );
      await _tap(tester, find.text('Bài tập'));
      await tester.pumpAndSettle();
      expect(_top(c), '/bai-tap');
    });

    testApp('gia sư: hàng đổi tên thành Bài tập đã giao', (tester) async {
      await pumpApp(
        tester,
        backend: _Fake(tutor: true).build(),
        location: '/tai-khoan',
        extra: _clock,
      );
      expect(find.text('Bài tập đã giao'), findsOneWidget);
    });
  });

  group('Thông báo bài tập', () {
    NotificationDto dto(String type, {Map<String, Object?>? data}) =>
        NotificationDto.fromJson(
          notificationJson(
            type: type,
            data: data ?? const {'assignmentId': 'a-1', 'bookingId': 'b-1'},
          ),
        );

    test('đích điều hướng theo thông báo, làm mới đúng phần', () {
      for (final t in [
        'AssignmentAssigned',
        'AssignmentSubmitted',
        'AssignmentGraded',
      ]) {
        final n = dto(t);
        expect(n.data.assignmentId, 'a-1');
        for (final role in [AppRole.student, AppRole.tutor]) {
          expect(notificationTarget(n, role), '/bai-tap/a-1');
        }
        expect(refreshFor(n.type), contains(Refresh.assignments));
      }
      expect(
        notificationTarget(
          dto('AssignmentAssigned', data: const {}),
          AppRole.student,
        ),
        '/bai-tap',
      );
      expect(
        refreshFor(NotificationType.assignmentGraded),
        contains(Refresh.gamification),
      );
    });

    testApp('chạm mở đúng bài, có biểu tượng, làm mới khi có thông báo mới', (
      tester,
    ) async {
      final fake = _Fake(items: [_summary()], detail: _assignment());
      final backend = fake.build(
        notifications: [
          notificationJson(
            id: 'n-9',
            type: 'AssignmentAssigned',
            title: 'Bài tập mới từ gia sư',
            body: 'Luyện tập phương trình bậc hai',
            data: const {'assignmentId': 'a-1', 'bookingId': 'b-1'},
          ),
        ],
      );
      final c = await pumpApp(
        tester,
        backend: backend,
        location: '/thong-bao',
        extra: _clock,
      );
      expect(
        find.descendant(
          of: find.byType(NotificationTile),
          matching: find.byType(Icon),
        ),
        findsOneWidget,
      );
      await _tap(tester, find.text('Bài tập mới từ gia sư'));
      await tester.pumpAndSettle();
      expect(_top(c), '/bai-tap/a-1');
      expect(find.text('Chi tiết bài tập'), findsOneWidget);

      final before = fake.where('GET', '/api/assignments/a-1').length;
      backend.hubs.of(HubName.notifications).emit('NotificationReceived', [
        notificationJson(
          id: 'n-10',
          type: 'AssignmentSubmitted',
          title: 'Học viên đã nộp bài',
          data: const {'assignmentId': 'a-1', 'bookingId': 'b-1'},
        ),
      ]);
      await pumpFrames(tester);
      expect(fake.where('GET', '/api/assignments/a-1').length, before + 1);
    });
  });

  test('jsonEncode không đổi dueAt UTC', () {
    expect(
      jsonEncode({'dueAt': _future.toIso8601String()}),
      contains('2030-01-12T13:00:00.000Z'),
    );
  });
}

/// Chạm sau khi cuộn phần tử vào vùng nhìn thấy (ListView dựng lười).
Future<void> _tap(WidgetTester tester, Finder finder) async {
  await tester.ensureVisible(finder);
  await tester.pumpAndSettle();
  await tester.tap(finder);
}
