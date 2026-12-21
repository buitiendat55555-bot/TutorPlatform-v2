// Đợt 14: màn xem tóm tắt buổi học và kế hoạch học (trước đây chưa test nào
// mở tới) — kiểm các phần hiện/ẩn theo dữ liệu và công thức được vẽ bằng
// MathText (x^2 → x², LaTeX → InlineMath).
import 'package:flutter_math_fork/flutter_math.dart';
import 'package:flutter_test/flutter_test.dart';

import '../../support/fake_ai.dart';
import '../../support/fake_http.dart';
import '../../support/pump_app.dart';
import '../../support/test_backend.dart';

Map<String, Object?> _item(String id, String kind, Map<String, Object?> body) =>
    {
      'id': id,
      'kind': kind,
      'title': 'Phương trình bậc hai',
      'bookingId': null,
      'sharedWithBooking': false,
      'isMine': true,
      'sourceDocumentIds': <String>[],
      'createdAt': '2026-12-12T10:00:00Z',
      ...body,
    };

TestBackend _backend(Map<String, Object?> item) => aiBackend()
  ..on('GET /api/ai/study-items/${item['id']}', (_) => jsonBody(item))
  ..on('GET /api/ai/documents', (_) => jsonBody(pageJson(const [])));

void main() {
  testApp('tóm tắt: ý chính, thuật ngữ in đậm, bài về nhà; công thức được vẽ', (
    tester,
  ) async {
    final item = _item('s-1', 'Summary', {
      'summary': {
        'keyPoints': [
          r'Biệt thức $\Delta = b^2 - 4ac$ quyết định số nghiệm',
          'Phương trình x^2 - 5x + 6 = 0 có hai nghiệm',
        ],
        'terms': [
          {'term': 'Nghiệm kép', 'meaning': 'khi Δ = 0'},
        ],
        'homework': ['Giải x^2 - 7x + 12 = 0'],
        'citations': <int>[],
      },
    });
    await pumpApp(
      tester,
      backend: _backend(item),
      location: '/tro-giang/on-tap/s-1',
    );

    expect(find.text('Ý chính'), findsOneWidget);
    expect(find.text('Thuật ngữ'), findsOneWidget);
    expect(find.text('Bài tập về nhà'), findsOneWidget);
    expect(find.text('•'), findsNWidgets(3));
    // LaTeX trong ý chính được vẽ thành công thức, không để lộ "$".
    expect(find.byType(Math), findsWidgets);
    expect(find.textContaining(r'$\Delta'), findsNothing);
    // x^2 trong chữ thường hiển thị thành x².
    expect(find.textContaining('x²', findRichText: true), findsWidgets);
    expect(
      find.textContaining('Nghiệm kép:', findRichText: true),
      findsOneWidget,
    );
  });

  testApp('tóm tắt không có thuật ngữ/bài về nhà ⇒ ẩn hai phần đó', (
    tester,
  ) async {
    final item = _item('s-2', 'Summary', {
      'summary': {
        'keyPoints': ['Chỉ có một ý'],
      },
    });
    await pumpApp(
      tester,
      backend: _backend(item),
      location: '/tro-giang/on-tap/s-2',
    );

    expect(find.text('Ý chính'), findsOneWidget);
    expect(find.text('Thuật ngữ'), findsNothing);
    expect(find.text('Bài tập về nhà'), findsNothing);
  });

  testApp('kế hoạch học: tuần · trọng tâm, việc kèm số phút, lời khuyên', (
    tester,
  ) async {
    final item = _item('p-1', 'StudyPlan', {
      'studyPlan': {
        'weeks': [
          {
            'week': 1,
            'focus': 'Ôn biệt thức',
            'tasks': [
              {'title': 'Làm 5 bài tính Δ', 'minutes': 30, 'kind': 'practice'},
              {'title': 'Xem lại lời giảng', 'minutes': 15, 'kind': 'review'},
            ],
          },
          {
            'week': 2,
            'focus': 'Định lý Vi-ét',
            'tasks': [
              {'title': 'Học thuộc công thức', 'minutes': 20},
            ],
          },
        ],
        'tips': ['Học 25 phút rồi nghỉ 5 phút'],
      },
    });
    await pumpApp(
      tester,
      backend: _backend(item),
      location: '/tro-giang/on-tap/p-1',
    );

    expect(find.text('Tuần 1 · Ôn biệt thức'), findsOneWidget);
    expect(find.text('Tuần 2 · Định lý Vi-ét'), findsOneWidget);
    expect(find.text('30 phút'), findsOneWidget);
    expect(find.text('15 phút'), findsOneWidget);
    expect(find.text('20 phút'), findsOneWidget);
    expect(find.text('Lời khuyên'), findsOneWidget);
    expect(
      find.textContaining('Học 25 phút rồi nghỉ', findRichText: true),
      findsOneWidget,
    );
  });

  testApp('kế hoạch học không có lời khuyên ⇒ ẩn phần lời khuyên', (
    tester,
  ) async {
    final item = _item('p-2', 'StudyPlan', {
      'studyPlan': {
        'weeks': [
          {'week': 1, 'focus': 'Khởi động'},
        ],
      },
    });
    await pumpApp(
      tester,
      backend: _backend(item),
      location: '/tro-giang/on-tap/p-2',
    );

    expect(find.text('Tuần 1 · Khởi động'), findsOneWidget);
    expect(find.text('Lời khuyên'), findsNothing);
  });
}
