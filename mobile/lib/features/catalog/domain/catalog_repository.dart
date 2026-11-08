import 'package:tutorplatform/features/catalog/data/dto/grade_level.dart';
import 'package:tutorplatform/features/catalog/data/dto/subject.dart';

/// Danh mục môn + cấp học (dữ liệu ít đổi).
class Catalog {
  const new({required this.subjects, required this.grades});

  final List<Subject> subjects;
  final List<GradeLevel> grades;

  Subject? subjectBySlug(String? slug) {
    for (final s in subjects) {
      if (s.slug == slug) return s;
    }
    return null;
  }
}

abstract class CatalogRepository {
  Future<Catalog> load();
}
