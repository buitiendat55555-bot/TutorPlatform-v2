import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:tutorplatform/core/network/api_client.dart';
import 'package:tutorplatform/core/network/api_exception.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';

/// `GroupClassDto` — buổi học nhóm (Đợt 3, ADR 0023).
@immutable
class GroupClass {
  const new({
    required this.id,
    required this.title,
    required this.subjectName,
    required this.tutorName,
    required this.startsAt,
    required this.endsAt,
    required this.capacity,
    required this.enrolledCount,
    required this.seatsLeft,
    required this.pricePerStudent,
    required this.cancelled,
    this.description,
    this.myRole,
    this.students = const [],
  });

  factory fromJson(Map<String, Object?> json) => GroupClass(
    id: json['id']! as String,
    title: json['title']! as String,
    description: json['description'] as String?,
    subjectName: (json['subjectName'] as String?) ?? '',
    tutorName: (json['tutorName'] as String?) ?? '',
    startsAt: DateTime.parse(json['startsAt']! as String).toUtc(),
    endsAt: DateTime.parse(json['endsAt']! as String).toUtc(),
    capacity: (json['capacity']! as num).toInt(),
    enrolledCount: (json['enrolledCount']! as num).toInt(),
    seatsLeft: (json['seatsLeft']! as num).toInt(),
    pricePerStudent: (json['pricePerStudent']! as num).toInt(),
    cancelled: json['status'] == 'Cancelled',
    myRole: json['myRole'] as String?,
    students: [
      for (final s in (json['students'] as List?) ?? const <Object?>[])
        if (s is Map) (s['fullName'] as String?) ?? '',
    ],
  );

  final String id;
  final String title;
  final String? description;
  final String subjectName;
  final String tutorName;
  final DateTime startsAt;
  final DateTime endsAt;
  final int capacity;
  final int enrolledCount;
  final int seatsLeft;

  /// Học phí mỗi học viên (VND) — chỉ hiển thị, chưa thu tiền ở đợt này.
  final int pricePerStudent;
  final bool cancelled;

  /// `Tutor`, `Student` (đang giữ chỗ) hoặc `null`.
  final String? myRole;

  /// Tên học viên (chỉ gia sư của lớp nhận được).
  final List<String> students;

  bool get isMine => myRole != null;
  bool get amTutor => myRole == 'Tutor';
}

/// Dữ liệu mở lớp.
@immutable
class NewGroupClass {
  const new({
    required this.title,
    required this.subjectId,
    required this.startsAt,
    required this.durationMinutes,
    required this.capacity,
    required this.pricePerStudent,
    this.description,
  });

  final String title;
  final String? description;
  final String subjectId;
  final DateTime startsAt;
  final int durationMinutes;
  final int capacity;
  final int pricePerStudent;

  Map<String, Object?> toJson() => {
    'title': title,
    'description': ?description,
    'subjectId': subjectId,
    'startsAt': startsAt.toUtc().toIso8601String(),
    'durationMinutes': durationMinutes,
    'capacity': capacity,
    'pricePerStudent': pricePerStudent,
  };
}

abstract class GroupClassRepository {
  Future<PagedResult<GroupClass>> open({required int page, int pageSize});
  Future<List<GroupClass>> mine();
  Future<GroupClass> create(NewGroupClass data);
  Future<GroupClass> enroll(String id);
  Future<void> leave(String id);
  Future<void> cancel(String id);
}

/// `/api/group-classes*`.
class GroupClassesApi implements GroupClassRepository {
  const new(this._dio);

  final Dio _dio;

  Future<T> _call<T>(
    Future<Response<Object?>> Function() call,
    T Function(Object? data) parse,
  ) async {
    try {
      return parse((await call()).data);
    } on DioException catch (e) {
      throw AppException.from(e);
    }
  }

  static GroupClass _one(Object? data) =>
      GroupClass.fromJson((data! as Map).cast<String, Object?>());

  @override
  Future<PagedResult<GroupClass>> open({
    required int page,
    int pageSize = 20,
  }) => _call(
    () => _dio.get<Object?>(
      '/api/group-classes',
      queryParameters: {'page': page, 'pageSize': pageSize},
    ),
    (d) => PagedResult.fromJson(d, GroupClass.fromJson),
  );

  @override
  Future<List<GroupClass>> mine() => _call(
    () => _dio.get<Object?>('/api/group-classes/mine'),
    (d) => [for (final e in (d as List?) ?? const <Object?>[]) _one(e)],
  );

  @override
  Future<GroupClass> create(NewGroupClass data) => _call(
    () => _dio.post<Object?>('/api/group-classes', data: data.toJson()),
    _one,
  );

  @override
  Future<GroupClass> enroll(String id) => _call(
    () => _dio.post<Object?>(
      '/api/group-classes/$id/enroll',
      data: const <String, Object?>{},
    ),
    _one,
  );

  @override
  Future<void> leave(String id) => _call(
    () => _dio.delete<Object?>('/api/group-classes/$id/enroll'),
    (_) {},
  );

  @override
  Future<void> cancel(String id) => _call(
    () => _dio.post<Object?>(
      '/api/group-classes/$id/cancel',
      data: const <String, Object?>{},
    ),
    (_) {},
  );
}

final groupClassRepositoryProvider = Provider<GroupClassRepository>(
  (ref) => GroupClassesApi(ref.watch(apiDioProvider)),
);
