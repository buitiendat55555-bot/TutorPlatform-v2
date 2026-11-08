import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/core/paging/paged_result.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_detail.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_summary.dart';

import '../../support/fixtures.dart';

void main() {
  test('TutorSummary: tiền là double ở JSON vẫn thành int VND', () {
    final t = TutorSummary.fromJson(tutorSummaryJson());
    expect(t.hourlyRate, 250000);
    expect(t.subjects.single.subjectName, 'Toán');
  });

  test('TutorSummary: tiền dạng chuỗi và bio/khu vực null', () {
    final t = TutorSummary.fromJson({
      ...tutorSummaryJson(area: null),
      'hourlyRate': '180000',
      'bio': null,
    });
    expect(t.hourlyRate, 180000);
    expect(t.area, isNull);
    expect(t.bio, isNull);
  });

  test('TutorDetail: lịch rảnh đọc phút trong ngày', () {
    final t = TutorDetail.fromJson(tutorDetailJson());
    expect(t.availability.first.dayOfWeek.index, 1);
    expect(t.availability.first.startMinute, 18 * 60);
    expect(t.availability.last.endMinute, 11 * 60 + 30);
  });

  test('PagedResult: totalPages thiếu thì tự tính', () {
    final json = paged([tutorSummaryJson()], pageSize: 1, totalCount: 3)
      ..remove('totalPages');
    final page = PagedResult.fromJson(json, TutorSummary.fromJson);
    expect(page.totalPages, 3);
    expect(page.hasMore, isTrue);
  });
}
