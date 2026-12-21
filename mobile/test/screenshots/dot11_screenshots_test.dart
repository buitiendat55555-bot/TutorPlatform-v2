@Tags(['screenshots'])
library;

import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_riverpod/misc.dart' show Override;
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/clock/now.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/flashcard_memory_store.dart';
import 'package:tutorplatform/features/ai/domain/spaced_repetition.dart';
import 'package:tutorplatform/features/classroom/domain/media_ports.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';

import '../features/ai/flashcard_srs_test.dart' show deckJson;
import '../support/classroom_harness.dart';
import '../support/fake_ai.dart';
import '../support/fake_http.dart';
import '../support/fake_webrtc.dart';
import '../support/fixtures.dart';
import '../support/focus_fixtures.dart';
import '../support/fonts.dart';
import '../support/homework_fixtures.dart';
import '../support/live_quiz_fixtures.dart';
import '../support/pump_app.dart';
import '../support/test_backend.dart';

/// Bộ ảnh golden Đợt 11 — các màn chính hội đồng xem, khung 360x800 (màn nhỏ),
/// sáng + tối, cùng dữ liệu giả để so "trước"/"sau" khi làm lại giao diện.
/// Ghi `docs/screenshots/dot-11/<stage>/<ten>-<sang|toi>.png`.
///
///   bash scripts/test.sh --run-skipped --tags screenshots --update-goldens \
///     --dart-define=SHOT_STAGE=truoc test/screenshots/dot11_screenshots_test.dart
/// Đợt 12 dùng lại bộ màn này: ảnh ghi vào `docs/screenshots/<SHOT_ROUND>/`
/// (mặc định `dot-12`; ảnh Đợt 11 giữ nguyên làm mốc "trước").
const _round = String.fromEnvironment('SHOT_ROUND', defaultValue: 'dot-12');
const _stage = String.fromEnvironment('SHOT_STAGE', defaultValue: 'sau');
const _out = '../../../docs/screenshots/$_round/$_stage';
const _size = Size(360, 800);

/// Soát chữ phóng to: `--dart-define=SHOT_TEXT_PCT=130` chạy cùng các màn với
/// cỡ chữ đó và chỉ bắt lỗi tràn (lỗi bố cục làm test đỏ), không so ảnh.
const int _textPct = int.fromEnvironment('SHOT_TEXT_PCT', defaultValue: 100);
const double _textScale = _textPct / 100;

// ---------------------------------------------------------------- dữ liệu --

/// Giờ cố định cho lịch học/ví/trang chủ (trước buổi 2 là 30 phút).
final _scheduleNow = DateTime.utc(2030, 1, 7, 11, 50);

/// Giờ cố định cho đặt lịch (thứ Hai 31/12/2029 00:00 giờ VN).
final _bookingNow = DateTime.utc(2029, 12, 30, 17);

Map<String, Object?> _session(
  int i, {
  required DateTime start,
  String status = 'Scheduled',
  String payout = 'Held',
  DateTime? releaseAfter,
}) => {
  'id': 'ss-$i',
  'startsAt': start.toIso8601String(),
  'endsAt': start.add(const Duration(minutes: 90)).toIso8601String(),
  'durationMinutes': 90,
  'amount': 375000.0,
  'status': status,
  'payoutStatus': payout,
  'releaseAfter': releaseAfter?.toIso8601String(),
  'completedAt': null,
  'completedAutomatically': false,
};

Map<String, Object?> _bookingDetail() {
  final week1 = DateTime.utc(2029, 12, 31, 12);
  return bookingJson(
      status: 'Confirmed',
      sessions: 3,
      createdAt: DateTime.utc(2029, 12, 20, 10),
    )
    ..['studentId'] = testUserId
    ..['totalAmount'] = 1125000.0
    ..['sessions'] = [
      _session(
        0,
        start: week1,
        status: 'Completed',
        payout: 'ReleasePending',
        releaseAfter: DateTime.utc(2030, 1, 8, 10),
      ),
      _session(1, start: week1.add(const Duration(days: 7))),
      _session(2, start: week1.add(const Duration(days: 14))),
    ];
}

