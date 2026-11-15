import 'package:tutorplatform/features/gamification/data/dto/gamification_me.dart';

abstract class GamificationRepository {
  /// Cấp độ, XP, huy hiệu và 10 lần cộng điểm gần nhất của người dùng.
  Future<GamificationMe> me();
}
