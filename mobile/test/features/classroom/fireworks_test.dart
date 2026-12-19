import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/classroom/presentation/widgets/live_quiz_widgets.dart';

/// Đợt 12: "vết nâu" cạnh con dấu "Giỏi lắm!" là một chùm pháo hoa vừa nổ —
/// 22 tia chồng tại tâm. Tia phải hiện dần, và khung tĩnh của "giảm chuyển
/// động" không được rơi vào lúc một chùm vừa nổ.
void main() {
  test('chùm vừa nổ gần như trong suốt, hiện đủ sau giai đoạn đầu', () {
    expect(Fireworks.burstOpacity(0), 0);
    expect(Fireworks.burstOpacity(0.01), lessThan(0.1));
    expect(Fireworks.burstOpacity(Fireworks.burstFadeIn), greaterThan(0.8));
    expect(Fireworks.burstOpacity(0.5), 0.5);
    expect(Fireworks.burstOpacity(1), 0);
  });

  test('khung giảm chuyển động không trùng giai đoạn đầu của chùm nào', () {
    // Khớp _makeBursts (6 chùm, cách nhau 0.11) và _life = 0.45.
    const life = 0.45;
    for (var i = 0; i < 6; i++) {
      final local = (Fireworks.reducedMotionFrame - i * 0.11) / life;
      if (local <= 0 || local >= 1) continue;
      expect(
        local,
        greaterThanOrEqualTo(Fireworks.burstFadeIn * 0.95),
        reason: 'chùm $i đang ở lúc vừa nổ',
      );
    }
  });
}
