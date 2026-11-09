import 'package:tutorplatform/features/tutors/data/dto/teaching_mode.dart';
import 'package:tutorplatform/features/tutors/data/dto/tutor_subject.dart';
import 'package:tutorplatform/l10n/l10n.dart';

extension TutorLabels on AppStrings {
  String teachingModeLabel(TeachingMode mode) => switch (mode) {
    TeachingMode.online => modeOnline,
    TeachingMode.offline => modeOffline,
    TeachingMode.both => modeBoth,
  };
}

/// `4,8` (dấu phẩy thập phân kiểu Việt Nam).
String formatRating(double rating) =>
    rating.toStringAsFixed(1).replaceAll('.', ',');

/// Tên môn không trùng lặp, giữ thứ tự (một môn có thể dạy nhiều cấp).
List<String> distinctSubjectNames(List<TutorSubject> subjects) {
  final seen = <String>{};
  return [
    for (final s in subjects)
      if (seen.add(s.subjectName)) s.subjectName,
  ];
}
