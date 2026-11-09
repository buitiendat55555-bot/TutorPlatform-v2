@Tags(['contract'])
library;

import 'dart:io';

import 'package:dio/dio.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/config/env.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/features/auth/data/dto/auth_response.dart';
import 'package:tutorplatform/features/chat/data/chat_api.dart';
import 'package:tutorplatform/features/classroom/data/classroom_api.dart';
import 'package:tutorplatform/features/notifications/data/notifications_api.dart';

/// Contract test Chat + Thông báo + Phòng học (GET) với **backend thật**.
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

  test('hội thoại + lịch sử tin nhắn parse đúng DTO', () async {
    final api = ChatApi(dio);
    final page = await api.conversations(page: 1, pageSize: 20);
    expect(page.page, 1);
    expect(page.items, isNotEmpty, reason: 'seed demo có hội thoại mẫu');
    for (final c in page.items) {
      expect(c.id, isNotEmpty);
      expect(c.counterpart.fullName, isNotEmpty);
      expect(c.unreadCount, greaterThanOrEqualTo(0));
    }
    final messages = await api.messages(page.items.first.id, limit: 5);
    expect(messages.items.length, lessThanOrEqualTo(5));
    for (final m in messages.items) {
      expect(m.conversationId, page.items.first.id);
      expect(m.sentAt.isUtc, isTrue);
    }
  });

  test('hội thoại không tồn tại ⇒ 404 ProblemDetails', () async {
    await expectLater(
      ChatApi(dio).messages(_unknownId),
      throwsA(
        isA<AppException>().having((e) => e.status, 'status', anyOf(404, 403)),
      ),
    );
  });

  test('thông báo: danh sách, đếm chưa đọc nhất quán', () async {
    final api = NotificationsApi(dio);
    final page = await api.list(page: 1, pageSize: 50);
    expect(page.items, isNotEmpty);
    for (final n in page.items) {
      expect(n.id, isNotEmpty);
      expect(n.title, isNotEmpty);
      expect(n.createdAt.isUtc, isTrue);
    }
    final unread = await api.unreadCount();
    expect(unread, greaterThanOrEqualTo(0));
    expect(page.items.where((n) => !n.read).length, lessThanOrEqualTo(unread));
  });

  test('phòng học: GET session khớp DTO; id lạ ⇒ lỗi có status', () async {
    final list = await dio.get<Object?>(
      '/api/bookings',
      queryParameters: {'status': 'Confirmed', 'pageSize': 20},
    );
    final bookings = ((list.data! as Map)['items']! as List)
        .cast<Map<String, Object?>>();
    String? sessionId;
    for (final b in bookings) {
      final detail = await dio.get<Object?>('/api/bookings/${b['id']}');
      final sessions = ((detail.data! as Map)['sessions'] as List?) ?? [];
      if (sessions.isNotEmpty) {
        sessionId = (sessions.first as Map)['id'] as String;
        break;
      }
    }
    expect(sessionId, isNotNull, reason: 'cần một lịch đã xác nhận có buổi');

    final info = await ClassroomApi(dio).session(sessionId!);
    expect(info.sessionId, sessionId);
    expect(info.counterpartName, isNotEmpty);
    expect(info.canJoinFrom.isBefore(info.canJoinUntil), isTrue);

    await expectLater(
      ClassroomApi(dio).session(_unknownId),
      throwsA(
        isA<AppException>().having((e) => e.status, 'status', anyOf(404, 403)),
      ),
    );
  });
}