/// Học viên đã đăng nhập: khám phá + tìm gia sư + đặt lịch + lịch học + ví +
/// trợ giảng AI (gộp từ explore/booking/bookings_wallet/ai screenshots).
/// `authed: false` ⇒ khách (không có refresh token).
TestBackend _student({bool authed = true}) {
  final tutors = [
    tutorSummaryJson(
      subjects: [
        tutorSubjectJson(),
        tutorSubjectJson(
          subjectId: 's-ly',
          subject: 'Vật lý',
          gradeId: 'g-thcs',
          grade: 'THCS',
        ),
      ],
    ),
    tutorSummaryJson(
      id: 't-2',
      name: 'Trần Quốc Bảo',
      hourlyRate: 180000,
      rating: 4.5,
      reviews: 5,
      mode: 'Online',
      area: null,
      subjects: [tutorSubjectJson(subjectId: 's-anh', subject: 'Tiếng Anh')],
    ),
    tutorSummaryJson(
      id: 't-3',
      name: 'Lê Thu Trang',
      hourlyRate: 320000,
      reviews: 0,
      mode: 'Offline',
      subjects: [
        tutorSubjectJson(
          subjectId: 's-van',
          subject: 'Ngữ văn',
          gradeId: 'g-thcs',
          grade: 'THCS',
        ),
      ],
    ),
  ];
  final b = aiBackend(
    conversations: [
      aiConversationJson(),
      aiConversationJson(id: 'c-2', title: 'Thì hiện tại hoàn thành'),
      aiConversationJson(id: 'c-3', title: 'Cân bằng phương trình hoá học'),
    ],
  );
  if (!authed) b.store.refreshToken = null;
  return b
    ..on(
      'GET /api/catalog/subjects',
      (_) => jsonBody([
        subjectJson('s-toan', 'Toán', 'toan'),
        subjectJson('s-ly', 'Vật lý', 'vat-ly'),
        subjectJson('s-anh', 'Tiếng Anh', 'tieng-anh'),
        subjectJson('s-van', 'Ngữ văn', 'ngu-van'),
      ]),
    )
    ..on(
      'GET /api/catalog/grade-levels',
      (_) => jsonBody([
        gradeJson('g-thcs', 'THCS', 'thcs', 2),
        gradeJson('g-thpt', 'THPT', 'thpt', 3),
      ]),
    )
    ..on('GET /api/tutors', (_) => jsonBody(paged(tutors, totalCount: 3)))
    ..on(
      'GET /api/tutors/t-1',
      (_) => jsonBody(
        tutorDetailJson(
          video: 'https://youtu.be/dQw4w9WgXcQ',
          availability: [
            {
              'dayOfWeek': 'Monday',
              'startTime': '17:00:00',
              'endTime': '21:30:00',
            },
            {
              'dayOfWeek': 'Wednesday',
              'startTime': '18:00:00',
              'endTime': '21:00:00',
            },
            {
              'dayOfWeek': 'Saturday',
              'startTime': '08:00:00',
              'endTime': '11:30:00',
            },
          ],
        ),
      ),
    )
    ..on(
      'GET /api/tutors/t-1/reviews',
      (_) => jsonBody(
        paged([
          reviewJson(1),
          reviewJson(2, comment: 'Cô giảng chậm, kiên nhẫn.'),
        ], pageSize: 5),
      ),
    )
    ..on(
      'GET /api/tutors/t-1/busy',
      (_) => jsonBody([
        {'startsAt': '2029-12-31T12:30:00Z', 'endsAt': '2029-12-31T13:30:00Z'},
      ]),
    )
    ..on('GET /api/bookings', (o) {
      final status = o.queryParameters['status'];
      return jsonBody(
        paged(switch (status) {
          'Confirmed' => [
            bookingSummaryJson(
              type: 'Recurring',
              sessions: 3,
              total: 1125000.0,
              next: DateTime.utc(2030, 1, 7, 12),
            ),
            bookingSummaryJson(
              id: 'b-2',
              counterpart: 'Trần Văn Nam',
              subject: 'Vật lý',
              mode: 'Offline',
              next: DateTime.utc(2030, 1, 10, 13),
            ),
            bookingSummaryJson(
              id: 'b-3',
              counterpart: 'Lê Thu Hà',
              subject: 'Tiếng Anh',
              next: DateTime.utc(2030, 1, 14, 11),
            ),
          ],
          'Completed' => [bookingSummaryJson(id: 'b-4', status: 'Completed')],
          _ => <Map<String, Object?>>[],
        }),
      );
    })
    ..on('GET /api/bookings/b-1', (_) => jsonBody(_bookingDetail()))
    ..on(
      'GET /api/wallet',
      (_) => jsonBody({
        'available': 1250000.0,
        'escrow': 750000.0,
        'withdrawalHold': 0.0,
      }),
    )
    ..on(
      'GET /api/wallet/transactions',
      (_) => jsonBody(
        paged([
          walletTxJson(
            id: '1',
            journalType: 'Release',
            account: 'Available',
            amount: 300000,
            balanceAfter: 1250000,
            description: 'Giải ngân buổi học Toán · THPT',
            createdAt: '2030-01-06T09:00:00Z',
          ),
          walletTxJson(
            id: '2',
            journalType: 'Refund',
            account: 'Available',
            amount: 375000,
            balanceAfter: 950000,
            description: 'Hoàn tiền huỷ lịch Vật lý',
            createdAt: '2030-01-04T09:00:00Z',
          ),
          walletTxJson(
            id: '3',
            journalType: 'WalletPayment',
            account: 'Available',
            amount: -750000,
            balanceAfter: 575000,
            description: 'Thanh toán lịch Toán (3 buổi)',
            createdAt: '2029-12-30T09:00:00Z',
          ),
        ]),
      ),
    )
    ..on('GET /api/ai/conversations/c-1', (_) => jsonBody(aiConversationJson()))
    ..on(
      'GET /api/ai/conversations/c-1/messages',
      (_) => jsonBody({
        'items': [
          aiMessageJson(
            id: 'm2',
            role: 'Assistant',
            content:
                'Hãy thử từ định nghĩa: đạo hàm là giới hạn của tỉ số '
                '(f(x+h) − f(x)) / h khi h tiến về 0 [1].\n\n'
                '- Viết f(x) = x² rồi thay vào tỉ số.\n'
                '- Rút gọn rồi cho h tiến về 0.',
            citations: [
              {
                'index': 1,
                'documentId': 'd-1',
                'chunkId': 'k-1',
                'title': 'dao-ham-co-ban.pdf',
                'page': 3,
              },
            ],
          ),
          aiMessageJson(
            id: 'm1',
            role: 'User',
            content: 'Tại sao đạo hàm của x² là 2x?',
          ),
        ],
        'nextBefore': null,
      }),
    );
}

