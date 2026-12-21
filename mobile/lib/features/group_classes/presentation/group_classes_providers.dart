// Provider thủ công; kiểu suy ra từ builder.
// ignore_for_file: specify_nonobvious_property_types

import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/auth/current_user.dart';
import 'package:tutorplatform/features/group_classes/data/group_classes_api.dart';

/// Số lớp đang mở tải một lần (lớp nhóm ít, không cần cuộn vô hạn).
const int openGroupClassesPageSize = 50;

/// Lớp nhóm sắp diễn ra còn mở (sớm nhất trước).
final openGroupClassesProvider = FutureProvider.autoDispose<List<GroupClass>>((
  ref,
) async {
  ref.watch(currentUserIdProvider);
  final page = await ref
      .watch(groupClassRepositoryProvider)
      .open(page: 1, pageSize: openGroupClassesPageSize);
  return page.items;
});

/// Lớp nhóm của tôi (gia sư: lớp mình mở; học viên: lớp đang giữ chỗ).
final myGroupClassesProvider = FutureProvider.autoDispose<List<GroupClass>>((
  ref,
) {
  ref.watch(currentUserIdProvider);
  return ref.watch(groupClassRepositoryProvider).mine();
});

/// Thao tác trên lớp nhóm; xong thì làm mới cả hai danh sách.
class GroupClassActions {
  const new(this._ref);

  final Ref _ref;

  GroupClassRepository get _repo => _ref.read(groupClassRepositoryProvider);

  void _changed() {
    _ref
      ..invalidate(openGroupClassesProvider)
      ..invalidate(myGroupClassesProvider);
  }

  Future<GroupClass> create(NewGroupClass data) async {
    final created = await _repo.create(data);
    _changed();
    return created;
  }

  Future<void> enroll(String id) async {
    await _repo.enroll(id);
    _changed();
  }

  Future<void> leave(String id) async {
    await _repo.leave(id);
    _changed();
  }

  Future<void> cancel(String id) async {
    await _repo.cancel(id);
    _changed();
  }
}

final groupClassActionsProvider = Provider<GroupClassActions>(
  GroupClassActions.new,
);
