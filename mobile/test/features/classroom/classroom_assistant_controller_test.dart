import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:mocktail/mocktail.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/ai/data/ai_api.dart';
import 'package:tutorplatform/features/ai/data/dto/ai_conversation.dart';
import 'package:tutorplatform/features/ai/domain/ai_repository.dart';
import 'package:tutorplatform/features/classroom/domain/classroom_assistant_controller.dart';

class _MockRepo extends Mock implements AiRepository;

AiConversation _conv(String id, {String? bookingId}) => AiConversation(
  id: id,
  title: id,
  lastMessageAt: DateTime.utc(2030),
  bookingId: bookingId,
);

PagedResult<AiConversation> _page(
  List<AiConversation> items, {
  int page = 1,
  int totalPages = 1,
}) => PagedResult(
  items: items,
  page: page,
  pageSize: 20,
  totalCount: items.length,
  totalPages: totalPages,
);

ProviderContainer _container(AiRepository repo) {
  final c = ProviderContainer(
    overrides: [aiRepositoryProvider.overrideWithValue(repo)],
  );
  addTearDown(c.dispose);
  return c;
}

void main() {
  test('dò tiếp trang sau để tìm hội thoại của buổi', () async {
    final repo = _MockRepo();
    when(() => repo.conversations(page: 1, pageSize: 20))
        .thenAnswer((_) async => _page([_conv('a')], totalPages: 2));
    when(() => repo.conversations(page: 2, pageSize: 20)).thenAnswer(
      (_) async => _page([_conv('b', bookingId: 'bk')], page: 2, totalPages: 2),
    );
    final c = _container(repo);
    final id = await c.read(classroomAssistantProvider('bk').future);
    expect(id, 'b');
  });

  test('chưa có hội thoại: state null; ensure tạo đúng một lần', () async {
    final repo = _MockRepo();
    when(() => repo.conversations(page: 1, pageSize: 20))
        .thenAnswer((_) async => _page(const []));
    when(() => repo.createConversation(bookingId: 'bk'))
        .thenAnswer((_) async => _conv('new', bookingId: 'bk'));
    final c = _container(repo);
    final sub = c.listen(classroomAssistantProvider('bk'), (_, _) {});
    addTearDown(sub.close);
    expect(await c.read(classroomAssistantProvider('bk').future), isNull);

    final notifier = c.read(classroomAssistantProvider('bk').notifier);
    expect(await notifier.ensure(), 'new');
    expect(await notifier.ensure(), 'new');
    verify(() => repo.createConversation(bookingId: 'bk')).called(1);
    expect(c.read(classroomAssistantProvider('bk')).value, 'new');
  });

  test('hội thoại của buổi khác không bị dùng nhầm', () async {
    final repo = _MockRepo();
    when(() => repo.conversations(page: 1, pageSize: 20)).thenAnswer(
      (_) async => _page([_conv('x', bookingId: 'other'), _conv('y')]),
    );
    final c = _container(repo);
    expect(await c.read(classroomAssistantProvider('bk').future), isNull);
  });
}