/// Học viên ở bước thanh toán lịch chờ thanh toán (booking_screenshots).
TestBackend _studentPayment() => _student()
  ..on(
    'GET /api/bookings/b-1',
    (_) => jsonBody(
      bookingJson(
        createdAt: _bookingNow.subtract(
          const Duration(minutes: 3, seconds: 10),
        ),
      ),
    ),
  );

/// Gia sư (tutor_screenshots): trang tổng quan.
TestBackend _tutor() => TestBackend(refreshToken: 'rt', role: 'Tutor')
  ..refreshHandler = ((o) => jsonBody(authJson(roles: ['Tutor'])))
  ..on('GET /api/bookings', (o) {
    final status = o.queryParameters['status']! as String;
    return jsonBody(
      paged(switch (status) {
        'Pending' => [
          bookingSummaryJson(
            status: 'Pending',
            counterpart: 'Nguyễn Minh Anh',
            sessions: 4,
            total: 1500000,
            type: 'Recurring',
          ),
          bookingSummaryJson(
            id: 'b-3',
            status: 'Pending',
            counterpart: 'Phạm Quốc Huy',
            subject: 'Vật lý',
            next: DateTime.utc(2030, 1, 9, 13),
          ),
        ],
        'Confirmed' => [
          bookingSummaryJson(
            id: 'b-2',
            counterpart: 'Trần Văn Bình',
            next: DateTime.utc(2030, 1, 8, 13),
          ),
        ],
        _ => const <Map<String, Object?>>[],
      }),
    );
  })
  ..on('GET /api/ai/status', (_) => jsonBody(aiStatusJson()))
  ..on(
    'GET /api/ai/conversations',
    (_) => jsonBody(paged([aiConversationJson()])),
  )
  ..on(
    'GET /api/tutors/me/profile',
    (_) =>
        jsonBody({'id': 't-1', 'status': 'Approved', 'rejectionReason': null}),
  )
  ..on(
    'GET /api/wallet',
    (_) =>
        jsonBody({'available': 1250000, 'escrow': 375000, 'withdrawalHold': 0}),
  )
  ..on('GET /api/wallet/transactions', (_) => jsonBody(paged(const [])))
  ..on('GET /api/notifications/unread-count', (_) => jsonBody({'count': 2}));

