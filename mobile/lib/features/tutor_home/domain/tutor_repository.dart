import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/my_tutor_profile.dart';
import 'package:tutorplatform/features/tutor_home/data/dto/withdrawal.dart';

abstract class TutorRepository {
  /// `GET /api/tutors/me/profile`; chưa tạo hồ sơ ⇒ `null` (404).
  Future<MyTutorProfile?> myProfile();

  Future<PagedResult<Withdrawal>> withdrawals({
    required int page,
    required int pageSize,
  });

  Future<Withdrawal> createWithdrawal({
    required int amount,
    required String bankName,
    required String bankAccount,
    required String accountHolder,
  });

  Future<Withdrawal> cancelWithdrawal(String id);
}
