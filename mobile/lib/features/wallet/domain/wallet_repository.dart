import 'package:tutorplatform/features/wallet/data/dto/wallet_balance.dart';

abstract class WalletRepository {
  Future<WalletBalance> balance();
}
