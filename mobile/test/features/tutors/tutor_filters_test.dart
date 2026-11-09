import 'package:flutter_test/flutter_test.dart';
import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/domain/tutor_filters.dart';
import 'package:tutorplatform/features/tutors/domain/video_link.dart';

void main() {
  group('TutorFilters.toQuery', () {
    test('mặc định chỉ có sort + phân trang', () {
      expect(const TutorFilters().toQuery(page: 1, pageSize: 10), {
        'sort': 'rating',
        'page': 1,
        'pageSize': 10,
      });
    });

    test('đủ bộ lọc ⇒ đúng tên tham số API', () {
      const f = TutorFilters(
        q: ' toán ',
        subjectId: 's1',
        gradeLevelId: 'g1',
        minRate: 100000,
        maxRate: 300000,
        minRating: 4.5,
        mode: TeachingMode.offline,
        area: 'Quận 1',
        sort: TutorSort.priceAsc,
      );
      expect(f.toQuery(page: 2, pageSize: 10), {
        'sort': 'price_asc',
        'page': 2,
        'pageSize': 10,
        'subjectId': 's1',
        'gradeLevelId': 'g1',
        'minRate': 100000,
        'maxRate': 300000,
        'minRating': 4.5,
        'mode': 'Offline',
        'area': 'Quận 1',
        'q': 'toán',
      });
    });

    test('activeCount không tính từ khoá và sắp xếp; giá tính một', () {
      const f = TutorFilters(
        q: 'a',
        subjectId: 's',
        minRate: 1,
        maxRate: 2,
        sort: TutorSort.newest,
      );
      expect(f.activeCount, 2);
      expect(f.cleared().activeCount, 0);
      expect(f.cleared().q, 'a');
      expect(f.cleared().sort, TutorSort.newest);
    });

    test('bằng nhau theo giá trị (khoá của provider family)', () {
      expect(
        const TutorFilters(subjectId: 'x'),
        const TutorFilters(subjectId: 'x'),
      );
    });
  });

  group('safeVideoUri', () {
    test('YouTube/Vimeo hợp lệ được dựng lại từ ID', () {
      expect(
        safeVideoUri('https://youtu.be/dQw4w9WgXcQ?t=5').toString(),
        'https://www.youtube.com/watch?v=dQw4w9WgXcQ',
      );
      expect(
        safeVideoUri('https://www.youtube.com/watch?v=dQw4w9WgXcQ&x=1')
            .toString(),
        'https://www.youtube.com/watch?v=dQw4w9WgXcQ',
      );
      expect(
        safeVideoUri('https://player.vimeo.com/video/123456').toString(),
        'https://vimeo.com/123456',
      );
    });

    test('link lạ, http, javascript, có userinfo/cổng đều bị từ chối', () {
      for (final bad in [
        'https://evil.example/watch?v=dQw4w9WgXcQ',
        'http://youtu.be/dQw4w9WgXcQ',
        'javascript:alert(1)',
        'https://user:pw@youtu.be/dQw4w9WgXcQ',
        'https://youtu.be:8443/dQw4w9WgXcQ',
        'https://youtube.com.evil.com/watch?v=dQw4w9WgXcQ',
        'https://vimeo.com/abc',
        '',
      ]) {
        expect(safeVideoUri(bad), isNull, reason: bad);
      }
      expect(safeVideoUri(null), isNull);
    });
  });
}