// ---------------------------------------------------------------- lớp học --

Widget _video(
  BuildContext context,
  MediaStreamHandle? stream, {
  bool mirror = false,
}) => ColoredBox(
  color: Theme.of(context).colorScheme.primary
      .withValues(alpha: mirror ? 0.25 : 0.12),
);

final DateTime _classNow = classroomStart.subtract(const Duration(minutes: 5));

Map<String, Object?> _timer(DateTime startedAt) => {
  'sessionId': 's-1',
  'running': true,
  'studyMinutes': 25,
  'breakMinutes': 5,
  'startedAt': startedAt.toIso8601String(),
  'setByUserId': 'peer-1',
  'serverNow': _classNow.toIso8601String(),
};

Map<String, Object?> _reaction(String kind) => {
  'sessionId': 's-1',
  'fromUserId': 'peer-1',
  'kind': kind,
  'at': _classNow.toIso8601String(),
};

// ------------------------------------------------------------ bài ôn buổi --

const _reviewCards = [
  ('Công thức biệt thức Δ của ax² + bx + c = 0?', 'Δ = b² − 4ac.'),
  ('Δ < 0 thì phương trình có mấy nghiệm?', 'Vô nghiệm (trong tập số thực).'),
  ('Δ = 0 thì nghiệm kép bằng bao nhiêu?', 'x = −b / (2a).'),
  ('Hệ thức Vi-ét: x₁ + x₂ = ?', '−b / a.'),
];

Map<String, Object?> _review() => {
  'flashcards': {
    ...flashcardsJson(id: 'f-buoi'),
    'title': 'Thẻ: Phương trình bậc hai',
    'flashcards': {
      'cards': [
        for (final (front, back) in _reviewCards)
          {'front': front, 'back': back},
      ],
    },
  },
  'quiz': {
    ...quizJson(id: 'q-buoi'),
    'title': 'Quiz: Phương trình bậc hai',
    'quiz': {
      'questions': [
        {
          'question': 'Phương trình 2x² − 7x + 3 = 0 có Δ bằng bao nhiêu?',
          'options': ['25', '24', '49', '1'],
          'correctIndex': 0,
          'explanation': 'Δ = 49 − 24 = 25.',
        },
      ],
    },
  },
  'durationMs': 96400,
};

