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
import 'package:tutorplatform/features/booking/data/dto/create_booking.dart';
import 'package:tutorplatform/features/booking/domain/slot_grid.dart';
import 'package:tutorplatform/features/catalog/data/catalog_api.dart';
import 'package:tutorplatform/features/config/data/public_config.dart';
import 'package:tutorplatform/features/payments/data/dto/payment.dart';
import 'package:tutorplatform/features/payments/data/payments_api.dart';
import 'package:tutorplatform/features/payments/domain/payment_url_guard.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/data/tutors_api.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';
import 'package:tutorplatform/features/wallet/data/wallet_api.dart';

/// Contract test với **backend thật** (Simulated + seed demo): bắt lệch tên/kiểu
/// trường giữa DTO viết tay và API.
///
/// Chạy (API ở cổng 5080, mật khẩu demo lấy từ user-secrets, không in ra):
///   DEMO_PASSWORD=... flutter test --run-skipped --tags contract \
///     --dart-define=API_BASE_URL=http://localhost:5080 test/contract
final String _studentEmail =
    Platform.environment['DEMO_STUDENT'] ??
    'minhanh.nguyen@demo.tutorplatform.local';

void main() {
  setUpAll(() => HttpOverrides.global = null);

  late Dio dio;
  late Uri apiBase;

  setUp(() {
    apiBase = Uri.parse(apiBaseUrl);
    dio = Dio(
      BaseOptions(
        baseUrl: apiBaseUrl,
        connectTimeout: const Duration(seconds: 10),
        receiveTimeout: const Duration(seconds: 30),
      ),
    );
  });

  Future<void> login() async {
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
  }

  test(
    'danh mục + tìm gia sư + hồ sơ + đánh giá + lịch bận parse đúng',
    () async {
      final catalog = await CatalogApi(dio).load();
      expect(catalog.subjects, isNotEmpty);
      expect(catalog.grades, isNotEmpty);

      final tutors = TutorsApi(dio);
      final page = await tutors.search(
        const TutorFilters(),
        page: 1,
        pageSize: 10,
      );
      expect(page.items, isNotEmpty);
      expect(page.page, 1);
      final first = page.items.first;
      expect(first.hourlyRate, greaterThan(0));

      // Lọc theo môn: mọi kết quả đều dạy môn đó.
      final subject = first.subjects.first;
      final filtered = await tutors.search(
        TutorFilters(subjectId: subject.subjectId),
        page: 1,
        pageSize: 10,
      );
      expect(
        filtered.items.every(
          (t) => t.subjects.any((s) => s.subjectId == subject.subjectId),
        ),
        isTrue,
      );

      final detail = await tutors.detail(first.id);
      expect(detail.id, first.id);
      final reviews = await tutors.reviews(first.id, page: 1, pageSize: 5);
      expect(reviews.pageSize, 5);

      final now = DateTime.now().toUtc();
      final week = firstBookableWeek(now, PublicConfig.fallback.minLead);
      final busy = await tutors.busy(
        first.id,
        week,
        week.add(const Duration(days: 7)),
      );
      expect(busy, isA<List<Object?>>());

      await expectLater(
        tutors.detail('00000000-0000-0000-0000-000000000000'),
        throwsA(isA<AppException>().having((e) => e.status, 'status', 404)),
      );
    },
  );

  test(
    'đặt lịch UTC → tạo URL thanh toán → cổng giả lập → poll Succeeded → huỷ',
    () async {
      await login();
      final tutors = TutorsApi(dio);
      final now = DateTime.now().toUtc();

      // Tìm gia sư có lịch rảnh và một ô giờ trống 60 phút.
      final page = await tutors.search(
        const TutorFilters(),
        page: 1,
        pageSize: 10,
      );
      String? tutorId;
      var subjectId = '';
      var gradeId = '';
      var mode = 'Online';
      DateTime? start;
      for (final t in page.items) {
        final d = await tutors.detail(t.id);
        if (d.availability.isEmpty || d.subjects.isEmpty) continue;
        var week = firstBookableWeek(now, PublicConfig.fallback.minLead);
        for (var i = 0; i < 8 && start == null; i++) {
          final busy = await tutors.busy(
            d.id,
            week,
            week.add(const Duration(days: 7)),
          );
          final grid = buildWeekGrid(
            weekStart: week,
            availability: d.availability,
            busy: busy,
            durationMinutes: 60,
            now: now,
            minLead: PublicConfig.fallback.minLead,
            maxAdvance: PublicConfig.fallback.maxAdvance,
          );
          for (final day in grid.days) {
            for (final cell in day.cells.values) {
              if (cell.state == CellState.free) {
                start = cell.startsAt;
                break;
              }
            }
            if (start != null) break;
          }
          week = addDays(week, 7);
        }
        if (start != null) {
          tutorId = d.id;
          subjectId = d.subjects.first.subjectId;
          gradeId = d.subjects.first.gradeLevelId;
          mode = d.teachingMode == TeachingMode.offline ? 'Offline' : 'Online';
          break;
        }
      }
      expect(start, isNotNull, reason: 'Không có gia sư nào còn giờ trống');

      final bookings = BookingApi(dio);
      final booking = await bookings.create(
        CreateBooking(
          tutorId: tutorId!,
          subjectId: subjectId,
          gradeLevelId: gradeId,
          mode: mode,
          startsAt: start!,
          durationMinutes: 60,
        ),
      );
      try {
        expect(booking.status, BookingStatus.awaitingPayment);
        expect(booking.sessions, hasLength(1));
        // Giờ gửi UTC được server giữ nguyên.
        expect(booking.sessions.single.startsAt, start);
        expect(booking.totalAmount, greaterThan(0));
        expect((await bookings.get(booking.id)).id, booking.id);

        // IDOR: id lạ ⇒ 404 (không lộ lịch của người khác).
        await expectLater(
          bookings.get('00000000-0000-0000-0000-000000000000'),
          throwsA(isA<AppException>().having((e) => e.status, 'status', 404)),
        );

        final wallet = await WalletApi(dio).balance();
        expect(wallet.available, greaterThanOrEqualTo(0));

        final payments = PaymentsApi(dio);
        final url = await payments.createPayment(booking.id);
        expect(
          isSafePaymentUrl(url.paymentUrl, apiBase: apiBase),
          isTrue,
          reason: 'URL cổng giả lập phải qua allowlist: ${url.paymentUrl}',
        );
        final before = await payments.status(url.txnRef);
        expect(before.status, PaymentStatus.pending);
        expect(before.bookingId, booking.id);

        // Bấm "Thanh toán thành công" trên trang giả lập (form POST).
        final submit = await dio.post<Object?>(
          '${url.paymentUrl}&result=success',
          options: Options(
            followRedirects: false,
            validateStatus: (s) => s != null && s < 500,
          ),
        );
        expect(submit.statusCode, anyOf(302, 303));
        final location = submit.headers.value('location')!;
        final decision = decidePaymentNavigation(location, apiBase: apiBase);
        expect(decision.kind, PaymentNavKind.finish);
        expect(decision.txnRef, url.txnRef);

        // IPN là nguồn sự thật: trạng thái phải thành Succeeded.
        final after = await payments.status(url.txnRef);
        expect(after.status, PaymentStatus.succeeded);
        expect(
          (await bookings.get(booking.id)).status,
          anyOf(BookingStatus.pending, BookingStatus.confirmed),
        );
      } finally {
        // Dọn để chạy lại được (giới hạn lịch chờ mỗi học viên).
        await dio.post<Object?>(
          '/api/bookings/${booking.id}/cancel',
          data: {'reason': 'contract test'},
          options: Options(validateStatus: (_) => true),
        );
      }
    },
  );
}
