@Tags(['contract'])
library;

import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';
import 'package:tutorplatform/features/booking/data/booking_api.dart';
import 'package:tutorplatform/features/booking/data/dto/booking.dart';
import 'package:tutorplatform/features/bookings/data/bookings_api.dart';
import 'package:tutorplatform/features/wallet/data/dto/wallet_transaction.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';

/// Contract test Lịch học + Ví với **backend thật** (seed demo).
///
/// Chạy (API ở cổng 5080; mật khẩu lấy từ user-secrets, không in ra):
///   DEMO_PASSWORD=... flutter test --run-skipped --tags contract \
///     --dart-define=API_BASE_URL=http://localhost:5080 test/contract
final String _studentEmail =
    Platform.environment['DEMO_STUDENT'] ??
    'minhanh.nguyen@demo.tutorplatform.local';

const _unknownId = '00000000-0000-0000-0000-000000000000';

void main() {
  setUpAll(() => HttpOverrides.global = null);

  late Dio dio;

  setUp(() async {
    dio = Dio(BaseOptions(baseUrl: apiBaseUrl));
    final password = Platform.environment['DEMO_PASSWORD'];
    expect(password, isNotNull, reason: 'Đặt biến môi trường DEMO_PASSWORD');
    final response = await dio.post<Object?>(
      '/api/auth/login',
      data: {'email': _studentEmail, 'password': password},
    );
    final auth = AuthResponse.fromJson(
      (response.data! as Map).cast<String, Object?>(),
    );
    dio.options.headers['Authorization'] = 'Bearer ${auth.accessToken}';
  });

  test('danh sách lịch theo từng status parse đúng, chi tiết khớp', () async {
    final api = BookingsApi(dio);
    final detailApi = BookingApi(dio);
    var seen = 0;
    for (final status in BookingStatus.values.where(
      (s) => s != BookingStatus.unknown,
    )) {
      final page = await api.list(status: status, page: 1, pageSize: 10);
      expect(page.page, 1);
      expect(page.pageSize, 10);
      for (final b in page.items) {
        expect(b.status, status);
        expect(b.subjectName, isNotEmpty);
        expect(b.totalAmount, greaterThanOrEqualTo(0));
        seen++;
      }
      if (page.items.isNotEmpty) {
        final first = page.items.first;
        final detail = await detailApi.get(first.id);
        expect(detail.id, first.id);
        expect(detail.status, status);
        expect(detail.sessions, isNotEmpty);
        expect(detail.sessions.length, first.sessionCount);
        expect(detail.hasReview, first.hasReview);
      }
    }
    // Báo số lượng lịch đã parse khi chạy tay.
    // ignore: avoid_print
    print('Đã parse $seen lịch từ backend thật.');
  });

  test('ví: ba số dư và lịch sử phân trang parse đúng', () async {
    final wallet = WalletApi(dio);
    final balance = await wallet.balance();
    expect(balance.available, greaterThanOrEqualTo(0));
    expect(balance.escrow, greaterThanOrEqualTo(0));
    expect(balance.withdrawalHold, greaterThanOrEqualTo(0));

    final page = await wallet.transactions(page: 1, pageSize: 5);
    expect(page.pageSize, 5);
    for (final tx in page.items) {
      expect(
        tx.journalType,
        isNot(JournalType.unknown),
        reason: tx.description,
      );
      expect(tx.account, isNot(LedgerAccount.unknown));
      expect(tx.description, isNotEmpty);
    }
    if (page.hasMore) {
      final next = await wallet.transactions(page: 2, pageSize: 5);
      expect(next.page, 2);
    }
  });

  test(
    'IDOR/không tồn tại: chi tiết, huỷ, đánh giá, khiếu nại đều 404',
    () async {
      final api = BookingsApi(dio);
      Matcher notFound() =>
          throwsA(isA<AppException>().having((e) => e.status, 'status', 404));
      await expectLater(BookingApi(dio).get(_unknownId), notFound());
      await expectLater(api.cancel(_unknownId), notFound());
      await expectLater(api.review(_unknownId, rating: 5), notFound());
      await expectLater(
        api.dispute(_unknownId, sessionId: _unknownId, reason: 'x'),
        notFound(),
      );
    },
  );
}