Map<String, Object?> _job() => {
  'id': 'j-1',
  'sessionId': 's-42',
  'step': 'Done',
  'queuePosition': 0,
  'review': _review(),
  'model': 'qwen2.5:7b-instruct',
  'createdAt': '2026-12-05T13:00:00Z',
  'updatedAt': '2026-12-05T13:00:00Z',
};

// ------------------------------------------------------------------- test --

void main() {
  setUpAll(loadAppFonts);

  for (final dark in [false, true]) {
    final suffix = dark ? 'toi' : 'sang';
    final brightness = dark ? Brightness.dark : Brightness.light;

    Future<void> shot(String name) async {
      if (_textScale != 1) return;
      await expectLater(
        find.byType(MaterialApp),
        matchesGoldenFile('$_out/$name-$suffix.png'),
      );
    }

    Future<void> open(
      WidgetTester tester,
      TestBackend backend,
      String location, {
      DateTime? now,
      List<Override> extra = const [],
      bool settle = true,
    }) {
      if (_textScale != 1) {
        tester.platformDispatcher.textScaleFactorTestValue = _textScale;
        addTearDown(tester.platformDispatcher.clearTextScaleFactorTestValue);
      }
      return pumpApp(
        tester,
        backend: backend,
        location: location,
        brightness: brightness,
        size: _size,
        settle: settle,
        extra: [
          nowProvider.overrideWithValue(() => now ?? _scheduleNow),
          paymentApiBaseProvider.overrideWithValue(
            Uri.parse('http://api.test'),
          ),
          ...extra,
        ],
      ).then((_) {});
    }

    // 01 -----------------------------------------------------------------
    testWidgets('01-khoi-dong $suffix', (tester) async {
      final pending = Completer<Never>();
      await pumpApp(
        tester,
        backend: TestBackend(refreshToken: 'rt')
          ..refreshHandler = (_) => pending.future,
        location: '/',
        brightness: brightness,
        size: _size,
        settle: false,
      );
      await tester.pump(const Duration(milliseconds: 300));
      await shot('01-khoi-dong');
    });

    // 02 – 04 ------------------------------------------------------------
    testApp('02-khach-trang-chu $suffix', (tester) async {
      await open(tester, _student(authed: false), '/');
      await shot('02-khach-trang-chu');
    });

    testApp('03-dang-nhap $suffix', (tester) async {
      await open(tester, TestBackend(), '/dang-nhap');
      await shot('03-dang-nhap');
    });

    testApp('04-dang-ky $suffix', (tester) async {
      await open(tester, TestBackend(), '/dang-ky');
      await shot('04-dang-ky');
    });

    // 05 – 06 ------------------------------------------------------------
    testApp('05-hoc-vien-trang-chu $suffix', (tester) async {
      await open(tester, _student(), '/');
      await shot('05-hoc-vien-trang-chu');
    });

    testApp('06-gia-su-trang-chu $suffix', (tester) async {
      await open(
        tester,
        _tutor(),
        '/gia-su-cua-toi',
        now: DateTime.utc(2030, 1, 6, 12),
      );
      await shot('06-gia-su-trang-chu');
    });

    // 07 – 08 ------------------------------------------------------------
    testApp('07-tim-gia-su $suffix', (tester) async {
      await open(tester, _student(), '/tim-gia-su');
      await shot('07-tim-gia-su');
    });

    testApp('08-ho-so-gia-su $suffix', (tester) async {
      await open(tester, _student(), '/gia-su/t-1');
      await shot('08-ho-so-gia-su');
    });

    // 09 – 11 ------------------------------------------------------------
    Future<void> toTimeStep(WidgetTester tester) async {
      await open(
        tester,
        _student(),
        '/dat-lich/t-1',
        now: _bookingNow,
        settle: false,
      );
      await tester.tap(find.text('Toán'));
      await tester.tap(find.text('Học online'));
      await pumpFrames(tester, 2);
      await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
      await pumpFrames(tester);
      await tester.tap(find.text('18:00'));
      await pumpFrames(tester, 2);
    }

    testApp('09-dat-lich-chon-gio $suffix', (tester) async {
      await toTimeStep(tester);
      await shot('09-dat-lich-chon-gio');
    });

    testApp('10-dat-lich-xem-lai $suffix', (tester) async {
      await toTimeStep(tester);
      await tester.tap(find.widgetWithText(FilledButton, 'Tiếp tục'));
      await pumpFrames(tester);
      await shot('10-dat-lich-xem-lai');
    });

    testApp('11-thanh-toan $suffix', (tester) async {
      await open(
        tester,
        _studentPayment(),
        '/bookings/b-1/thanh-toan',
        now: _bookingNow,
        settle: false,
      );
      await shot('11-thanh-toan');
    });

    // 12 -----------------------------------------------------------------
    testApp('12-lich-hoc $suffix', (tester) async {
      await open(tester, _student(), '/hoc-vien/lich-hoc');
      await shot('12-lich-hoc');
    });

    // 13 – 18: phòng học ---------------------------------------------------
    Future<ClassroomHarness> room(
      WidgetTester tester, {
      String role = 'Student',
      bool join = true,
      bool group = false,
      // Đợt 12: số ô người khác có hình (còn lại tắt camera ⇒ ô trang vở).
      int remoteVideo = 2,
    }) async {
      final h = ClassroomHarness(videoView: _video, role: role, group: group);
      if (group) {
        h.multiPort = true;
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
      }
      await pumpApp(
        tester,
        backend: h.backend,
        location: '/phong-hoc/s-1',
        extra: h.overrides,
        brightness: brightness,
        size: _size,
        settle: false,
      );
      await pumpFrames(tester);
      if (!join) return h;
      await tester.tap(find.text('Vào lớp'));
      await pumpFrames(tester, 10);
      if (group) {
        for (final (i, p) in h.ports.take(2).indexed) {
          p.onRemoteStream?.call(
            FakeStream(id: 'remote', video: i < remoteVideo),
          );
        }
      } else {
        h.hub.emit('PeerJoined', [
          {
            'sessionId': 's-1',
            'userId': 'peer-1',
            'fullName': 'Nguyễn Thị Hoa',
          },
        ]);
        await pumpFrames(tester, 10);
        h.port.onRemoteStream!(
          FakeStream(id: 'remote', video: remoteVideo > 0),
        );
      }
      await pumpFrames(tester);
      await tester.pump(const Duration(seconds: 6));
      await pumpFrames(tester);
      return h;
    }

    testApp('13-phong-hoc-sanh $suffix', (tester) async {
      await room(tester, join: false);
      await shot('13-phong-hoc-sanh');
    });

    testApp('14-phong-hoc-video $suffix', (tester) async {
      await room(tester);
      await shot('14-phong-hoc-video');
    });

    // 14b (Đợt 12): gia sư chưa bật camera ⇒ ô trang vở + chân dung vẽ tay.
    testApp('14b-phong-hoc-chua-co-hinh $suffix', (tester) async {
      await room(tester, remoteVideo: 0);
      await shot('14b-phong-hoc-chua-co-hinh');
    });

    testApp('15-phong-hoc-dong-ho-phan-hoi $suffix', (tester) async {
      final h = await room(tester);
      h.hub.emit('BreakTimerChanged', [
        _timer(_classNow.subtract(const Duration(minutes: 7, seconds: 18))),
      ]);
      await pumpFrames(tester);
      await tester.tap(find.bySemanticsLabel('Giơ tay'));
      await pumpFrames(tester);
      await shot('15-phong-hoc-dong-ho-phan-hoi');
    });

    testApp('15b-phong-hoc-giai-lao $suffix', (tester) async {
      final h = await room(tester);
      h.hub.emit('BreakTimerChanged', [
        _timer(_classNow.subtract(const Duration(minutes: 26, seconds: 40))),
      ]);
      await pumpFrames(tester);
      await shot('15b-phong-hoc-giai-lao');
    });

    testApp('16-phong-hoc-loi-giang $suffix', (tester) async {
      final h = await room(tester, role: 'Tutor');
      await openClassTool(tester, 'Ghi lời giảng');
      await pumpFrames(tester);
      // Đợt 12: khung lời giảng trực tiếp có câu đã chép.
      for (final (i, text) in const [
        'Hôm nay mình ôn phương trình bậc hai ax² + bx + c = 0.',
        'Bước đầu tiên là tính Δ = b² − 4ac.',
        'Nếu Δ > 0 thì phương trình có hai nghiệm phân biệt.',
      ].indexed) {
        h.hub.emit('LectureSegmentAdded', [
          {
            'id': 'seg-$i',
            'sessionId': 's-1',
            'startedAt': '2030-01-07T12:00:00Z',
            'endedAt': '2030-01-07T12:00:15Z',
            'text': text,
          },
        ]);
      }
      await pumpFrames(tester);
      h.hub.emit('ReactionReceived', [_reaction('slow_down')]);
      await pumpFrames(tester, 3);
      await shot('16-phong-hoc-loi-giang');
      await pumpFrames(tester, 25);
    });

    testApp('17-kiem-tra-nhanh $suffix', (tester) async {
      final h = await room(tester, group: true);
      h.hub.onInvoke = (method, args) => method == 'AnswerLiveQuiz'
          ? {'correct': true, 'points': 137, 'totalScore': 137}
          : null;
      h.hub.emit('LiveQuizStarted', [
        liveQuizJson(startIn: const Duration(seconds: -6)),
      ]);
      await pumpFrames(tester, 2);
      await tester.tap(find.bySemanticsLabel(RegExp('^Đáp án B')));
      await pumpFrames(tester, 3);
      await shot('17-kiem-tra-nhanh');
    });

    testApp('18-lop-nhom-luoi-video $suffix', (tester) async {
      final h = await room(tester, role: 'Tutor', group: true, remoteVideo: 1);
      h.hub
        ..emit('ReactionReceived', [
          {'sessionId': 's-1', 'fromUserId': 'lan', 'kind': 'raise_hand'},
        ])
        ..emit('ReactionReceived', [
          {'sessionId': 's-1', 'fromUserId': 'minh', 'kind': 'understood'},
        ]);
      await pumpFrames(tester);
      // Đợt 12: chụp khi bong bóng cảm xúc (1,8 s) đã tan — trạng thái ổn
      // định: mức hiểu bài + dải giơ tay vẫn còn.
      await tester.pump(const Duration(seconds: 2));
      await pumpFrames(tester);
      await shot('18-lop-nhom-luoi-video');
    });

    // 19 – 20 ------------------------------------------------------------
    testApp('19-tro-giang-danh-sach $suffix', (tester) async {
      await open(tester, _student(), '/tro-giang');
      await shot('19-tro-giang-danh-sach');
    });

    testApp('20-tro-giang-hoi-thoai $suffix', (tester) async {
      await open(
        tester,
        _student(),
        '/tro-giang/c-1',
        extra: [aiChatRepositoryProvider.overrideWithValue(FakeAiChat())],
      );
      await shot('20-tro-giang-hoi-thoai');
    });

    // 21 -----------------------------------------------------------------
    testApp('21-chup-bai-goi-y $suffix', (tester) async {
      final picker = FakeHomeworkPicker(homeworkSampleImage());
      await open(
        tester,
        homeworkBackend(),
        '/tro-giang/chup-bai',
        extra: homeworkOverrides(picker),
      );
      await tester.tap(find.text('Chụp ảnh đề bài'));
      await tester.pumpAndSettle();
      await tester.runAsync(
        () => precacheImage(
          MemoryImage(picker.bytes!),
          tester.element(find.byType(Scaffold).last),
        ),
      );
      await tester.pumpAndSettle();
      await tester.tap(find.text('Xin gợi ý từng bước'));
      await tester.pumpAndSettle();
      await tester.tap(find.text('Gợi ý tiếp (2/4)'));
      await tester.pumpAndSettle();
      await shot('21-chup-bai-goi-y');
    });

    // 22a (Đợt 12): màn đầu — XP hôm nay, chuỗi ngày, khu vườn trên trang vở.
    testApp('22a-tap-trung-vuon $suffix', (tester) async {
      final r = FocusRig(
        repository: FakeFocusRepository(
          garden: sampleGarden(),
          completedToday: 2,
          xpLeft: 2,
        ),
      );
      r.repository
        ..totalMinutes = 125
        ..totalXp = 75
        ..xpToday = 30
        ..streakDays = 4;
      await open(tester, aiBackend(), '/tap-trung', extra: r.overrides);
      await shot('22a-tap-trung-vuon');
    });

    // 22 -----------------------------------------------------------------
    testApp('22-tap-trung $suffix', (tester) async {
      final r = FocusRig(
        repository: FakeFocusRepository(
          garden: sampleGarden(),
          completedToday: 2,
          xpLeft: 2,
        ),
      );
      r.repository
        ..totalMinutes = 125
        ..totalXp = 75;
      await open(tester, aiBackend(), '/tap-trung', extra: r.overrides);
      await tester.tap(find.text('Bắt đầu 25 phút'));
      await tester.pump();
      r.clock.advance(const Duration(minutes: 11, seconds: 18));
      await tester.pump(const Duration(seconds: 1));
      await shot('22-tap-trung');
      await tester.tap(find.text('Bỏ cuộc'));
      await tester.pumpAndSettle();
    });

    // 23 -----------------------------------------------------------------
    testApp('23-the-on $suffix', (tester) async {
      final b = aiBackend()
        ..on('GET /api/ai/study-items/f-1', (_) => jsonBody(deckJson()));
      b.flashcardStore.decks['f-1'] = {
        'Đạo hàm là gì?': CardMemory(box: 2, due: DateTime(2026, 12, 5)),
        'Nguyên hàm của 2x': CardMemory(box: 3, due: DateTime(2026, 12, 5)),
        'sin² + cos² =': CardMemory(box: 4, due: DateTime(2026, 12, 5)),
      };
      await open(
        tester,
        b,
        '/tro-giang/on-tap/f-1',
        extra: [
          flashcardClockProvider.overrideWithValue(
            () => DateTime(2026, 12, 5, 20),
          ),
          flashcardHapticProvider.overrideWithValue((_) async {}),
        ],
      );
      await shot('23-the-on');
    });

    // 24 -----------------------------------------------------------------
    testApp('24-bai-on $suffix', (tester) async {
      await open(
        tester,
        aiBackend()
          ..on('POST /api/ai/session-reviews/jobs', (_) => jsonBody(_job()))
          ..on('GET /api/ai/session-reviews/jobs/j-1', (_) => jsonBody(_job()))
          ..on(
            'GET /api/ai/study-items/f-buoi',
            (_) => jsonBody(
              (_review()['flashcards']! as Map).cast<String, Object?>(),
            ),
          ),
        '/on-buoi-hoc/s-42?title=To%C3%A1n%20%C2%B7%2005%2F12%2F2026',
      );
      await tester.tap(find.text('Tạo bài ôn từ buổi này'));
      await tester.pumpAndSettle();
      await shot('24-bai-on');
    });

    // 25 – 26 ------------------------------------------------------------
    testApp('25-tai-khoan $suffix', (tester) async {
      await open(tester, _student(), '/tai-khoan');
      await shot('25-tai-khoan');
    });

    testApp('26-vi $suffix', (tester) async {
      await open(tester, _student(), '/vi');
      await shot('26-vi');
    });
  }
}
