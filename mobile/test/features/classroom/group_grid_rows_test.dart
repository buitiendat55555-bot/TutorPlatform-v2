import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/group_video_grid.dart';

void main() {
  test('Đợt 12: xếp hàng không để ô trống lệch', () {
    expect(GroupVideoGrid.rowSizes(0), isEmpty);
    expect(GroupVideoGrid.rowSizes(1), [1]);
    expect(GroupVideoGrid.rowSizes(2), [1, 1]);
    // Lẻ: ô đầu (gia sư/mình) trọn hàng trên, còn lại từng cặp.
    expect(GroupVideoGrid.rowSizes(3), [1, 2]);
    expect(GroupVideoGrid.rowSizes(4), [2, 2]);
    expect(GroupVideoGrid.rowSizes(5), [1, 2, 2]);
    for (var n = 1; n <= 5; n++) {
      final rows = GroupVideoGrid.rowSizes(n);
      expect(rows.fold<int>(0, (a, b) => a + b), n, reason: '$n ô');
    }
  });
}
