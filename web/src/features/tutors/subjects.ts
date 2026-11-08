import type { components } from '@/api/generated/schema'

type TutorSubject = components['schemas']['TutorSubjectDto']

export interface SubjectGroup {
  subjectId: string
  subjectName: string
  grades: string[]
}

/** Gộp các cặp môn–cấp theo môn (giữ thứ tự xuất hiện): `Toán · THCS, THPT`. */
export function groupSubjects(subjects: readonly TutorSubject[]): SubjectGroup[] {
  const groups = new Map<string, SubjectGroup>()
  for (const s of subjects) {
    const group = groups.get(s.subjectId)
    if (group) {
      if (!group.grades.includes(s.gradeLevelName)) group.grades.push(s.gradeLevelName)
    } else {
      groups.set(s.subjectId, {
        subjectId: s.subjectId,
        subjectName: s.subjectName,
        grades: [s.gradeLevelName],
      })
    }
  }
  return [...groups.values()]
}
