import 'package:tutorplatform/core/widgets/status_badge.dart';
import 'package:tutorplatform/features/assignments/data/dto/assignment.dart';
import 'package:tutorplatform/features/assignments/domain/assignment_rules.dart';
import 'package:tutorplatform/l10n/generated/app_strings.dart';

/// Nhãn tiếng Việt cho bài tập (chuỗi nằm trong ARB; ở đây chỉ chọn khoá).
extension AssignmentLabels on AppStrings {
  String assignmentStatusLabel(AssignmentStatus s) => switch (s) {
    AssignmentStatus.open => assignmentsStatusOpen,
    AssignmentStatus.submitted => assignmentsStatusSubmitted,
    AssignmentStatus.graded => assignmentsStatusGraded,
    AssignmentStatus.unknown => assignmentsStatusOpen,
  };

  String assignmentFilterLabel(AssignmentStatus? s) => switch (s) {
    null => assignmentsFilterAll,
    AssignmentStatus.open => assignmentsFilterOpen,
    AssignmentStatus.submitted => assignmentsFilterSubmitted,
    AssignmentStatus.graded ||
    AssignmentStatus.unknown => assignmentsFilterGraded,
  };

  String assignmentEmptyTitle(AssignmentStatus? s, {required bool tutor}) =>
      tutor
      ? switch (s) {
          null => assignmentsEmptyTutorAllTitle,
          AssignmentStatus.open => assignmentsEmptyTutorOpenTitle,
          AssignmentStatus.submitted => assignmentsEmptyTutorSubmittedTitle,
          _ => assignmentsEmptyTutorGradedTitle,
        }
      : switch (s) {
          null => assignmentsEmptyStudentAllTitle,
          AssignmentStatus.open => assignmentsEmptyStudentOpenTitle,
          AssignmentStatus.submitted => assignmentsEmptyStudentSubmittedTitle,
          _ => assignmentsEmptyStudentGradedTitle,
        };

  String assignmentEmptyBody(AssignmentStatus? s, {required bool tutor}) =>
      tutor
      ? switch (s) {
          null => assignmentsEmptyTutorAllBody,
          AssignmentStatus.open => assignmentsEmptyTutorOpenBody,
          AssignmentStatus.submitted => assignmentsEmptyTutorSubmittedBody,
          _ => assignmentsEmptyTutorGradedBody,
        }
      : switch (s) {
          null => assignmentsEmptyStudentAllBody,
          AssignmentStatus.open => assignmentsEmptyStudentOpenBody,
          AssignmentStatus.submitted => assignmentsEmptyStudentSubmittedBody,
          _ => assignmentsEmptyStudentGradedBody,
        };

  /// "2 ngày 3 giờ", "5 giờ 10 phút", "12 phút".
  String assignmentTimeLeft(DateTime dueAt, DateTime now) {
    final p = timeLeftParts(dueAt, now);
    if (p.d > 0) return assignmentsTimeLeftDays('${p.d}', '${p.h}');
    if (p.h > 0) return assignmentsTimeLeftHours('${p.h}', '${p.m}');
    return assignmentsTimeLeftMinutes('${p.m}');
  }
}

BadgeTone assignmentTone(AssignmentStatus s) => switch (s) {
  AssignmentStatus.submitted => BadgeTone.warning,
  AssignmentStatus.graded => BadgeTone.success,
  _ => BadgeTone.info,
};
